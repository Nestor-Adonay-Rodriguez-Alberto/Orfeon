#:project ../src/Orfeon.Core
#:package PdfPig@0.1.11
#:property PublishAot=false

// Agrega una partitura: revisa el PDF, lo copia a "partituras-nube" y actualiza catalogo.json.
// Uso, desde la carpeta Orfeon:
//   dotnet run herramientas/AgregarPartitura.cs -- "ruta/del.pdf" "Título del canto" "Tema"
// El tema es opcional. Para cambiar un PDF que ya existe, agrega --reemplazar al final.

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Orfeon.Core;
using UglyToad.PdfPig;

const string Catalogo = "src/Orfeon.App/wwwroot/catalogo.json";
const string Nube = "partituras-nube";

var reemplazar = args.Contains("--reemplazar");
var datos = args.Where(a => a != "--reemplazar").ToArray();
if (datos.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Uso: dotnet run herramientas/AgregarPartitura.cs -- \"ruta.pdf\" \"Título\" [\"Tema\"] [--reemplazar]");
    return 1;
}
var (ruta, titulo, tema) = (datos[0], datos[1].Trim(), datos.ElementAtOrDefault(2));

var cantos = JsonSerializer.Deserialize(File.ReadAllText(Catalogo), CatalogoJson.Default.ListCanto)!;
var bytes = File.ReadAllBytes(ruta);
var huella = Convert.ToHexStringLower(SHA256.HashData(bytes));

// El mismo canto puede estar guardado con otro título: se compara también el PDF.
var buscado = Texto.Normalizar(titulo);
var posicion = cantos.FindIndex(c => Texto.Normalizar(c.Titulo) == buscado || Texto.Normalizar(c.OtroTitulo ?? "") == buscado);
var mismoPdf = cantos.FindIndex(c => c.Sha256 == huella);
if (mismoPdf >= 0) return Repetida(cantos[mismoPdf]);
if (posicion >= 0 && cantos[posicion].Archivo is not null && !reemplazar) return Repetida(cantos[posicion]);

using var pdf = PdfDocument.Open(bytes); // lanza un error si no es un PDF válido
if (pdf.NumberOfPages == 0) throw new InvalidDataException("El PDF no tiene páginas.");

var canto = posicion >= 0 ? cantos[posicion] : new Canto { Id = buscado.Replace(' ', '-'), Titulo = titulo };
canto = canto with
{
    Tema = tema ?? canto.Tema,
    Archivo = canto.Id + ".pdf",
    Paginas = pdf.NumberOfPages,
    Bytes = bytes.Length,
    Sha256 = huella,
};

Directory.CreateDirectory(Nube);
File.WriteAllBytes(Path.Combine(Nube, canto.Archivo), bytes);
if (posicion >= 0) cantos[posicion] = canto; else cantos.Add(canto);
File.WriteAllText(Catalogo, JsonSerializer.Serialize(cantos, CatalogoJson.Default.ListCanto));

Console.WriteLine($"Agregada: {canto.Titulo} ({canto.Paginas} páginas). Para publicarla: ./herramientas/publicar-partituras.ps1");
return 0;

int Repetida(Canto c)
{
    Console.WriteLine($"Ya estaba: {titulo} -> {c.Titulo}");
    return 0;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(List<Canto>))]
partial class CatalogoJson : JsonSerializerContext;
