using Microsoft.JSInterop;
using Orfeon.Core;

namespace Orfeon.App.Servicios;

public enum EstadoDescarga { Comprobando, SinCodigo, Pendiente, Descargando, Pausada, Incompleta, SinEspacio, Completa, NoDisponible }

/// <summary>
/// Lleva la cuenta de las partituras guardadas en el teléfono.
/// Es un servicio y no parte de una pantalla para que la descarga siga aunque se abra un canto.
/// </summary>
public sealed class DescargasServicio(IJSRuntime js, CatalogoServicio catalogo, AccesoServicio acceso) : IAsyncDisposable
{
    private IJSObjectReference? _almacen;
    private DotNetObjectReference<DescargasServicio>? _yo;

    public EstadoDescarga Estado { get; private set; } = EstadoDescarga.Comprobando;
    public int Total { get; private set; }
    public int Guardadas { get; private set; }
    public long BytesPendientes { get; private set; }

    /// <summary>Avisa a las pantallas que deben volver a dibujarse.</summary>
    public event Action? Cambio;

    public async Task ComprobarAsync()
    {
        if (Estado == EstadoDescarga.Descargando) return;
        try
        {
            var cantos = await ConPartituraAsync();
            // (object): sin esto, C# repartiría el arreglo en un argumento por canto.
            var faltantes = (await (await AlmacenAsync()).InvokeAsync<string[]>("faltantes", (object)cantos)).ToHashSet();
            Total = cantos.Length;
            Guardadas = Total - faltantes.Count;
            BytesPendientes = cantos.Where(c => faltantes.Contains(c.Archivo!)).Sum(c => c.Bytes);

            if (faltantes.Count == 0) Estado = EstadoDescarga.Completa;
            else if ((await acceso.ObtenerAsync()).Codigo is null) Estado = EstadoDescarga.SinCodigo;
            else if (Estado is EstadoDescarga.Comprobando or EstadoDescarga.SinCodigo or EstadoDescarga.Completa) Estado = EstadoDescarga.Pendiente;
        }
        catch (JSException)
        {
            Estado = EstadoDescarga.NoDisponible; // por ejemplo, en una ventana privada
        }
        Cambio?.Invoke();
    }

    public async Task DescargarAsync()
    {
        if (Estado == EstadoDescarga.Descargando) return;
        Estado = EstadoDescarga.Descargando;
        Cambio?.Invoke();

        string resultado;
        try
        {
            _yo ??= DotNetObjectReference.Create(this);
            resultado = await (await AlmacenAsync()).InvokeAsync<string>("descargarTodo", await ConPartituraAsync(), await acceso.ObtenerAsync(), _yo);
            if (resultado == "codigo-incorrecto") await acceso.OlvidarAsync(); // cambió el código: se pide de nuevo
        }
        catch (JSException)
        {
            resultado = "incompleta";
        }

        Estado = resultado switch
        {
            "completa" => EstadoDescarga.Completa,
            "pausada" => EstadoDescarga.Pausada,
            "sin-espacio" => EstadoDescarga.SinEspacio,
            _ => EstadoDescarga.Incompleta,
        };
        await ComprobarAsync();
    }

    public async Task PausarAsync() => await (await AlmacenAsync()).InvokeVoidAsync("pausar");

    /// <summary>JavaScript lo llama cada vez que termina de guardar una partitura.</summary>
    [JSInvokable]
    public void Avance(int guardadas)
    {
        Guardadas = guardadas;
        Cambio?.Invoke();
    }

    private async Task<Canto[]> ConPartituraAsync() =>
        [.. (await catalogo.ObtenerAsync()).Buscar(null).Where(c => c.Archivo is not null)];

    private async Task<IJSObjectReference> AlmacenAsync() =>
        _almacen ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/almacen.js");

    public async ValueTask DisposeAsync()
    {
        _yo?.Dispose();
        if (_almacen is not null) await _almacen.DisposeAsync();
    }
}
