using Orfeon.Core;

namespace Orfeon.Tests;

public class BuscadorTests
{
    private static readonly Buscador Buscador = new(
    [
        Crear("Imposible mentirle al corazón"),
        Crear("Gran apóstol del Señor", tema: "Elección"),
        Crear("El apóstol de la consolación", tema: "Elección"),
        Crear("Señor piedad", tema: "Santa Cena"),
        Crear("La obra del Señor"),
        Crear("Jesucristo mi alma te alaba", otro: "Mi alma te alaba"),
        Crear("Quiere ser salvo", otro: "Quieres ser salvo"),
    ]);

    private static Canto Crear(string titulo, string? tema = null, string? otro = null) =>
        new() { Id = titulo, Titulo = titulo, Tema = tema, OtroTitulo = otro };

    private static string[] Titulos(string? consulta) => [.. Buscador.Buscar(consulta).Select(c => c.Titulo)];

    [Theory]
    [InlineData("corazon")]
    [InlineData("CORAZÓN")]
    [InlineData("  corazón ")]
    [InlineData("coraz")]
    public void Encuentra_sin_importar_tildes_mayusculas_ni_espacios(string consulta) =>
        Assert.Equal(["Imposible mentirle al corazón"], Titulos(consulta));

    [Fact]
    public void Encuentra_las_palabras_en_cualquier_orden() =>
        Assert.Equal(["Gran apóstol del Señor"], Titulos("señor apostol"));

    [Fact]
    public void Primero_salen_los_que_empiezan_con_lo_buscado() =>
        Assert.Equal(["Señor piedad", "Gran apóstol del Señor", "La obra del Señor"], Titulos("senor"));

    [Fact]
    public void Tambien_busca_por_tema() =>
        Assert.Equal(["El apóstol de la consolación", "Gran apóstol del Señor"], Titulos("eleccion"));

    [Fact]
    public void Tambien_busca_por_el_otro_titulo() =>
        Assert.Equal(["Quiere ser salvo"], Titulos("quieres"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("¡!")]
    public void Sin_texto_devuelve_todo_en_orden_alfabetico(string? consulta)
    {
        var titulos = Titulos(consulta);
        Assert.Equal(7, titulos.Length);
        Assert.Equal("El apóstol de la consolación", titulos[0]);
    }

    [Fact]
    public void Encuentra_un_canto_por_su_id()
    {
        Assert.Equal("Señor piedad", Buscador.PorId("Señor piedad")?.Titulo);
        Assert.Null(Buscador.PorId("no-existe"));
    }

    [Fact]
    public void Sin_coincidencias_devuelve_vacio() => Assert.Empty(Titulos("xyz"));

    [Fact]
    public void Los_numeros_se_ordenan_por_su_valor()
    {
        Canto[] salmos = [new() { Id = "a", Titulo = "Salmo 100" }, new() { Id = "b", Titulo = "Salmo 20" }, new() { Id = "c", Titulo = "Salmo 8" }];
        Assert.Equal(["Salmo 8", "Salmo 20", "Salmo 100"], new Buscador(salmos).Buscar(null).Select(c => c.Titulo));
    }
}
