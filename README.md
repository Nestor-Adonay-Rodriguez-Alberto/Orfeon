# Orfeón

App para que un coro lleve su repertorio en el teléfono y lo consulte **sin internet**. Se instala desde un link en iPhone y Android, busca por cualquier palabra del título y abre la partitura dentro de la app.

> Este repositorio contiene solo el código. Las partituras son obra de sus autores y no se incluyen.

## Cómo está dividida

```mermaid
flowchart LR
  subgraph Telefono[Teléfono]
    App[Orfeon.App<br/>Blazor WebAssembly]
    Cache[(PDF guardados)]
  end
  subgraph Azure
    Swa[Static Web Apps]
    Api[Orfeon.Api<br/>Azure Functions]
    Blob[(Blob Storage<br/>privado)]
  end
  Swa -- entrega la app --> App
  App -- código del coro --> Api
  Api -- lee el PDF --> Blob
  App -- abre sin internet --> Cache
```

| Proyecto | Qué hace |
|---|---|
| `src/Orfeon.App` | Pantallas, visor de PDF y modo sin internet. Corre en el teléfono |
| `src/Orfeon.Api` | Revisa el código del coro y entrega cada PDF. Corre en Azure |
| `src/Orfeon.Core` | Lógica compartida: búsqueda, catálogo y validación del código |
| `tests/Orfeon.Tests` | Pruebas de `Orfeon.Core` |
| `herramientas` | Programas para preparar el catálogo, subir partituras y publicar |

## Tecnologías

.NET 10, Blazor WebAssembly (PWA), Azure Functions, Azure Blob Storage, Azure Static Web Apps, PDF.js, xUnit y GitHub Actions.

## Ejecutarla en tu PC

Necesitas el SDK de .NET 10, Azure Functions Core Tools y Azurite.

1. Copia `src/Orfeon.Api/local.settings.example.json` como `local.settings.json` y cambia `CODIGO_CORO` (mínimo 8 caracteres).
2. Inicia Azurite.
3. Pon tus PDF en `partituras-nube` y súbelos: `dotnet run herramientas/SubirPartituras.cs`
4. API: `func start` dentro de `src/Orfeon.Api`
5. App: `dotnet run --project src/Orfeon.App --launch-profile http` y abre http://localhost:5213

Los nombres de los PDF deben coincidir con los de `src/Orfeon.App/wwwroot/catalogo.json`.

Pruebas: `dotnet test tests/Orfeon.Tests`

## Agregar una partitura

1. `dotnet run herramientas/AgregarPartitura.cs -- "ruta/del.pdf" "Título" "Tema"` revisa el PDF, evita repetidas y actualiza el catálogo.
2. `./herramientas/publicar-partituras.ps1` sube los PDF nuevos a Blob Storage y envía el catálogo a la rama `dev`. Necesita Azure CLI con sesión iniciada (`az login`).

## Publicación

Se trabaja en `dev` y se publica al pasar a `master` con un pull request. Cada push a `master` corre las pruebas, compila y publica en Azure con [GitHub Actions](.github/workflows/publicar.yml). Necesita el secreto `AZURE_STATIC_WEB_APPS_API_TOKEN` en el repositorio, y las variables `CODIGO_CORO` y `PARTITURAS_STORAGE` en la Static Web App.
