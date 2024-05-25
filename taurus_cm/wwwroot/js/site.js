
// Funciones Globales!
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