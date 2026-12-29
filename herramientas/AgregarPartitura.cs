#:project ../src/Orfeon.Core
#:package PdfPig@0.1.11
#:property PublishAot=false

// Agrega una partitura: revisa el PDF, lo copia a "partituras-nube" y actualiza catalogo.json.
// Uso, desde la carpeta Orfeon:
//   dotnet run herramientas/AgregarPartitura.cs -- "ruta/del.pdf" "Título del canto" "Tema"
// El tema es opcional. Para cambiar un PDF que ya existe, agrega --reemplazar al final.
//
// Para agregar muchas de una vez, usa un CSV separado por ";" con las columnas Ruta, Titulo, Tema y OtroTitulo:
//   dotnet run herramientas/AgregarPartitura.cs -- --lote lista.csv

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Orfeon.Core;
using UglyToad.PdfPig;

const string Catalogo = "src/Orfeon.App/wwwroot/catalogo.json";
const string Nube = "partituras-nube";

var reemplazar = args.Contains("--reemplazar");
var datos = args.Where(a => a != "--reemplazar").ToArray();
var esLote = datos.Length == 2 && datos[0] == "--lote";
if (!esLote && datos.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Uso: dotnet run herramientas/AgregarPartitura.cs -- \"ruta.pdf\" \"Título\" [\"Tema\"] [--reemplazar]");
    Console.Error.WriteLine("     dotnet run herramientas/AgregarPartitura.cs -- --lote lista.csv");
    return 1;
}

var pedidas = esLote
    ? File.ReadLines(datos[1]).Skip(1).Where(l => l.Length > 0).Select(l => l.Split(';')).ToArray()
    : [datos];

var cantos = JsonSerializer.Deserialize(File.ReadAllText(Catalogo), CatalogoJson.Default.ListCanto)!;
Directory.CreateDirectory(Nube);
var agregadas = 0;
foreach (var p in pedidas)
{
    if (Agregar(p[0], p[1].Trim(), Opcional(p, 2), Opcional(p, 3))) agregadas++;
}

// El catálogo se guarda al final: si un PDF está dañado, no queda a medias.
File.WriteAllText(Catalogo, JsonSerializer.Serialize(cantos, CatalogoJson.Default.ListCanto));
Console.WriteLine($"{agregadas} agregadas de {pedidas.Length}. Siguiente paso: ./herramientas/publicar-partituras.ps1");
return 0;

bool Agregar(string ruta, string titulo, string? tema, string? otroTitulo)
{
    var bytes = File.ReadAllBytes(ruta);
    var huella = Convert.ToHexStringLower(SHA256.HashData(bytes));

    // El mismo canto puede estar guardado con otro título: se compara también el PDF.
    var buscado = Texto.Normalizar(titulo);
    var posicion = cantos.FindIndex(c => Texto.Normalizar(c.Titulo) == buscado || Texto.Normalizar(c.OtroTitulo) == buscado);
    var mismoPdf = cantos.FindIndex(c => c.Sha256 == huella);
    if (mismoPdf >= 0) return Repetida(titulo, cantos[mismoPdf]);
    if (posicion >= 0 && cantos[posicion].Archivo is not null && !reemplazar) return Repetida(titulo, cantos[posicion]);

    using var pdf = PdfDocument.Open(bytes); // lanza un error si no es un PDF válido
    if (pdf.NumberOfPages == 0) throw new InvalidDataException($"{ruta}: el PDF no tiene páginas.");

    var canto = posicion >= 0 ? cantos[posicion] : new Canto { Id = buscado.Replace(' ', '-'), Titulo = titulo };
    canto = canto with
    {
        OtroTitulo = otroTitulo ?? canto.OtroTitulo,
        Tema = tema ?? canto.Tema,
        Archivo = canto.Id + ".pdf",
        Paginas = pdf.NumberOfPages,
        Bytes = bytes.Length,
        Sha256 = huella,
    };

    File.WriteAllBytes(Path.Combine(Nube, canto.Archivo), bytes);
    if (posicion >= 0) cantos[posicion] = canto; else cantos.Add(canto);
    if (!esLote) Console.WriteLine($"Agregada: {canto.Titulo} ({canto.Paginas} páginas)");
    return true;
}

static string? Opcional(string[] campos, int i) => i < campos.Length && campos[i].Trim() is { Length: > 0 } valor ? valor : null;

static bool Repetida(string titulo, Canto canto)
{
    Console.WriteLine($"Ya estaba: {titulo} -> {canto.Titulo}");
    return false;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<Canto>))]
partial class CatalogoJson : JsonSerializerContext;
