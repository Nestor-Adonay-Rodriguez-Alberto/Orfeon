#:package Azure.Storage.Blobs@12.30.2
#:property PublishAot=false

// Sube a Blob Storage las partituras nuevas o cambiadas de la carpeta "partituras-nube".
// Uso, desde la carpeta Orfeon:  dotnet run herramientas/SubirPartituras.cs
// Sin configurar nada usa Azurite. Para Azure, pon la cadena de conexión en la variable PARTITURAS_STORAGE.

using System.Security.Cryptography;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

var conexion = Environment.GetEnvironmentVariable("PARTITURAS_STORAGE") ?? "UseDevelopmentStorage=true";
var contenedor = new BlobContainerClient(conexion, "partituras");
await contenedor.CreateIfNotExistsAsync(PublicAccessType.None); // privado: solo entra la API

var enLaNube = new Dictionary<string, byte[]?>();
await foreach (var blob in contenedor.GetBlobsAsync()) enLaNube[blob.Name] = blob.Properties.ContentHash;

var subidas = 0;
foreach (var ruta in Directory.GetFiles("partituras-nube", "*.pdf"))
{
    var bytes = File.ReadAllBytes(ruta);
    var md5 = MD5.HashData(bytes);
    var nombre = Path.GetFileName(ruta);
    if (enLaNube.TryGetValue(nombre, out var actual) && actual is not null && actual.AsSpan().SequenceEqual(md5)) continue;

    await contenedor.GetBlobClient(nombre).UploadAsync(BinaryData.FromBytes(bytes), new BlobUploadOptions
    {
        HttpHeaders = new BlobHttpHeaders { ContentType = "application/pdf", ContentHash = md5 },
    });
    subidas++;
}
Console.WriteLine($"{subidas} subidas, contenedor {contenedor.Uri}");
