namespace Orfeon.Core;

/// <summary>Un canto del repertorio, tal como viene en catalogo.json.</summary>
public sealed record Canto
{
    public required string Id { get; init; }
    public required string Titulo { get; init; }

    /// <summary>Otro título con el que también se conoce. El buscador lo tiene en cuenta.</summary>
    public string? OtroTitulo { get; init; }

    public string? Tema { get; init; }

    /// <summary>Nombre del PDF. Es null cuando todavía no tenemos la partitura.</summary>
    public string? Archivo { get; init; }

    public int Paginas { get; init; }
    public long Bytes { get; init; }

    /// <summary>Huella del PDF. Servirá para descargar solo los que cambien.</summary>
    public string? Sha256 { get; init; }
}
