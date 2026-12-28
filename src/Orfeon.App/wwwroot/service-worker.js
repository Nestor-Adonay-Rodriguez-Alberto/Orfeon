// In development, always fetch from the network and do not enable offline support.
// This is because caching would make development more difficult (changes would not
// be reflected on the first load after each change).
self.addEventListener('fetch', () => { });

// Permite que el botón «Actualizar» también funcione en desarrollo.
self.addEventListener('message', event => { if (event.data === 'activar') self.skipWaiting(); });
