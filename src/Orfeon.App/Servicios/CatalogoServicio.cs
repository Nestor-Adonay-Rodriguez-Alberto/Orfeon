using System.Net.Http.Json;
using Orfeon.Core;

namespace Orfeon.App.Servicios;

/// <summary>Carga el catálogo una sola vez y lo comparte con todas las pantallas.</summary>
public sealed class CatalogoServicio(HttpClient http)
{
    private Buscador? _buscador;

    public async Task<Buscador> ObtenerAsync()
    {
        if (_buscador is not null) return _buscador;

        var cantos = await http.GetFromJsonAsync<List<Canto>>("catalogo.json")
            ?? throw new InvalidOperationException("El catálogo está vacío.");
        return _buscador = new Buscador(cantos);
    }
}
