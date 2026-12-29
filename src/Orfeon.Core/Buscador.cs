using System.Text.RegularExpressions;

namespace Orfeon.Core;

/// <summary>Busca cantos por título, otro título o tema, sin importar tildes ni el orden de las palabras.</summary>
public sealed class Buscador
{
    // Normalizar cuesta trabajo: se hace una sola vez, no en cada tecla.
    private readonly Entrada[] _entradas;

    public Buscador(IEnumerable<Canto> cantos) =>
        _entradas = cantos
            .Select(c => new Entrada(c, Texto.Normalizar(c.Titulo), Texto.Normalizar($"{c.OtroTitulo} {c.Tema}")))
            .OrderBy(e => ParaOrdenar(e.Titulo), StringComparer.Ordinal)
            .ToArray();

    public IReadOnlyList<Canto> Buscar(string? consulta)
    {
        var buscado = Texto.Normalizar(consulta);
        if (buscado.Length == 0) return [.. _entradas.Select(e => e.Canto)];

        var palabras = buscado.Split(' ');
        return [.. _entradas
            .Select(e => (e.Canto, Puntos: Puntuar(e, buscado, palabras)))
            .Where(r => r.Puntos > 0)
            .OrderByDescending(r => r.Puntos) // es estable: los empates siguen en orden alfabético
            .Select(r => r.Canto)];
    }

    public Canto? PorId(string id) => _entradas.FirstOrDefault(e => e.Canto.Id == id)?.Canto;

    // "salmo 20" -> "salmo 0020": sin los ceros, el 100 quedaría antes que el 20.
    private static string ParaOrdenar(string titulo) => Regex.Replace(titulo, @"\d+", n => n.Value.PadLeft(4, '0'));

    private static int Puntuar(Entrada e, string buscado, string[] palabras)
    {
        if (e.Titulo.StartsWith(buscado, StringComparison.Ordinal)) return 4;
        if ($" {e.Titulo}".Contains($" {buscado}", StringComparison.Ordinal)) return 3;
        if (palabras.All(p => e.Titulo.Contains(p, StringComparison.Ordinal))) return 2;
        if (palabras.All(p => e.Titulo.Contains(p, StringComparison.Ordinal) || e.Extra.Contains(p, StringComparison.Ordinal))) return 1;
        return 0;
    }

    private sealed record Entrada(Canto Canto, string Titulo, string Extra);
}
