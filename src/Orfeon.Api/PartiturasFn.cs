using System.Text.RegularExpressions;
using Azure;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Orfeon.Core;

namespace Orfeon.Api;

public sealed partial class PartiturasFn(CodigoCoro codigo, BlobContainerClient contenedor)
{
    private const string Encabezado = "X-Codigo-Coro";

    /// <summary>GET /api/acceso: dice si el código es correcto.</summary>
    [Function("Acceso")]
    public async Task<IActionResult> Acceso(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "acceso")] HttpRequest peticion) =>
        await TieneAccesoAsync(peticion) ? new NoContentResult() : new UnauthorizedResult();

    /// <summary>GET /api/partituras/dile.pdf: entrega el PDF, solo con el código correcto.</summary>
    [Function("Partitura")]
    public async Task<IActionResult> Partitura(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "partituras/{archivo}")] HttpRequest peticion,
        string archivo)
    {
        // Primero el permiso: sin código no se revela ni qué archivos existen.
        if (!await TieneAccesoAsync(peticion)) return new UnauthorizedResult();
        if (!NombreValido().IsMatch(archivo)) return new NotFoundResult();

        try
        {
            var cancelar = peticion.HttpContext.RequestAborted;
            var blob = await contenedor.GetBlobClient(archivo).DownloadStreamingAsync(cancellationToken: cancelar);
            peticion.HttpContext.Response.Headers.CacheControl = "private, no-store"; // que ningún intermediario guarde copia
            return new FileStreamResult(blob.Value.Content, "application/pdf");
        }
        catch (RequestFailedException ex) when (ex.Status == StatusCodes.Status404NotFound)
        {
            return new NotFoundResult();
        }
    }

    private async Task<bool> TieneAccesoAsync(HttpRequest peticion)
    {
        if (codigo.Coincide(Uri.UnescapeDataString(peticion.Headers[Encabezado].ToString()))) return true;
        await Task.Delay(500); // hace más lento probar muchos códigos seguidos
        return false;
    }

    [GeneratedRegex(@"^[a-z0-9-]+\.pdf\z")]
    private static partial Regex NombreValido();
}
