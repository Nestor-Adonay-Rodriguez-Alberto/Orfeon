using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Orfeon.Core;

var builder = FunctionsApplication.CreateBuilder(args);
builder.ConfigureFunctionsWebApplication();

// Los secretos vienen de la configuración: local.settings.json en tu PC, y el portal en Azure. Nunca del código.
builder.Services.AddSingleton(sp => new CodigoCoro(sp.GetRequiredService<IConfiguration>()["CODIGO_CORO"]));
builder.Services.AddSingleton(sp => new BlobContainerClient(
    sp.GetRequiredService<IConfiguration>()["PARTITURAS_STORAGE"]
        ?? throw new InvalidOperationException("Falta configurar PARTITURAS_STORAGE."),
    "partituras"));

builder.Build().Run();
