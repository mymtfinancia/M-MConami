
if (document.getElementsByClassName('go-to-left')[0] != undefined) {

    document.getElementsByClassName('go-to-left')[0].addEventListener('click', function () {

        history.back();

    }, false);

    document.getElementsByClassName('go-to-right')[0].addEventListener('click', function () {

        window.history.go(1);

    }, false);

}


function EsCedulaValida(cedula) {
    return true;
}
function onInputMaskChange(e) {
    var event = document.createEvent('HTMLEvents');
    event.initEvent('input', true, true);
    e.currentTarget.dispatchEvent(event);
    $(e.currentTarget).trigger('change');
};
String.prototype.ToServerStringDate = function () {

    if (this.length == 0)
        return "";

    let arrayDate = this.split('/');
    if (arrayDate.length != 3)
        return "";

    return `${arrayDate[2]}/${arrayDate[1]}/${arrayDate[0]}`;
}
function formatNumer(number) {

    if (isNaN(number))
        return undefined;

    return new Intl.NumberFormat("en-US").format(number);
}
function sendTextMessage(number, message, callback) {

    const url = `${basePath}Notificaciones/Home/SendMessage`;
    var settings = {
        "async": true,
        "crossDomain": true,
        "url": url,
        "method": "POST",
        "headers": {},
        "data": {
            "number": number,
            "message": message
        }
    }

    $.ajax(settings).done(callback);
}

function obtenerGeolocalizacion() {
    return new Promise((resolve, reject) => {
        if ("geolocation" in navigator) {
            navigator.geolocation.getCurrentPosition((position) => {
                resolve(position.coords);
            }, (error) => {
                reject(error);
            }
            );
        } else {
            reject(new Error("La geolocalización no está disponible en este navegador."));
        }
    });
}
function saveCurrentGeoData() {
    obtenerGeolocalizacion()
        .then((coords) => {

            const url = `${basePath}Core/GeoData/SaveGeoData`;
            var settings = {
                "async": true,
                "crossDomain": false,
                "url": url,
                "method": "POST",
                "headers": {},
                "data": {
                    "latitude": coords.latitude,
                    "longitude": coords.longitude,
                    "resource": location.href,
                }
            }

            $.ajax(settings).done(function () { });
        })
        .catch((error) => {
            console.error("ERROR GEOLOCALIZACIÓN: " + error.message);
        });
}
function sendWhatsAppMessage(number, message, apiKey,referenciaId, callback) {

    var settings = {
        "async": true,
        "crossDomain": true,
        "url": `https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessage?phoneNumber=${number}&body=${message}&referenceId=${referenciaId}&apiKey=${apiKey}`,
        "method": "POST",
        "headers": {}
    }

    $.ajax(settings).always(callback);
}
function sendSMSMessage(number, message, apiKey, referenciaId, numeroOrigen, callback) {

    var settings = {
        "async": true,
        "crossDomain": true,
        "url": `https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessage?phoneNumber=${number}&body=${message}&referenceId=${referenciaId}&numeroOrigen=${numeroOrigen}`,
        "method": "POST",
        "headers": {}
    }

    $.ajax(settings).always(callback);
}
function sendSMSMessagesMasive(messages, callback) {

    var settings = {
        "async": true,
        "crossDomain": true,
        "url": `https://api.mymtfinancia.com/api/Message/QueueWhatsAppMessagesMassive`,
        "method": "POST",
        "headers": {
            "Content-Type": "application/json"
        },
        "data": JSON.stringify(messages)
    };

    $.ajax(settings).always(callback);
}