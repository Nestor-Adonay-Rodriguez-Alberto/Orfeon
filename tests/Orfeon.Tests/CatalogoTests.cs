using System.Text.Json;
using Orfeon.Core;

namespace Orfeon.Tests;

/// <summary>Revisa el catálogo real, para que un error al agregar un canto no llegue a los teléfonos.</summary>
public class CatalogoTests
{
    private static readonly List<Canto> Cantos = JsonSerializer.Deserialize<List<Canto>>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "catalogo.json")), JsonSerializerOptions.Web)!;

    [Fact]
    public void No_hay_cantos_repetidos()
    {
        Assert.Empty(Cantos.GroupBy(c => c.Id).Where(g => g.Count() > 1).Select(g => g.Key));
        Assert.Empty(Cantos.Where(c => c.Sha256 is not null).GroupBy(c => c.Sha256).Where(g => g.Count() > 1).Select(g => g.First().Titulo));
    }

    [Fact]
    public void Cada_partitura_tiene_todos_sus_datos() =>
        Assert.All(Cantos.Where(c => c.Archivo is not null), c =>
        {
            Assert.Equal(c.Id + ".pdf", c.Archivo);
            Assert.True(c.Paginas > 0 && c.Bytes > 0, c.Titulo);
            Assert.Equal(64, c.Sha256?.Length);
        });
}
