(function () {
    "use strict";

    // Update 'version' if you need to refresh the cache
    var version = "v2.6";
    self.addEventListener("install", function (event) {
        return self.skipWaiting();
    });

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
})();
