// Registra el service worker y avisa cuando hay una versión nueva de la app.
const aviso = document.getElementById('version-nueva');
let recargar = false;

if ('serviceWorker' in navigator) {
  const registro = await navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' });

  // «waiting» = ya se descargó la versión nueva, pero la anterior sigue en uso.
  const revisar = () => { aviso.hidden = !(registro.waiting && navigator.serviceWorker.controller); };
  const seguir = (trabajador) => trabajador?.addEventListener('statechange', revisar);
  seguir(registro.installing);
  registro.addEventListener('updatefound', () => seguir(registro.installing));
  revisar();

  aviso.querySelector('button').addEventListener('click', () => {
    recargar = true;
    registro.waiting?.postMessage('activar');
  });
  navigator.serviceWorker.addEventListener('controllerchange', () => { if (recargar) location.reload(); });

  // Una app instalada puede pasar días abierta: se busca una versión nueva cada vez que vuelve a la pantalla.
  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') registro.update().catch(() => { /* sin internet */ });
  });
}
