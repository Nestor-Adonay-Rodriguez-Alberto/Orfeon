#:project ../src/Orfeon.Core
#:property PublishAot=false

// Crea wwwroot/catalogo.json a partir del reporte de descarga y copia los PDF a "partituras-nube",
// la carpeta que se sube a Blob Storage.
// Uso, desde la carpeta Orfeon:  dotnet run herramientas/GenerarCatalogo.cs

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Orfeon.Core;

const string Web = "src/Orfeon.App/wwwroot";
const string Nube = "partituras-nube";
Directory.CreateDirectory(Nube);

// Erratas de la lista original. El Excel no se modifica.
var correcciones = new Dictionary<string, string>
{
    ["En las ala de su amor"] = "En las alas de su amor",
    ["En memoria tuyo es hecho"] = "En memoria tuya es hecho",
    ["hasta la eternidad"] = "Hasta la eternidad",
};

var cantos = File.ReadLines("reporte-partituras.csv").Skip(1).Select(linea =>
{
    var c = linea.Split(';');
    var (titulo, enElSitio, tema, paginas, archivo) = (c[1], c[3], c[4], c[5], c[7]);
    var corregido = correcciones.GetValueOrDefault(titulo, titulo);
    var canto = new Canto
    {
        Id = Texto.Normalizar(corregido).Replace(' ', '-'),
        Titulo = corregido,
        OtroTitulo = enElSitio != "" && Texto.Normalizar(enElSitio) != Texto.Normalizar(corregido) ? enElSitio : null,
        Tema = tema == "" ? null : tema,
    };
    if (archivo == "") return canto;

    var pdf = File.ReadAllBytes(Path.Combine("partituras", archivo));
    var destino = canto.Id + ".pdf";
    File.WriteAllBytes(Path.Combine(Nube, destino), pdf);
    return canto with
    {
        Archivo = destino,
        Paginas = int.Parse(paginas),
        Bytes = pdf.Length,
        Sha256 = Convert.ToHexStringLower(SHA256.HashData(pdf)),
    };
}).ToList();

if (cantos.DistinctBy(c => c.Id).Count() != cantos.Count) throw new InvalidOperationException("Hay cantos con el mismo Id.");

File.WriteAllText(Path.Combine(Web, "catalogo.json"), JsonSerializer.Serialize(cantos, CatalogoJson.Default.ListCanto));
Console.WriteLine($"{cantos.Count} cantos, {cantos.Count(c => c.Archivo is not null)} con partitura");

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<Canto>))]
partial class CatalogoJson : JsonSerializerContext;
