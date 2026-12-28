namespace Orfeon.App.Servicios;

/// <summary>Recuerda la búsqueda y el canto abierto, para volver a la lista tal como estaba.</summary>
public sealed class EstadoLista
{
    public string Consulta { get; set; } = "";
    public string? UltimoCanto { get; set; }
}
