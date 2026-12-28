using System.Security.Cryptography;
using System.Text;

namespace Orfeon.Core;

/// <summary>El código compartido que protege las partituras.</summary>
public sealed class CodigoCoro(string? correcto)
{
    public const int LargoMinimo = 8;

    /// <summary>Si el código no está configurado o es muy corto, no entra nadie.</summary>
    public bool Coincide(string? enviado)
    {
        var esperado = correcto?.Trim() ?? "";
        if (esperado.Length < LargoMinimo || string.IsNullOrWhiteSpace(enviado)) return false;

        // Tarda lo mismo acierte o falle, para no dar pistas de cuántas letras eran correctas.
        return CryptographicOperations.FixedTimeEquals(Huella(esperado), Huella(enviado.Trim()));
    }

    private static byte[] Huella(string texto) => SHA256.HashData(Encoding.UTF8.GetBytes(texto));
}
