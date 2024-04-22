// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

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

function sendTextMessage(number, message) {

    const url = `${basePath}Notificaciones/Home/SendMessage`;
    var settings = {
        "async": true,
        "crossDomain": true,
        "url": url,
        "method": "POST",
        "headers": {},
        "data": {
            "number": number,
            message: message
        }
    }

    console.log(url);
    $.ajax(settings).done(function (response) {
        console.log(response);
    });
}