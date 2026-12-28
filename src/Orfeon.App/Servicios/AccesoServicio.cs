using System.Net;
using Microsoft.JSInterop;

namespace Orfeon.App.Servicios;

public enum ResultadoCodigo { Correcto, Incorrecto, SinConexion }

/// <summary>Lo que JavaScript necesita para pedir una partitura a la API.</summary>
public sealed record Acceso(string Api, string? Codigo);

/// <summary>Comprueba el código del coro y lo recuerda en este dispositivo.</summary>
public sealed class AccesoServicio(HttpClient http, IJSRuntime js, IConfiguration configuracion)
{
    private const string Clave = "codigo-coro";
    private string? _codigo;
    private bool _leido;

    // En Azure la API vive en el mismo sitio que la app. En desarrollo está en otro puerto.
    private string Api => new Uri(http.BaseAddress!, configuracion["Api"] ?? "api/").ToString();

    public async Task<Acceso> ObtenerAsync()
    {
        if (!_leido)
        {
            _codigo = await js.InvokeAsync<string?>("localStorage.getItem", Clave);
            _leido = true;
        }
        return new Acceso(Api, _codigo);
    }

    public async Task<ResultadoCodigo> ProbarAsync(string codigo)
    {
        var escrito = codigo.Trim();
        using var peticion = new HttpRequestMessage(HttpMethod.Get, Api + "acceso");
        // Los encabezados solo admiten letras simples; así también funcionan la ñ y las tildes.
        peticion.Headers.Add("X-Codigo-Coro", Uri.EscapeDataString(escrito));
        try
        {
            using var respuesta = await http.SendAsync(peticion);
            if (respuesta.StatusCode == HttpStatusCode.Unauthorized) return ResultadoCodigo.Incorrecto;
            if (respuesta.StatusCode != HttpStatusCode.NoContent) return ResultadoCodigo.SinConexion;
        }
        catch (HttpRequestException)
        {
            return ResultadoCodigo.SinConexion;
        }

        await js.InvokeVoidAsync("localStorage.setItem", Clave, escrito);
        (_codigo, _leido) = (escrito, true);
        return ResultadoCodigo.Correcto;
    }

    /// <summary>El servidor ya no acepta el código guardado: hay que pedirlo otra vez.</summary>
    public async Task OlvidarAsync()
    {
        (_codigo, _leido) = (null, true);
        await js.InvokeVoidAsync("localStorage.removeItem", Clave);
    }
}
