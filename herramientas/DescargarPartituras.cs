#:package ClosedXML@0.105.0
#:package PdfPig@0.1.11
#:property PublishAot=false

// Descarga las partituras del repertorio y comprueba que cada PDF abra.
// Uso, desde la carpeta Orfeon:  dotnet run herramientas/DescargarPartituras.cs
// Se puede repetir sin problema: lo que ya esté descargado no se vuelve a bajar.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using UglyToad.PdfPig;

const string Sitio = "https://lldmnow.com/partituras/";
const string Carpeta = "partituras";

// Cantos que en el sitio tienen otro nombre (confirmados a mano).
var equivalencias = new Dictionary<string, string>
{
    ["Aleluya Cordero de Dios"] = "Aleluya al Cordero de Dios",
    ["Bautizados fueron todos los creyentes"] = "Bautizados fueron todos",
    ["Cree en Jehová"] = "Creed en Jehová, Nuestro Dios",
    ["En las ala de su amor"] = "En las Alas de su Amor",
    ["En memoria tuyo es hecho"] = "En Memoria Tuya Es Hecho",
    ["Jesucristo mi alma te alaba"] = "Mi alma te alaba",
    ["Nardo de justicia y gloria"] = "Nardo, Justicia y Gloria",
    ["Quiere ser salvo"] = "Quieres ser salvo",
    ["Si callare tus maravillas"] = "Si callare",
    ["Somos cartas leídas"] = "Somos Cartas",
}.ToDictionary(p => Normalizar(p.Key), p => Normalizar(p.Value));

Directory.CreateDirectory(Carpeta);
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

var catalogo = await LeerCatalogoAsync();
var cantos = LeerRepertorio("1_Repertorio_Completo.xlsx");
var resultados = new Resultado[cantos.Count];

// Máximo 3 descargas a la vez, para no saturar el sitio.
await Parallel.ForEachAsync(Enumerable.Range(0, cantos.Count), new ParallelOptions { MaxDegreeOfParallelism = 3 },
    async (i, ct) => resultados[i] = await ProcesarAsync(cantos[i], ct));

var csv = new StringBuilder("No;Canto;Estado;Nombre en el sitio;Tema;Paginas;KB;Archivo;Detalle\n");
foreach (var r in resultados)
    csv.AppendLine($"{r.Canto.Numero};{r.Canto.Nombre};{r.Estado};{r.Origen?.Titulo};{r.Origen?.Tema};{r.Paginas};{r.Bytes / 1024};{r.Archivo};{r.Detalle}");
File.WriteAllText("reporte-partituras.csv", csv.ToString(), new UTF8Encoding(true)); // el BOM hace que Excel lea bien las tildes

foreach (var grupo in resultados.GroupBy(r => r.Estado))
    Console.WriteLine($"{grupo.Key}: {grupo.Count()}");
foreach (var r in resultados.Where(r => r.Estado == "Error"))
    Console.WriteLine($"  {r.Canto.Nombre}: {r.Detalle}");

async Task<Resultado> ProcesarAsync(Canto canto, CancellationToken ct)
{
    var clave = Normalizar(canto.Nombre);
    if (!catalogo.TryGetValue(equivalencias.GetValueOrDefault(clave, clave), out var origen))
        return new(canto, "No encontrada");

    var archivo = clave.Replace(' ', '-') + ".pdf";
    var ruta = Path.Combine(Carpeta, archivo);
    try
    {
        var bytes = File.Exists(ruta) ? await File.ReadAllBytesAsync(ruta, ct) : await http.GetByteArrayAsync(origen.Url, ct);
        using var pdf = PdfDocument.Open(bytes); // lanza un error si no es un PDF válido
        if (pdf.NumberOfPages == 0) throw new InvalidDataException("El PDF no tiene páginas");
        if (!File.Exists(ruta)) await File.WriteAllBytesAsync(ruta, bytes, ct); // solo se guarda si ya se comprobó
        return new(canto, "Descargada", origen, archivo, pdf.NumberOfPages, bytes.Length);
    }
    catch (Exception ex) when (!ct.IsCancellationRequested)
    {
        return new(canto, "Error", origen, Detalle: ex.Message.ReplaceLineEndings(" "));
    }
}

// El sitio trae todo su catálogo dentro de la página, en formato JSON.
async Task<Dictionary<string, Origen>> LeerCatalogoAsync()
{
    const string marca = "window.PARTITURAS_DATA = ";
    var html = await http.GetStringAsync(Sitio);
    var inicio = html.IndexOf(marca, StringComparison.Ordinal);
    if (inicio < 0) throw new InvalidOperationException("El sitio cambió: no se encontró el catálogo.");
    var lector = new Utf8JsonReader(Encoding.UTF8.GetBytes(html[(inicio + marca.Length)..]));
    using var json = JsonDocument.ParseValue(ref lector);
    return json.RootElement.EnumerateArray()
        .Select(x => new Origen(x.GetProperty("titulo").GetString()!, x.GetProperty("tema").GetString()!, new Uri(x.GetProperty("url").GetString()!)))
        .Where(o => o.Url.Host == "lldmnow.com")
        .GroupBy(o => Normalizar(o.Titulo))
        .ToDictionary(g => g.Key, g => g.First());
}

static List<Canto> LeerRepertorio(string ruta)
{
    using var libro = new XLWorkbook(ruta);
    return libro.Worksheet("Cantos").RowsUsed().Skip(1)
        .Select(f => new Canto(f.Cell(1).GetValue<int>(), f.Cell(2).GetString().Trim()))
        .ToList();
}

// "¡Corazón!" -> "corazon": sin tildes, mayúsculas ni signos.
static string Normalizar(string texto)
{
    var sinTildes = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
    return Regex.Replace(string.Concat(sinTildes), "[^a-z0-9]+", " ").Trim();
}

record Canto(int Numero, string Nombre);
record Origen(string Titulo, string Tema, Uri Url);
record Resultado(Canto Canto, string Estado, Origen? Origen = null, string? Archivo = null, int Paginas = 0, long Bytes = 0, string? Detalle = null);
