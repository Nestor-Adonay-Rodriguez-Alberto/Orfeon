using Orfeon.Core;

namespace Orfeon.Tests;

public class CodigoCoroTests
{
    [Theory]
    [InlineData("coro-de-prueba", true)]
    [InlineData("  coro-de-prueba ", true)] // el teclado del teléfono suele agregar un espacio
    [InlineData("Coro-de-prueba", false)]
    [InlineData("coro-de-prueb", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Solo_acepta_el_codigo_exacto(string? enviado, bool esperado) =>
        Assert.Equal(esperado, new CodigoCoro("coro-de-prueba").Coincide(enviado));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("corto")]
    public void Sin_un_codigo_bien_configurado_no_entra_nadie(string? configurado) =>
        Assert.False(new CodigoCoro(configurado).Coincide(configurado));
}
