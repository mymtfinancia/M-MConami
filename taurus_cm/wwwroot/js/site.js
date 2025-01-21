
document.getElementsByClassName('go-to-left')[0].addEventListener('click', function () {
    history.back();
}, false);
document.getElementsByClassName('go-to-right')[0].addEventListener('click', function () {
    window.history.go(1);
}, false);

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
function sendWhatsAppMessage(number, message, callback) {
    //var settings = {
    //    "async": true,
    //    "crossDomain": true,
    //    "url": "https://api.ultramsg.com/instance80679/messages/chat",
    //    "method": "POST",
    //    "headers": {},
    //    "data": {
    //        "token": "puchz1v5wqkjq6b2",
    //        "to": ("+505" + number),
    //        "body": message
    //    }
    //}
    //$.ajax(settings).done(callback);

    //var form = new FormData();
    //form.append("phone", ("+505" + number));
    //form.append("message", message);

    //var settings = {
    //    "url": "https://deu.wablas.com/api/send-message",
    //    "method": "POST",
    //    "timeout": 0,
    //    "headers": {
    //        "Authorization": "Xw3hlcvbZxOUVLld8r3mJOFEyTRavZ8rnNZ15cAvpHadbyCnTEHYOhLUm0Q1rO7U"
    //    },
    //    "processData": false,
    //    "mimeType": "multipart/form-data",
    //    "contentType": false,
    //    "data": form
    //};

    //$.ajax(settings).done(callback);

    var settings = {
        "async": true,
        "crossDomain": true,
        "url": "https://api.ultramsg.com/instance104734/messages/chat",
        "method": "POST",
        "headers": {},
        "data": {
            "token": "x4rg5yp1dzfueekz",
            "to": ("+505" + number),
            "body": message,
            "priority": 1,
            "referenceId": "",
            "msgId": "",
            "mentions": ""
        }
    }

    $.ajax(settings).always(callback);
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