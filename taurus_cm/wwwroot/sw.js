(function () {
    "use strict";

    // Update 'version' if you need to refresh the cache
    var version = "v1.9";

    // Store core files in a cache (including a page to display when offline)
    //function updateStaticCache() {
    //    return caches.open(version).then(function (cache) {
    //        return cache.addAll([offlineUrl, { routes }]);
    //    });
    //}

    //function addToCache(request, response) {
    //    if (!response.ok) return;

    //    var copy = response.clone();
    //    caches.open(version).then(function (cache) {
    //        if (request.url.match("^(http|https)://")) {
    //            cache.put(request, copy);
    //        } else {
    //            return;
    //        }
    //    });
    //}

    //self.addEventListener("install", function (event) {
    //    event.waitUntil(updateStaticCache());
    //});

    self.addEventListener("message", (event) => {
        if (event.data && event.data.type === "SKIP_WAITING") {
            self.skipWaiting();
        }
    });

    self.addEventListener("activate", function (event) {
        event.waitUntil(
            caches.keys().then(function (keys) {
                // Remove caches whose name is no longer valid
                return Promise.all(
                    keys
                        .filter(function (key) {
                            return key.indexOf(version) !== 0;
                        })
                        .map(function (key) {
                            console.log("Eliminando la cache");
                            return caches.delete(key);
                        })
                );
            })
        );
    });

    self.addEventListener("fetch", function (event) {
        var request = event.request;

        // Manejar caché solo para archivos CSS y JS
        if (request.method === "GET" && (request.url.includes(".css") || request.url.includes(".js"))) {
            event.respondWith(
                caches.open(version).then(function (cache) {
                    return cache.match(request).then(function (response) {
                        if (response) {
                            return response; //Devuelve desde caché y evita fetch innecesario
                        }
                        return fetch(request).then(function (networkResponse) {
                            cache.put(request, networkResponse.clone()); // Guarda en caché
                            return networkResponse;
                        });
                    });
                })
            );
            return;
        }

        // Para otros recursos, usa Network First con fallback en caso de error
        event.respondWith(
            fetch(request).catch(function () {
                return new Response(
                    '<svg role="img" aria-labelledby="offline-title" viewBox="0 0 400 300" xmlns="http://www.w3.org/2000/svg"><title id="offline-title">Offline</title><g fill="none" fill-rule="evenodd"><path fill="#D8D8D8" d="M0 0h400v300H0z"/><text fill="#9B9B9B" font-family="Helvetica Neue,Arial,Helvetica,sans-serif" font-size="72" font-weight="bold"><tspan x="93" y="172">No hay conexión a internet</tspan></text></g></svg>',
                    { headers: { "Content-Type": "image/svg+xml" } }
                );
            })
        );
    });

})();
