namespace Orfeon.Core;

public readonly record struct Fragmento(string Texto, bool Resaltado);

public static class Resaltador
{
    /// <summary>Parte un título en trozos para marcar lo que coincide con la búsqueda.</summary>
    public static IReadOnlyList<Fragmento> Partir(string titulo, string? consulta)
    {
        var palabras = Texto.Normalizar(consulta).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length == 0) return [new(titulo, false)];

        // Letra por letra, para que cada posición siga correspondiendo al título original.
        var plano = string.Concat(titulo.Select(c => Texto.Normalizar(c.ToString()) is [var letra] ? letra : ' '));
        var marcadas = new bool[titulo.Length];
        foreach (var palabra in palabras)
            for (var i = plano.IndexOf(palabra, StringComparison.Ordinal); i >= 0; i = plano.IndexOf(palabra, i + 1, StringComparison.Ordinal))
                Array.Fill(marcadas, true, i, palabra.Length);

        var fragmentos = new List<Fragmento>();
        for (int inicio = 0, i = 1; i <= titulo.Length; i++)
        {
            if (i < titulo.Length && marcadas[i] == marcadas[inicio]) continue;
            fragmentos.Add(new(titulo[inicio..i], marcadas[inicio]));
            inicio = i;
        }
        return fragmentos;
    }
}
