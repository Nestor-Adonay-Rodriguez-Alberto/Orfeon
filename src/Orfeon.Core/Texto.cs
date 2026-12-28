using System.Globalization;
using System.Text;

namespace Orfeon.Core;

public static class Texto
{
    /// <summary>"¡Mi Corazón!" -> "mi corazon": sin tildes, mayúsculas ni signos.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";

        var resultado = new StringBuilder(texto.Length);
        // FormD separa "ó" en "o" + tilde, y así la tilde se puede descartar.
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;

            if (char.IsLetterOrDigit(c)) resultado.Append(char.ToLowerInvariant(c));
            else if (resultado.Length > 0 && resultado[^1] != ' ') resultado.Append(' ');
        }
        return resultado.ToString().TrimEnd();
    }
}
