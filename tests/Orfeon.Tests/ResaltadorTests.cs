using Orfeon.Core;

namespace Orfeon.Tests;

public class ResaltadorTests
{
    [Fact]
    public void Marca_la_coincidencia_y_conserva_la_tilde() =>
        Assert.Equal([new("Imposible mentirle al ", false), new("corazón", true)],
            Resaltador.Partir("Imposible mentirle al corazón", "corazon"));

    [Fact]
    public void Sin_busqueda_no_marca_nada() =>
        Assert.Equal([new("Dile", false)], Resaltador.Partir("Dile", ""));

    [Theory]
    [InlineData("Te loamos, Te glorificamos", "te glo")]
    [InlineData("Aleluya, oh Creador", "oh")]
    [InlineData("Dile", "otra cosa")]
    public void Nunca_pierde_letras_del_titulo(string titulo, string consulta) =>
        Assert.Equal(titulo, string.Concat(Resaltador.Partir(titulo, consulta).Select(f => f.Texto)));
}
