// Almacén de partituras: guarda los PDF en el teléfono (Cache Storage) para usarlos sin internet.
const CAJA = 'partituras-v1';
const A_LA_VEZ = 4;
const CODIGO_INCORRECTO = 'codigo-incorrecto';
const FALLOS_SEGUIDOS = 3; // con tantos fallos juntos, lo más probable es que no haya conexión

// La huella forma parte de la clave: si el PDF cambia, la clave también, y se vuelve a descargar solo ese.
const clave = (canto) => new URL(`partituras/${canto.archivo}?huella=${canto.sha256}`, document.baseURI).href;

let cancelar = null;

/** Archivos de la lista que todavía no están guardados. */
export async function faltantes(cantos) {
  const caja = await caches.open(CAJA);
  const guardados = new Set((await caja.keys()).map((peticion) => peticion.url));
  return cantos.filter((c) => !guardados.has(clave(c))).map((c) => c.archivo);
}

/** Devuelve la partitura guardada. Si no está, la descarga y la guarda. */
export async function obtener(canto, acceso) {
  const guardada = await caches.match(clave(canto), { cacheName: CAJA });
  if (guardada) return guardada.blob();
  const archivo = await traer(canto, acceso);
  try {
    await guardar(await caches.open(CAJA), canto, archivo);
  } catch { /* sin espacio: al menos se puede ver ahora */ }
  return archivo;
}

/** Descarga lo que falte. Si se interrumpe, la próxima vez continúa donde quedó. */
export async function descargarTodo(cantos, acceso, dotnet) {
  cancelar?.abort();
  const control = (cancelar = new AbortController());
  // Pide al sistema que no borre estos datos cuando falte espacio.
  await navigator.storage?.persist?.().catch(() => false);

  const caja = await caches.open(CAJA);
  const nombres = new Set(await faltantes(cantos));
  const pendientes = cantos.filter((c) => nombres.has(c.archivo));
  let guardadas = cantos.length - pendientes.length;
  let fallos = 0;
  let seguidos = 0;
  let motivo = null;

  async function trabajar() {
    while (pendientes.length > 0 && motivo === null) {
      const canto = pendientes.shift();
      try {
        await guardar(caja, canto, await traer(canto, acceso, control.signal));
        seguidos = 0;
        guardadas++;
        dotnet.invokeMethodAsync('Avance', guardadas);
      } catch (error) {
        if (control.signal.aborted) motivo ??= 'pausada';
        else if (error.message === CODIGO_INCORRECTO) motivo ??= CODIGO_INCORRECTO;
        else if (error.name === 'QuotaExceededError') motivo ??= 'sin-espacio';
        else {
          fallos++;
          if (++seguidos >= FALLOS_SEGUIDOS) motivo ??= 'incompleta';
        }
      }
    }
  }
  await Promise.all(Array.from({ length: A_LA_VEZ }, trabajar));
  if (cancelar === control) cancelar = null;

  if (motivo === null && fallos === 0) await limpiar(caja, cantos);
  return motivo ?? (fallos > 0 ? 'incompleta' : 'completa');
}

export function pausar() {
  cancelar?.abort();
}

// acceso = { api, codigo }. La API solo entrega el PDF si el código del coro es correcto.
async function traer(canto, acceso, signal) {
  if (!acceso.codigo) throw new Error(CODIGO_INCORRECTO);
  const headers = { 'X-Codigo-Coro': encodeURIComponent(acceso.codigo) };
  const respuesta = await fetch(`${acceso.api}partituras/${canto.archivo}`, { signal, headers, cache: 'no-store' });
  if (respuesta.status === 401) throw new Error(CODIGO_INCORRECTO);
  if (!respuesta.ok) throw new Error(`${canto.archivo}: respuesta ${respuesta.status}`);
  const bytes = await respuesta.arrayBuffer();
  if (bytes.byteLength !== canto.bytes || (await huella(bytes)) !== canto.sha256) {
    throw new Error(`${canto.archivo}: llegó incompleto o dañado`);
  }
  return new Blob([bytes], { type: 'application/pdf' });
}

async function huella(bytes) {
  const resumen = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes));
  return Array.from(resumen, (b) => b.toString(16).padStart(2, '0')).join('');
}

const guardar = (caja, canto, archivo) =>
  caja.put(clave(canto), new Response(archivo, { headers: { 'Content-Type': 'application/pdf' } }));

// Borra versiones viejas y cantos que salieron del repertorio.
async function limpiar(caja, cantos) {
  const vigentes = new Set(cantos.map(clave));
  const peticiones = await caja.keys();
  await Promise.all(peticiones.filter((p) => !vigentes.has(p.url)).map((p) => caja.delete(p)));
}
