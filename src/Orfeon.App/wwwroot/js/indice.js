// Índice A-Z: tocar una letra o deslizar el dedo lleva a ese grupo de cantos.
export function activar(indice) {
  const cancelar = new AbortController();
  const opciones = { signal: cancelar.signal };
  let ultima = null;

  const ir = (letra) => {
    if (!letra || letra === ultima) return;
    ultima = letra;
    document.getElementById(`letra-${letra}`)?.scrollIntoView();
  };

  // El primer salto mueve el índice en la pantalla. Por eso se recuerda dónde estaba
  // cada letra al tocar: si no, el dedo quedaría sobre una letra distinta.
  let zonas = [];
  const recordarZonas = () => {
    zonas = [...indice.children].map((b) => ({ letra: b.dataset.letra, fin: b.getBoundingClientRect().bottom }));
  };
  const letraEn = (y) => (zonas.find((z) => y < z.fin) ?? zonas.at(-1))?.letra;

  indice.addEventListener('pointerdown', (e) => {
    ultima = null;
    recordarZonas();
    indice.setPointerCapture(e.pointerId);
    ir(letraEn(e.clientY));
  }, opciones);
  indice.addEventListener('pointermove', (e) => {
    if (indice.hasPointerCapture(e.pointerId)) ir(letraEn(e.clientY));
  }, opciones);
  // Con teclado no hay pointerdown: detail es 0.
  indice.addEventListener('click', (e) => {
    if (e.detail === 0) { ultima = null; ir(e.target.dataset.letra); }
  }, opciones);

  return { quitar: () => cancelar.abort() };
}
