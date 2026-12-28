using Orfeon.Core;

namespace Orfeon.Tests;

public class TamanoTests
{
    [Theory]
    [InlineData(200, "1 KB")]
    [InlineData(84_000, "82 KB")]
    [InlineData(8_912_896, "8.5 MB")]
    [InlineData(2_147_483_648, "2 GB")]
    public void Escribe_el_tamano_en_la_unidad_mas_clara(long bytes, string esperado) =>
        Assert.Equal(esperado, Tamano.Legible(bytes));
}
