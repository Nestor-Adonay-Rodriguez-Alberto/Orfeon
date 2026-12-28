// Visor de partituras. PDF.js dibuja las páginas; aquí se maneja el zoom, el desplazamiento y la descarga.
import * as pdfjs from '../lib/pdfjs/pdf.min.mjs';
import { obtener } from './almacen.js';

const lib = new URL('../lib/pdfjs/', import.meta.url).href;
pdfjs.GlobalWorkerOptions.workerSrc = `${lib}pdf.worker.min.mjs`; // lee el PDF en otro hilo, sin congelar la pantalla

const ZOOM_MAXIMO = 4;
const ANCHO_MAXIMO = 900;
const PIXELES_MAXIMOS = 12_000_000; // Safari en iPhone no dibuja lienzos demasiado grandes

/** @param caja elemento con desplazamiento  @param dotnet componente de C# al que se avisa el cambio de página */
export async function abrir(caja, canto, acceso, dotnet) {
  const archivo = await obtener(canto, acceso); // del teléfono si está guardada; si no, de internet
  const tarea = pdfjs.getDocument({ data: await archivo.arrayBuffer(), standardFontDataUrl: `${lib}standard_fonts/` });
  const pdf = await tarea.promise;

  const cancelar = new AbortController();
  const señal = { signal: cancelar.signal };
  const hojas = document.createElement('div');
  hojas.className = 'hojas';
  const paginas = [];
  for (let n = 1; n <= pdf.numPages; n++) {
    const pagina = await pdf.getPage(n);
    const { width, height } = pagina.getViewport({ scale: 1 });
    const hoja = document.createElement('div');
    hoja.className = 'hoja';
    hoja.style.aspectRatio = `${width} / ${height}`;
    hoja.setAttribute('role', 'img');
    hoja.setAttribute('aria-label', `Página ${n} de ${pdf.numPages}`);
    hojas.append(hoja);
    paginas.push({ pagina, hoja, ancho: width, alto: height, cerca: false, dibujado: 0, trabajo: null });
  }
  caja.replaceChildren(hojas);

  let zoom = 1;
  let actual = 0;

  // ── Dibujar solo las páginas cercanas ──
  async function dibujar(p) {
    const css = p.hoja.clientWidth;
    const escala = Math.min((css * devicePixelRatio) / p.ancho, Math.sqrt(PIXELES_MAXIMOS / (p.ancho * p.alto)));
    if (!p.cerca || css === 0 || p.dibujado === escala) return;
    p.trabajo?.cancel();
    const lienzo = document.createElement('canvas');
    const viewport = p.pagina.getViewport({ scale: escala });
    lienzo.width = Math.floor(viewport.width);
    lienzo.height = Math.floor(viewport.height);
    const trabajo = (p.trabajo = p.pagina.render({ canvas: lienzo, viewport }));
    try {
      await trabajo.promise;
      p.hoja.replaceChildren(lienzo); // la imagen anterior se queda hasta que la nueva está lista
      p.dibujado = escala;
    } catch (error) {
      if (error.name !== 'RenderingCancelledException') throw error;
    } finally {
      if (p.trabajo === trabajo) p.trabajo = null;
    }
  }
  const vigilante = new IntersectionObserver((cambios) => {
    for (const cambio of cambios) {
      const p = paginas.find((x) => x.hoja === cambio.target);
      p.cerca = cambio.isIntersecting;
      if (p.cerca) dibujar(p);
      else { p.trabajo?.cancel(); p.hoja.replaceChildren(); p.dibujado = 0; } // libera memoria
    }
  }, { root: caja, rootMargin: '100% 0px' });

  // ── Zoom, manteniendo quieto el punto (x, y) de la pantalla ──
  let espera;
  function ajustar(nuevo, x = caja.clientWidth / 2, y = caja.clientHeight / 2) {
    nuevo = Math.min(ZOOM_MAXIMO, Math.max(1, nuevo));
    const margen = hojas.offsetLeft;
    const antes = hojas.offsetWidth || 1;
    const px = caja.scrollLeft + x - margen;
    const py = caja.scrollTop + y;
    zoom = nuevo;
    hojas.style.width = `${Math.min(caja.clientWidth, ANCHO_MAXIMO) * zoom}px`;
    const razon = hojas.offsetWidth / antes;
    caja.scrollLeft = px * razon + hojas.offsetLeft - x;
    caja.scrollTop = py * razon - y;
    clearTimeout(espera);
    espera = setTimeout(() => paginas.forEach(dibujar), 120);
  }

  // ── Gestos: pellizcar y doble toque ──
  let gesto = null;
  let ultimoToque = { t: 0, x: 0, y: 0 };
  const medir = ([a, b]) => {
    const r = caja.getBoundingClientRect();
    return {
      d: Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY),
      x: (a.clientX + b.clientX) / 2 - r.left,
      y: (a.clientY + b.clientY) / 2 - r.top,
    };
  };
  caja.addEventListener('touchstart', (e) => {
    if (e.touches.length !== 2) return;
    gesto = { ...medir(e.touches), zoom };
  }, { ...señal, passive: true });
  caja.addEventListener('touchmove', (e) => {
    if (!gesto || e.touches.length !== 2) return;
    e.preventDefault(); // evita que Safari amplíe toda la app
    const m = medir(e.touches);
    caja.scrollLeft -= m.x - gesto.x;
    caja.scrollTop -= m.y - gesto.y;
    ajustar((gesto.zoom * m.d) / gesto.d, m.x, m.y);
    gesto.x = m.x;
    gesto.y = m.y;
  }, { ...señal, passive: false });
  caja.addEventListener('touchend', (e) => {
    if (gesto) {
      if (e.touches.length < 2) gesto = null;
      ultimoToque.t = 0;
      return;
    }
    const { clientX, clientY } = e.changedTouches[0];
    const r = caja.getBoundingClientRect();
    const ahora = { t: e.timeStamp, x: clientX - r.left, y: clientY - r.top };
    const doble = ahora.t - ultimoToque.t < 300 && Math.hypot(ahora.x - ultimoToque.x, ahora.y - ultimoToque.y) < 30;
    ultimoToque = doble ? { t: 0, x: 0, y: 0 } : ahora;
    if (doble) { e.preventDefault(); ajustar(zoom > 1.05 ? 1 : 2, ahora.x, ahora.y); }
  }, { ...señal, passive: false });
  caja.addEventListener('wheel', (e) => {
    if (!e.ctrlKey) return;
    e.preventDefault();
    const r = caja.getBoundingClientRect();
    ajustar(zoom * Math.exp(-e.deltaY / 300), e.clientX - r.left, e.clientY - r.top);
  }, { ...señal, passive: false });

  // ── Saber qué página se está viendo ──
  function revisarPagina() {
    const centro = caja.scrollTop + caja.clientHeight / 2;
    let n = paginas.findIndex((p) => centro < p.hoja.offsetTop + p.hoja.offsetHeight) + 1;
    if (n === 0) n = paginas.length;
    if (n !== actual) { actual = n; dotnet.invokeMethodAsync('CambioDePagina', n); }
  }
  caja.addEventListener('scroll', revisarPagina, { ...señal, passive: true });

  // Al girar el teléfono cambia el ancho: se conserva el lugar de lectura.
  const tamaño = new ResizeObserver(() => { ajustar(zoom, caja.clientWidth / 2, 0); revisarPagina(); });
  tamaño.observe(caja);
  ajustar(1, 0, 0);
  caja.scrollTo(0, 0);
  paginas.forEach((p) => vigilante.observe(p.hoja));

  // ── No dejar que la pantalla se apague mientras se canta ──
  let despierta = null;
  const mantenerDespierta = async () => {
    if (document.visibilityState !== 'visible') return;
    try {
      const nueva = await navigator.wakeLock?.request('screen');
      if (cancelar.signal.aborted) nueva?.release();
      else despierta = nueva;
    } catch { /* sin permiso o con poca batería: la partitura se ve igual */ }
  };
  document.addEventListener('visibilitychange', mantenerDespierta, señal);
  mantenerDespierta();

  return {
    paginas: () => pdf.numPages,
    irA(n) {
      const hoja = paginas[n - 1]?.hoja;
      if (hoja) caja.scrollTo({ top: hoja.offsetTop - 8, behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
    },
    ampliar: (factor) => ajustar(zoom * factor),
    descargar: (nombre) => guardar(archivo, nombre),
    cerrar() {
      cancelar.abort();
      clearTimeout(espera);
      vigilante.disconnect();
      tamaño.disconnect();
      despierta?.release();
      paginas.forEach((p) => p.trabajo?.cancel());
      return tarea.destroy();
    },
  };
}

async function guardar(archivo, nombre) {
  // En iPhone se usa el menú Compartir, que incluye «Guardar en Archivos».
  const esIOS = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
  const files = [new File([archivo], nombre, { type: 'application/pdf' })];
  if (esIOS && navigator.canShare?.({ files })) {
    try {
      await navigator.share({ files });
    } catch (error) {
      if (error.name !== 'AbortError') throw error; // AbortError: la persona cerró el menú
    }
    return;
  }
  const url = URL.createObjectURL(archivo);
  const enlace = Object.assign(document.createElement('a'), { href: url, download: nombre });
  enlace.click();
  setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
