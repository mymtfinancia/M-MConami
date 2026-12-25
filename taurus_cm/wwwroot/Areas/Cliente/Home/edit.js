
let clienteExiste = false;
let saldoActual = 0;
let idCdrConsultada = 0;
let geoLocationCredit = null;
let guardandoCliente = false;
let solicitudNotificada = false;

const processInfo = {
    ProcessId: 1,
    CreditoId: 0,
    Id: 0,
    GuidCreditoId: '',
    GuidClienteId: '',
};

let previewTemplate =
    '<div class="dz-preview dz-file-preview">' +
    '  <div class="dz-details">' +
    '    <div class="dz-thumbnail">' +
    '      <img data-dz-thumbnail>' +
    '      <span class="dz-nopreview">No preview</span>' +
    '      <div class="dz-success-mark"></div>' +
    '      <div class="dz-error-mark"></div>' +
    '      <div class="dz-error-message"><span data-dz-errormessage></span></div>' +
    '      <div class="progress"><div class="progress-bar progress-bar-primary" role="progressbar" aria-valuemin="0" aria-valuemax="100" data-dz-uploadprogress></div></div>' +
    '    </div>' +
    '    <div class="dz-filename" data-dz-name></div>' +
    '    <div class="dz-size" data-dz-size></div>' +
    '  </div>' +
    '</div>';
let localeDate = {
    "format": "DD/MM/YYYY",
    "separator": " - ",
    "applyLabel": "Aplicar",
    "cancelLabel": "Cancelar",
    "weekLabel": "S",
    "daysOfWeek": [
        "Do",
        "Lu",
        "Ma",
        "Mi",
        "Ju",
        "Vi",
        "Sa"
    ],
    "monthNames": [
        "Enero",
        "Febrero",
        "Marzo",
        "Abril",
        "Mayo",
        "Junio",
        "Julio",
        "Agosto",
        "Septiembre",
        "Octubre",
        "Noviembre",
        "Diciembre"
    ],
    "firstDay": 1
}

$(document).ready(function () {

    toastr.options.preventDuplicates = true;

    //****************************************************
    processInfo.Id = document.querySelector('#form-datos-generales').attributes['data-id'].value;
    processInfo.GuidClienteId = document.querySelector('#form-datos-generales').attributes['data-guid'].value;
    idCdrConsultada = $('#form-solicitud-credito').attr('data-idcdr');

    if (document.querySelector('#form-solicitud-credito') != null) {
        processInfo.CreditoId = document.querySelector('#form-solicitud-credito').attributes['data-id'].value;
        processInfo.GuidCreditoId = document.querySelector('#form-solicitud-credito').attributes['data-guid'].value;
    }
    //****************************************************

    /******************************************************************
     * Inicializacion de elementos
     *****************************************************************/
    $('.profesion, .tipo-negocio, .profesion-oficio').select2();
    $(".cedula-cliente, .cedula-fiador, .cedula-conyugue").inputmask({ "mask": "999-999999-9999A" });
    const campoCedula = $('.cedula-cliente');
    const actualizarEdad = () => $('.edad-cliente').val(calcularEdadCliente(campoCedula.val()) ?? '');
    campoCedula.on('input change', actualizarEdad);
    actualizarEdad();
    $(".fecha-solicitud").inputmask({ "mask": "99/99/9999" });
    $(".telefono, .celular").inputmask({ "mask": "9999-9999" });
    autosize($('.direccion-negocio, .direccion-domiciliar, .observaciones, .direccion-fiador, .observaciones-credito, .barrio-comarca'));
    $('.cedula-cliente').change(function () {

        clienteExiste = false;
        saldoActual = 0;
        const valorCedula = $(this).val();

        const xhr = $.ajax({
            url: '../Home/RevisarCreditosActuales',
            type: "POST",
            data: {
                "cedula": valorCedula
            }
        });
        xhr.done(function (response) {
            if (response.success) {
                if (response.credito.idSolicitudCredito > 0) {
                    Swal.fire({
                        title: 'ESTE CLIENTE YA EXISTE',
                        text: `Tiene un crédito en estado ${response.credito.estado}`,
                        footer: 'Debe ingresar el crédito como un représtamo'
                    });

                    saldoActual = response.credito.saldoActual;
                    clienteExiste = true;
                }
            }
            else
                toastr.error("Se produjo un error al obtener la informacion");
        });
        xhr.fail(function (data, textStatus) { });
        xhr.always(function () { });
    });
    $('.fec-prim-cuota').daterangepicker({
        singleDatePicker: true,
        "locale": localeDate,
        autoUpdateInput: false,
        showDropdowns: false,
        autoApply: false
    });
    $('.fec-prim-cuota').on('apply.daterangepicker', function (ev, picker) {
        $(this).val(picker.startDate.format('DD/MM/YYYY'));
    });
    $('.departamento-cliente').change(function () {
        $('.municipio-cliente').val(null).trigger('change');
    })
    $('.municipio-cliente').select2({
        placeholder: 'Seleccione un municipio',
        minimumResultsForSearch: Infinity,
        ajax: {
            url: UrlMunicipios,
            data: function (params) {
                var query = {
                    search: params.term,
                    idDepartamento: $('.departamento-cliente').val()
                }
                return query;
            },
            processResults: function (data) {
                return {
                    results: data
                };
            }
        }
    });

    $('.departamento-fiador').change(function () {
        $('.municipio-fiador').val(null).trigger('change');
    })
    $('.municipio-fiador').select2({
        placeholder: 'Seleccione un municipio',
        minimumResultsForSearch: Infinity,
        width: '100%',
        ajax: {
            url: UrlMunicipios,
            data: function (params) {
                var query = {
                    search: params.term,
                    idDepartamento: $('.departamento-fiador').val()
                }
                return query;
            },
            processResults: function (data) {
                return {
                    results: data
                };
            }
        }
    });
    $('#colaboradores').select2({
        placeholder: "--",
        minimumResultsForSearch: 0, // activa buscador siempre
        dropdownAutoWidth: true,
        width: '100%',
        dropdownCssClass: "select2-limit-height"
    });

    //obteniendo valores iniciales de los select 2
    var municipioSeleccionado = $('.municipio-fiador').data('valor-inicial');
    if (municipioSeleccionado) {
        var nombreMunicipio = $('.municipio-fiador').data('nombre-inicial');
        var option = new Option(nombreMunicipio, municipioSeleccionado, true, true);
        $('.municipio-fiador').append(option).trigger('change');
    }

    var municipioSeleccionado = $('.municipio-cliente').data('valor-inicial');
    if (municipioSeleccionado) {
        var nombreMunicipio = $('.municipio-cliente').data('nombre-inicial');
        var option = new Option(nombreMunicipio, municipioSeleccionado, true, true);
        $('.municipio-cliente').append(option).trigger('change');
    }

    if (document.querySelector('#dropzone-cedula') != null) {
        const dropzoneCedula = new Dropzone(document.querySelector('#dropzone-cedula'), {
            maxFilesize: 6,
            acceptedFiles: 'image/png,image/jpeg,image/jpg',
            thumbnailWidth: 80,
            thumbnailHeight: 80,
            parallelUploads: 1,
            resizeWidth: 3000,
            resizeHeight: 3000,
            previewTemplate: previewTemplate,
            autoQueue: true,
            dictInvalidFileType: "Tipo de archivo no permitido. Solo se aceptan archivos PNG, JPG y JPEG.",
            dictFileTooBig: "El archivo es demasiado grande. El tamaño máximo permitido es 6 MB.",
        });

        dropzoneCedula.on("sending", function (file, xhr, data) {
            data.append("belongsToId", processInfo.GuidClienteId);
            data.append("description", "Cargado desde la solicitud de credito");
            data.append("sectionId", 1); //Seccion de cedula
            data.append("processId", processInfo.ProcessId); //CrearCliente
        });
        dropzoneCedula.on("success", function (progress) {
            refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId);
            toastr.success("Archivo cargado correctamente");
        });
        dropzoneCedula.on("complete", function (file) {
            dropzoneCedula.removeFile(file);
        });
        dropzoneCedula.on("error", function (file, errorMessage) {
            toastr.error(errorMessage); // Mostrar el mensaje de error al usuario
        });
    }
    if (document.querySelector('#dropzone-garantias') != null) {
        const dropzoneGarantias = new Dropzone(document.querySelector('#dropzone-garantias'), {
            maxFilesize: 6,
            acceptedFiles: 'image/png,image/jpeg,image/jpg',
            thumbnailWidth: 80,
            thumbnailHeight: 80,
            parallelUploads: 1,
            resizeWidth: 3000,
            resizeHeight: 3000,
            previewTemplate: previewTemplate,
            autoQueue: true,
            dictInvalidFileType: "Tipo de archivo no permitido. Solo se aceptan archivos PNG, JPG y JPEG.",
            dictFileTooBig: "El archivo es demasiado grande. El tamaño máximo permitido es 6 MB.",
        });
        dropzoneGarantias.on("sending", function (file, xhr, data) {
            console.log("sending...");
            data.append("belongsToId", processInfo.GuidCreditoId);
            data.append("description", "Cargado desde la solicitud de credito");
            data.append("sectionId", 2); //Seccion de garantias
            data.append("processId", processInfo.ProcessId); //CrearCliente
        });
        dropzoneGarantias.on("success", function (progress) {
            refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId);
            toastr.success("Archivo cargado correctamente");
        });
        dropzoneGarantias.on("complete", function (file) {
            console.log("completing...");
            dropzoneGarantias.removeFile(file);
        });
        dropzoneGarantias.on("error", function (file, errorMessage) {
            console.log("error...");
            toastr.error(errorMessage); // Mostrar el mensaje de error al usuario
        });
    }
    if (document.querySelector('#dropzone-negocio') != null) {
        const dropzoneGarantias = new Dropzone(document.querySelector('#dropzone-negocio'), {
            maxFilesize: 6,
            acceptedFiles: 'image/png,image/jpeg,image/jpg',
            thumbnailWidth: 80,
            thumbnailHeight: 80,
            parallelUploads: 1,
            resizeWidth: 3000,
            resizeHeight: 3000,
            previewTemplate: previewTemplate,
            autoQueue: true,
            dictInvalidFileType: "Tipo de archivo no permitido. Solo se aceptan archivos PNG, JPG y JPEG.",
            dictFileTooBig: "El archivo es demasiado grande. El tamaño máximo permitido es 6 MB.",
        });
        dropzoneGarantias.on("sending", function (file, xhr, data) {
            //console.log("sending...");
            data.append("belongsToId", processInfo.GuidCreditoId);
            data.append("description", "Cargado desde la solicitud de credito");
            data.append("sectionId", 5); //Fotos del negocio
            data.append("processId", processInfo.ProcessId); //CrearCliente
        });
        dropzoneGarantias.on("success", function (progress) {
            refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId);
            toastr.success("Archivo cargado correctamente");
        });
        dropzoneGarantias.on("complete", function (file) {
            dropzoneGarantias.removeFile(file);
        });
        dropzoneGarantias.on("error", function (file, errorMessage) {
            toastr.error(errorMessage); // Mostrar el mensaje de error al usuario
        });
    }
    if (document.querySelector('#dropzone-fiador') != null) {
        const dropzoneFiador = new Dropzone(document.querySelector('#dropzone-fiador'), {
            maxFilesize: 6,
            acceptedFiles: 'image/png,image/jpeg,image/jpg',
            thumbnailWidth: 80,
            thumbnailHeight: 80,
            parallelUploads: 1,
            resizeWidth: 3000,
            resizeHeight: 3000,
            previewTemplate: previewTemplate,
            autoQueue: true,
            dictInvalidFileType: "Tipo de archivo no permitido. Solo se aceptan archivos PNG, JPG y JPEG.",
            dictFileTooBig: "El archivo es demasiado grande. El tamaño máximo permitido es 6 MB.",
        });
        dropzoneFiador.on("sending", function (file, xhr, data) {
            //console.log("sending...");
            data.append("belongsToId", processInfo.GuidCreditoId);
            data.append("description", "Cargado desde la solicitud de credito");
            data.append("sectionId", 6); //Fotos del fiador
            data.append("processId", processInfo.ProcessId); //CrearCliente
        });
        dropzoneFiador.on("success", function (progress) {
            refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId);
            toastr.success("Archivo cargado correctamente");
        });
        dropzoneFiador.on("complete", function (file) {
            dropzoneGarantias.removeFile(file);
        });
        dropzoneFiador.on("error", function (file, errorMessage) {
            toastr.error(errorMessage); // Mostrar el mensaje de error al usuario
        });
    }
    /******************************************************************
     * Eventos
     *****************************************************************/
    $('.agregar-producto').click(function () {
        let rowCounter = $('.tabla-productos tbody tr:visible').length;
        let row = $('.tabla-productos tbody tr.template').clone();

        $('.tabla-productos tbody').append(row);

        $(row).removeClass("template");
        $(row).find('.consecutivo-producto').text(rowCounter + 1);
        $(row).show();
    });
    $('.estado-civil').change(function () {
        let selectedValue = $(this).val();
        if (parseInt(selectedValue) === 1 || parseInt(selectedValue) === 3) {
            $('.seccion-conyugue').show();
        }
        else {
            $('.seccion-conyugue').hide();
        }

        actualizarCedulaConyugueRequerida();
    });
    $('.requiere-fiador').change(function () {
        let selectedValue = $(this).val();

        if (parseInt(selectedValue) === 1) {
            $('.seccion-fiador').show();
        }
        else {
            $('.seccion-fiador').hide();
        }
    });
    $('.required-field').change(function () {
        if ($(this).val() != "") {
            $(this).removeClass("required-field");
        }
        else {
            $(this).addClass("required-field");
        }
    });
    $('.btn-guardar-edit').click(function () {

        if (guardandoCliente) {
            return;
        }

        const botonGuardar = this;
        const valorCedula = $('.cedula-cliente').val();
        //Inicio Validaciones.
        actualizarCedulaConyugueRequerida();

        let emptyField = 0;
        $('.required-field').each(function () {
            if ($(this).val() == "") {
                emptyField = emptyField + 1;
            }
        });

        if (clienteExiste) {
            Swal.fire({
                title: 'ALERTA: La cédula del cliente ya existe en sistema',
                text: 'Debe ingresar el crédito como un représtamo',
            });
            return;
        }
        if (emptyField > 0) {
            toastr.warning("Los campos en rojo son obligatorios!");
            return;
        }
        if (!cedulaEsValida(valorCedula)) {
            toastr.warning("ALERTA: Debe ingresar una cédula válida!");
            return;
        }
        if (calcularEdadCliente(valorCedula) === null) {
            toastr.warning('La fecha de nacimiento de la cédula del cliente no es válida.');
            return;
        }
        if (cedulaConyugueAplica() && !cedulaEsValida($('.cedula-conyugue').val())) {
            toastr.warning("ALERTA: Debe ingresar una cédula válida para el conyugue!");
            return;
        }
        const seccionFinanciera = document.getElementById('informacion-financiera');
        if (seccionFinanciera && !validarInformacionFinanciera(seccionFinanciera)) {
            return;
        }
        const modelo = crearObjetoNuevoCliente();
        const { Nombres, SegundoNombre, Apellidos, SegundoApellido, UrlUbicacion: urlUbicacion } = modelo.cliente;
        if (!Nombres || !Apellidos) {
            toastr.warning('El primer nombre y el primer apellido son obligatorios.');
            return;
        }
        if ([Nombres, SegundoNombre].filter(Boolean).join(' ').length > 100
            || [Apellidos, SegundoApellido].filter(Boolean).join(' ').length > 100) {
            toastr.warning('Los nombres juntos y los apellidos juntos admiten hasta 100 caracteres cada uno.');
            return;
        }
        if (urlUbicacion && !/^https?:\/\/[^\s]+$/i.test(urlUbicacion)) {
            toastr.warning('La URL de ubicación no es válida. Use una dirección que inicie con http:// o https://.');
            return;
        }

        const esClienteNuevo = modelo.cliente.Id === "0";
        const urlGuardar = esClienteNuevo
            ? botonGuardar.dataset.urlCrearCliente
            : modelo.credito && modelo.credito.Id === "0"
                ? botonGuardar.dataset.urlCrearSolicitud
                : botonGuardar.dataset.urlActualizar;

        guardandoCliente = true;
        $('.btn-save-indicator').show();
        $('.btn-guardar-edit, .btn-regresar').hide();

        $.ajax({
            url: urlGuardar,
            type: "POST",
            contentType: "application/json; charset=utf-8",
            headers: {
                RequestVerificationToken: $(botonGuardar).siblings('input[name="__RequestVerificationToken"]').val()
            },
            data: JSON.stringify({
                solicitudGuardado: botonGuardar.dataset.solicitudGuardado,
                cliente: modelo.cliente,
                credito: modelo.credito,
                accion: pageAction,
                geoData: esClienteNuevo && geoLocationCredit
                    ? { Latitud: geoLocationCredit.latitude, Longitud: geoLocationCredit.longitude }
                    : null
            })
        }).done(function (response) {
            if (!response.success) {
                mostrarErrorGuardado(response.message);
                return;
            }

            toastr.success("Registro guardado correctamente");
            if (response.idSolicitud > 0 && !solicitudNotificada && perfilEmpresa.smsHabilitado && perfilEmpresa.smsNuevaSolicitud) {
                solicitudNotificada = true;
                const nombreCliente = modelo.cliente.Nombres + " " + modelo.cliente.Apellidos;
                const mensaje = `Se ha ingresado una nueva solicitud de credito por ${modelo.credito.MontoSolicitado}. Cliente: ${nombreCliente}. Cedula: ${modelo.cliente.Cedula}`;
                sendWhatsAppMessage(perfilEmpresa.celSmsNuevaSol, mensaje, function (resultado) { console.log(resultado); });
            }

            setTimeout(function () {
                if (response.idSolicitud > 0) {
                    const parametros = new URLSearchParams({ Id: response.id, idSolicitud: response.idSolicitud, pageAction });
                    location.href = botonGuardar.dataset.urlEditar + "?" + parametros.toString();
                } else {
                    location.reload();
                }
            }, 1300);
        }).fail(function (xhr) {
            mostrarErrorGuardado(xhr.responseJSON?.message || "No se pudo confirmar el guardado. Vuelva a intentar desde esta pantalla.");
        });
    });

    function mostrarErrorGuardado(mensaje) {
        toastr.error(mensaje);
        guardandoCliente = false;
        $('.btn-save-indicator').hide();
        $('.btn-guardar-edit, .btn-regresar').show();
    }

    $('.btn-regresar').click(function () {
        history.back();
    });
    $('.garantia-add').click(function () {
        const rowElement = $('.tabla-garantia tbody tr.tr-template').clone();

        $('.tabla-garantia tbody').append(rowElement);
        $(rowElement).show();
        $(rowElement).removeClass('tr-template');
        $(rowElement).addClass('new-row');
    });

    $('.forma-pago').change(function () {

        const selectedValue = $(this).val();
        if (selectedValue == 1) {
            $('.div-base-dias').show();
            $('.dias-credito').val(20);
        }
        else {
            $('.div-base-dias').hide();
            $('.dias-credito').val(0);
        }
        $('.tasa-mensual').val("").addClass("required-field");
        $('.cuota-calculada').val("").addClass("required-field");
    });
    $('.plazo-meses').change(function () {

        $('.tasa-mensual').val("").addClass("required-field");
        $('.cuota-calculada').val("").addClass("required-field");
    });
    $('.monto-seguro').change(function () {
        $('.tasa-mensual').val("").addClass("required-field");
        $('.cuota-calculada').val("").addClass("required-field");
    });
    $('.btn-consultar-cdr').click(function () {

        const cedulaCliente = $('.cedula-cliente').val();

        if (!cedulaEsValida(cedulaCliente)) {
            toastr.warning("La cedula ingresada no es válida!");
            return;
        }

        $('.cdr-message-request').show();
        $(this).hide();

        const xhr = $.ajax({
            url: cdrUrl,
            type: "POST",
            data: {
                "cedula": cedulaCliente
            }
        });
        xhr.done(function (response) {

            if (response.success && response.creditos != null) {

                idCdrConsultada = response.idCdr;
                let totalAprobado = 0;
                let totalSaldoActual = 0;
                let totalMontoVencido = 0;
                let totalDiasMora = 0;

                $('.tabla-cdr tbody').html('');

                $.each(response.creditos, function (index, val) {

                    totalAprobado += val.montoAutorizado;
                    totalSaldoActual += val.saldoDeuda;
                    totalMontoVencido += val.montoVencido;
                    totalDiasMora += val.antiguedadMoraEnDias;
                    const fechaIso = String(val.fechaDesembolso ?? '').match(/^([0-9]{4})-([0-9]{2})-([0-9]{2})/);
                    const fechaDesembolso = fechaIso ? `${fechaIso[3]}/${fechaIso[2]}/${fechaIso[1]}` : '';

                    let rowResponse = `<tr>
                            <td><span class="cdr-enditad">${val.entidad}</span></td>
                            <th><span class="cdr-departamento">${val.departamento}</span></th>
                            <td><span class="cdr-tipocredito">${val.tipoCredito}</span></td>
                            <td><span class="cdr-fechadesembolso">${fechaDesembolso}</span></td>
                            <td><span class="cdr-montoautorizado">${formatNumer(val.montoAutorizado) ?? ''}</span></td>
                            <td><span class="cdr-plazomeses">${val.plazoMeses ?? ''}</span></td>
                            <td><span class="cdr-formapago">${val.formaDePago}</span></td>
                            <td><span class="cdr-saldo">${formatNumer(val.saldoDeuda) ?? ''}</span></td>
                            <td><span class="cdr-estado">${val.estadoOP}</span></td>
                            <td><span class="cdr-tipoobligacion">${val.tipoObligacion}</span></td>
                            <td><span class="cdr-montovencido">${formatNumer(val.montoVencido) ?? ''}</span></td>
                            <td><span class="cdr-diasmora">${val.antiguedadMoraEnDias ?? ''}</span></td>
                        </tr>`;
                    $('.tabla-cdr tbody').append(rowResponse);

                });

                $('.cdr-sum-aprobado').text(formatNumer(totalAprobado.toFixed(2)));
                $('.cdr-sum-saldo').text(formatNumer(totalSaldoActual.toFixed(2)));
                $('.cdr-sum-vencido').text(formatNumer(totalMontoVencido.toFixed(2)));
                $('.cdr-sum-diasmora').text(formatNumer(totalDiasMora.toFixed(2)));
            }
        });
        xhr.always(function () {
            $('.btn-consultar-cdr').show();
            $('.cdr-message-request').hide();
        });

    });

    $('.tabla-garantia tbody').on('click', '.garantia-delete', function () {
        const item = $(this);
        if ($('.tabla-garantia tbody tr.new-row').length > 1) {
            console.log(54645454)
            $(item).parents('tr').remove();
        }
    });
    $('.required-field').each(function (index, value) {
        if ($(this).val() != "") {
            $(this).removeClass("required-field");
        }
    });

    $('.tasa-mensual').change(function () {
        const modeloCuota = {
            modalidad: $('.forma-pago').val(),
            capital: $('.monto-solicitado').val(),
            seguro: $('.monto-seguro').val(),
            interesMensual: $('.tasa-mensual').val(),
            plazoMeses: $('.plazo-meses').val(),
            montoCuota: 0,
            diasDeCredito: $('.dias-credito').val()
        }

        calcularCuota(modeloCuota);

    });
    $('.cuota-calculada').change(function () {
        const modeloCuota = {
            modalidad: $('.forma-pago').val(),
            capital: $('.monto-solicitado').val(),
            seguro: $('.monto-seguro').val(),
            interesMensual: 0,
            plazoMeses: $('.plazo-meses').val(),
            montoCuota: $('.cuota-calculada').val(),
            diasDeCredito: $('.dias-credito').val()
        }

        calcularCuota(modeloCuota);
    });

    setTimeout(function () {
        refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId);
    }, 1500);

});

/******************************************************************
* Funciones
*****************************************************************/
function cedulaConyugueAplica() {
    const estadoCivil = parseInt($('.estado-civil').val());
    return estadoCivil === 1 || estadoCivil === 3;
}

function actualizarCedulaConyugueRequerida() {
    const cedulaConyugue = $('.cedula-conyugue');

    if (cedulaConyugueAplica() && cedulaConyugue.val() == "") {
        cedulaConyugue.addClass("required-field");
    }
    else {
        cedulaConyugue.removeClass("required-field");
    }
}

function validarInformacionFinanciera(seccion) {
    for (const campo of seccion.querySelectorAll('input')) {
        if (!campo.reportValidity()) {
            return false;
        }
    }

    for (const fila of seccion.querySelectorAll('#fin-tabla-ventas tbody tr')) {
        const producto = fila.querySelector('[data-fin-venta="Producto"]');
        const tieneImportes = [...fila.querySelectorAll('input[type="number"]')].some(campo => campo.value !== '');
        if (tieneImportes && !producto.value.trim()) {
            toastr.warning('Ingrese el producto o servicio de la fila de ventas.');
            producto.focus();
            return false;
        }
    }

    const otros = seccion.querySelector('[data-fin-datos="OtrosEgresos"]');
    const descripcion = seccion.querySelector('[data-fin-datos="DescripcionOtrosEgresos"]');
    if (Number(otros.value) > 0 && !descripcion.value.trim()) {
        toastr.warning('Describa los otros egresos.');
        descripcion.focus();
        return false;
    }

    return true;
}

function obtenerCamposFinancieros(contenedor, atributo) {
    return Object.fromEntries([...contenedor.querySelectorAll('[' + atributo + ']')]
        .map(campo => [campo.getAttribute(atributo), campo.value.trim() || null]));
}

function obtenerInformacionFinanciera() {
    const seccion = document.getElementById('informacion-financiera');
    if (!seccion) {
        return null;
    }

    const estacionalidad = obtenerCamposFinancieros(seccion, 'data-fin-estacionalidad');
    for (const dia of seccion.querySelectorAll('[data-fin-dia]:checked')) {
        estacionalidad[dia.dataset.finDia] = dia.value || null;
    }

    const ventas = [...seccion.querySelectorAll('#fin-tabla-ventas tbody tr')]
        .map(fila => obtenerCamposFinancieros(fila, 'data-fin-venta'))
        .filter(venta => venta.Producto);

    return {
        Datos: obtenerCamposFinancieros(seccion, 'data-fin-datos'),
        Estacionalidad: estacionalidad,
        Compras: obtenerCamposFinancieros(seccion, 'data-fin-compras'),
        Ventas: ventas
    };
}

// Trabajar en centavos enteros evita los errores de redondeo de Number.
function centavosFinancieros(valor) {
    const texto = valorNumericoFormulario(valor);
    const partes = texto && /^([+-]?)(\d*)(?:\.(\d*))?(?:[eE]([+-]?\d+))?$/.exec(texto);
    if (!partes || (!partes[2] && !partes[3])) {
        return null;
    }

    const fraccion = partes[3] || '';
    const desplazamiento = Number(partes[4] || 0) + 2 - fraccion.length;
    if (!Number.isInteger(desplazamiento) || Math.abs(desplazamiento) > 100) {
        return null;
    }

    let centavos = BigInt(partes[2] + fraccion);
    if (desplazamiento >= 0) {
        centavos *= 10n ** BigInt(desplazamiento);
    } else {
        const divisor = 10n ** BigInt(-desplazamiento);
        centavos = (centavos + divisor / 2n) / divisor;
    }

    return partes[1] === '-' ? -centavos : centavos;
}

function formatearCentavosFinancieros(centavos) {
    if (centavos === null) {
        return '';
    }

    const absoluto = centavos < 0n ? -centavos : centavos;
    return (centavos < 0n ? '-' : '') + (absoluto / 100n).toLocaleString('en-US')
        + '.' + (absoluto % 100n).toString().padStart(2, '0');
}

function calcularTotalesFinancieros(informacion, valorCuota, modalidad, diasCredito) {
    const datos = informacion.Datos;
    const sumar = (valores, campos) => campos.reduce(
        (total, campo) => total + (centavosFinancieros(valores[campo]) ?? 0n), 0n);

    // Redondear las ventas de cada producto a dos decimales antes de sumarlas.
    const ventas = informacion.Ventas.reduce((total, venta) => {
        const cantidad = centavosFinancieros(venta.CantidadMensual) ?? 0n;
        const precio = centavosFinancieros(venta.PrecioUnitario) ?? 0n;
        return total + (cantidad * precio + 50n) / 100n;
    }, 0n);
    const compras = sumar(informacion.Compras, ['Contado', 'Credito', 'Consignacion']);
    const activos = sumar(datos, [
        'EfectivoCaja', 'CuentasAhorro', 'CuentasCobrar', 'Inventarios', 'BienesMuebles', 'EquiposTrabajo', 'VehiculosMaquinaria', 'Terrenos', 'Edificios', 'Ganado', 'OtrosActivos'
    ]);
    const pasivos = sumar(datos, [
        'PrestamosBancos', 'PrestamosInstituciones', 'PrestamosFamiliares', 'AdeudosCasasComerciales', 'CuentasPagarProveedores', 'AnticiposClientes', 'PasivoLaboral', 'GastosAcumulados', 'OtrosPasivos'
    ]);
    const ingresos = ventas + sumar(datos, [
        'AportesConyuge', 'AportesFamiliares', 'RemesasFamiliares', 'PensionJubilacion', 'IngresosOtrosNegocios', 'SueldosSalarios', 'IngresosAlquiler', 'RemesasMesada'
    ]);
    const egresos = compras + sumar(datos, [
        'GastosFamiliares', 'ServiciosBasicos', 'CuotasPrestamosVigentes', 'PagoEmpleados', 'EgresosAlquiler', 'PagoImpuestos', 'PagoInssInatec', 'PagoInssInatecEmpleado', 'OtrosEgresos'
    ]);

    const dias = valorNumericoFormulario(diasCredito);
    const factorDiario = dias && /^\d+$/.test(dias) && BigInt(dias) > 0n ? BigInt(dias) : null;
    const factores = { '1': factorDiario, '2': 4n, '3': 2n, '7': 2n, '4': 1n };
    const factor = factores[modalidad] ?? null;
    const cuota = centavosFinancieros(valorCuota);
    const proyectada = cuota === null || factor === null ? null : cuota * factor;
    const resultado = ingresos - egresos;
    const capital = activos - pasivos;

    return {
        VentasMensualesNegocio: ventas,
        ComprasMensualesMercaderia: compras,
        TotalActivos: activos,
        TotalIngresos: ingresos,
        TotalPasivos: pasivos,
        TotalEgresos: egresos,
        ResultadoIngresosEgresos: resultado,
        CuotaProyectadaMensual: proyectada,
        DisponibilidadResultadoReal: proyectada === null ? null : resultado - proyectada,
        Capital: capital,
        TotalPasivoCapital: pasivos + capital
    };
}

function actualizarTotalesFinancieros() {
    const informacion = obtenerInformacionFinanciera();
    if (!informacion) {
        return;
    }

    const totales = calcularTotalesFinancieros(
        informacion,
        document.querySelector('.cuota-calculada')?.value,
        document.querySelector('.forma-pago')?.value,
        document.querySelector('.dias-credito')?.value);

    for (const campo of document.querySelectorAll('[data-fin-total]')) {
        campo.value = formatearCentavosFinancieros(totales[campo.dataset.finTotal]);
    }
}

$(function () {
    $('#informacion-financiera').on('input change',
        '[data-fin-datos], [data-fin-compras], [data-fin-venta]', actualizarTotalesFinancieros);
    $('.forma-pago, .dias-credito, .cuota-calculada, .plazo-meses, .monto-seguro')
        .on('input change', actualizarTotalesFinancieros);
    actualizarTotalesFinancieros();

    // Ambas presentaciones mantienen la clasificación del mismo día.
    $('.fin-tabla-estacionalidad').on('change', '[data-fin-dia]', function () {
        document.getElementById('fin-movil-' + this.dataset.finDia).value = this.value;
    });

    $('#fin-dias-movil').on('change', '[data-fin-dia-movil]', function () {
        const grupo = document.getElementsByName('fin-dia-' + this.dataset.finDiaMovil);
        for (const opcion of grupo) {
            opcion.checked = opcion.value === this.value;
        }
    });

    $('#fin-agregar-venta').on('click', function () {
        const plantilla = document.getElementById('fin-plantilla-venta');
        document.querySelector('#fin-tabla-ventas tbody').appendChild(plantilla.content.cloneNode(true));
        $('#fin-tabla-ventas tbody tr:last [data-fin-venta="Producto"]').trigger('focus');
    });

    $('#fin-tabla-ventas').on('click', '.fin-eliminar-venta', function () {
        $(this).closest('tr').remove();
        actualizarTotalesFinancieros();
    });
});

function crearObjetoNuevoCliente() {

    const cliente = {};
    let credito = null;

    let cedula = document.querySelector('#form-datos-generales .cedula-cliente').value;
    cedula = cedula.replaceAll('_', '');

    cliente.Id = document.querySelector('#form-datos-generales').attributes['data-id'].value;
    cliente.Nombres = document.querySelector('#form-datos-generales .nombres').value.trim().toUpperCase();
    cliente.SegundoNombre = document.querySelector('#form-datos-generales .segundo-nombre').value.trim().toUpperCase() || null;
    cliente.Apellidos = document.querySelector('#form-datos-generales .apellidos').value.trim().toUpperCase();
    cliente.SegundoApellido = document.querySelector('#form-datos-generales .segundo-apellido').value.trim().toUpperCase() || null;
    cliente.Cedula = cedula;
    cliente.IdEstadoCivil = valorNumericoFormulario(document.querySelector('#form-datos-generales .estado-civil').value);
    cliente.TelefonoCasa = document.querySelector('#form-datos-generales .telefono').value;
    cliente.Celular = document.querySelector('#form-datos-generales .celular').value;
    cliente.IdCompaniaCelular = valorNumericoFormulario(document.querySelector('#form-datos-generales .compania-celular').value);
    cliente.IdProfesionOficio = valorNumericoFormulario(document.querySelector('#form-datos-generales .profesion-oficio').value);
    cliente.IdTipoCasa = valorNumericoFormulario(document.querySelector('#form-datos-generales .tipo-casa').value);
    cliente.TiempoResidir = document.querySelector('#form-datos-generales .tiempo-residir').value;
    cliente.RequiereFiador = (document.querySelector('#form-datos-generales .requiere-fiador').value == "1" ? true : false);
    cliente.DireccionDomicilio = document.querySelector('#form-datos-generales .direccion-domiciliar').value.toUpperCase();
    cliente.BarrioComarca = document.querySelector('#form-datos-generales .barrio-comarca').value.toUpperCase();
    cliente.IdMunicipio = valorNumericoFormulario(document.querySelector('#form-datos-generales .municipio-cliente').value);
    cliente.IdPromotor = valorNumericoFormulario(document.querySelector('.promotores').value);
    cliente.UrlUbicacion = (document.querySelector('.url-ubicacion')?.value || '')
        .replace(/[\r\n\t]+/g, '')
        .trim();
    //Nuevos campos agregados
    cliente.IdNacionalidad = valorNumericoFormulario(document.querySelector('.nacionalidad').value);
    cliente.IdGenero = valorNumericoFormulario(document.querySelector('.sexo').value);
    cliente.IdDepartamento = valorNumericoFormulario(document.querySelector('.departamento-cliente').value);
    cliente.NumeroDependientes = valorNumericoFormulario(document.querySelector('.numero-dependientes').value);
    cliente.ExperienciaCredito = document.querySelector('.experiencia-crediticia').value;
    //Modelo para los datos del conyugue
    cliente.Conyugue = {
        Nombres: document.querySelector('.nombres-conyugue').value.trim().toUpperCase(),
        Apellidos: document.querySelector('.apellidos-conyugue').value.trim().toUpperCase(),
        Cedula: document.querySelector('.cedula-conyugue').value.replaceAll('_', ''),
        LugarTrabajo: document.querySelector('.lugar-trabajo-conyugue').value.trim().toUpperCase(),
        IngresosMensuales: valorNumericoFormulario(document.querySelector('.ingresos-conyugue').value),
        Puesto: document.querySelector('.puesto-conyugue').value.trim().toUpperCase(),
        Celular: document.querySelector('.celular-conyugue').value.trim(),
    };

    /************************************
        Informacion del credito 
    ************************************/
    if (document.querySelector('.monto-solicitado') != null) {
        let cedulaFiador = document.querySelector('.cedula-fiador').value;
        cedulaFiador = cedulaFiador.replaceAll('_', '');
        credito = { Garantias: [], ConsultaCrediticia: [], ReferenciasPersonales: [] };

        credito.InformacionFinanciera = obtenerInformacionFinanciera();
        credito.Id = document.querySelector('#form-solicitud-credito').attributes['data-id'].value;
        credito.FechaSolicitud = fechaIsoFormulario(document.querySelector('.fecha-solicitud').value);
        //
        credito.MontoSolicitado = valorNumericoFormulario(document.querySelector('.monto-solicitado').value);
        credito.PlazoMeses = valorNumericoFormulario(document.querySelector('.plazo-meses').value);
        credito.DiasCredito = valorNumericoFormulario(document.querySelector('.dias-credito').value);
        credito.TasaMensual = valorNumericoFormulario(document.querySelector('.tasa-mensual').value);
        credito.MontoDeSeguro = valorNumericoFormulario(document.querySelector('.monto-seguro').value);
        credito.IdFormaPago = valorNumericoFormulario(document.querySelector('.forma-pago').value);
        credito.CuotaCalculada = valorNumericoFormulario(document.querySelector('.cuota-calculada').value);
        credito.NumeroCuotas = valorNumericoFormulario(document.querySelector('.numero-cuotas').value);
        credito.Observaciones = document.querySelector('.observaciones-credito').value.toUpperCase();
        credito.FecPrimeraCuotaSolicitada = fechaIsoFormulario($('.fec-prim-cuota').val());
        credito.IdConsultaCdr = valorNumericoFormulario(idCdrConsultada);
        credito.Fiador = {
            Nombres: document.querySelector('.nombres-fiador').value.toUpperCase(),
            Apellidos: document.querySelector('.apellidos-fiador').value.toUpperCase(),
            Cedula: cedulaFiador,
            LugarTrabajo: document.querySelector('.lugar-trabajo-fiador').value.toUpperCase(),
            IngresosMensuales: valorNumericoFormulario(document.querySelector('.ingresos-fiador').value),
            Puesto: document.querySelector('.puesto-fiador').value.toUpperCase(),
            DireccionDomiciliar: document.querySelector('.direccion-fiador').value.toUpperCase(),
            IdEstadoCivil: valorNumericoFormulario(document.querySelector('.estado-civil-fiador').value),
            IdMunicipio: valorNumericoFormulario(document.querySelector('.municipio-fiador').value),
            IdDepartamento: valorNumericoFormulario(document.querySelector('.departamento-fiador').value),
            Celular: document.querySelector('.celular-fiador').value,
        };
        credito.Negocio = {
            IdTipoNegocio: valorNumericoFormulario(document.querySelector('.tipo-negocio').value),
            Antiguedad: document.querySelector('.antiguedad-negocio').value,
            IdActividadEconomica: valorNumericoFormulario(document.querySelector('.actividad-economica').value),
            DireccionNegocio: document.querySelector('.direccion-negocio').value.toUpperCase()
        };

        $('.tabla-cdr tbody tr').each(function () {
            credito.ConsultaCrediticia.push({
                Entidad: $(this).find('span.cdr-enditad').text(),
                Departamento: $(this).find('span.cdr-departamento').text(),
                TipoDeCredito: $(this).find('span.cdr-tipocredito').text(),
                FechaDesembolso: fechaIsoFormulario($(this).find('span.cdr-fechadesembolso').text()),
                MontoAprobado: valorNumericoFormulario($(this).find('span.cdr-montoautorizado').text()),
                PlazoEnMeses: valorNumericoFormulario($(this).find('span.cdr-plazomeses').text()),
                FormaDePago: $(this).find('span.cdr-formapago').text(),
                SaldoActual: valorNumericoFormulario($(this).find('span.cdr-saldo').text()),
                EstadoDelCredito: $(this).find('span.cdr-estado').text(),
                TipoDeObligacion: $(this).find('span.cdr-tipoobligacion').text(),
                MontoVencido: valorNumericoFormulario($(this).find('span.cdr-montovencido').text()),
                DiasMora: valorNumericoFormulario($(this).find('span.cdr-diasmora').text())
            });
        });

        $('.tabla-garantia tbody tr.new-row').each(function () {

            let marca = $(this).find('.garantia-marca').val().toUpperCase();
            let descripcion = $(this).find('.garantia-descr').val().toUpperCase();

            const modelo = $(this).find('.garantia-modelo').val();
            const serie = $(this).find('.garantia-serie').val();
            const color = $(this).find('.garantia-color').val();

            const valorCliente = $(this).find('.garantia-val-cliente').val();
            const valorInstitucion = $(this).find('.garantia-val-real').val();

            descripcion = descripcion == undefined ? "" : descripcion;
            marca = marca == undefined ? "" : marca;
            if ((descripcion + marca).length > 0) {
                credito.Garantias.push({
                    Descripcion: descripcion.toUpperCase(),
                    Marca: marca.toUpperCase(),
                    Modelo: modelo.toUpperCase(),
                    Serie: serie.toUpperCase(),
                    Color: color.toUpperCase(),
                    ValorCliente: valorNumericoFormulario(valorCliente),
                    ValorInstitucion: valorNumericoFormulario(valorInstitucion)
                });
            }
        })

        $('.reference-form .card').each(function () {
            let referencia = {
                Nombres: $(this).find('.nombres-referencia').val()?.trim().toUpperCase(),
                Apellidos: $(this).find('.apellidos-referencia').val()?.trim().toUpperCase(),
                Celular: $(this).find('.celular-referencia').val()?.trim(),
                Direccion: $(this).find('.direccion-referencia').val()?.trim().toUpperCase()
            };

            if (referencia.Nombres || referencia.Apellidos || referencia.Celular || referencia.Direccion) {
                credito.ReferenciasPersonales.push(referencia);
            }
        });


    }

    return { cliente, credito };
}

function valorNumericoFormulario(valor) {
    return String(valor ?? '').replaceAll(',', '').trim() || null;
}

function fechaIsoFormulario(valor) {
    if (!valor) {
        return null;
    }

    const [dia, mes, anio] = valor.split('/');
    return anio ? `${anio}-${mes.padStart(2, '0')}-${dia.padStart(2, '0')}` : valor;
}
function refreshImageSection(guidCredito, guidCliente) {
    const xhr = $.ajax({
        url: fileUrl + "?belongsToId=" + guidCredito + "&secondBelongsToId=" + guidCliente,
        type: "POST",
        data: {}
    });
    xhr.done(function (response) {
        $('.photo-image-section').html(response);
    });
}

function globalRefreshImageSection() {
    refreshImageSection(processInfo.GuidCreditoId, processInfo.GuidClienteId,);
}

//Geolocalización de llenado de solicitud.
obtenerGeolocalizacion()
    .then((coords) => {
        geoLocationCredit = coords;
    })
    .catch((error) => {
        console.error("Error al obtener la geolocalización: " + error.message);
    });

const formatoFechaNicaragua = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Managua', year: 'numeric', month: '2-digit', day: '2-digit'
});

function calcularEdadCliente(cedula, fechaActual = new Date()) {
    const fecha = /^[0-9]{3}-([0-9]{2})([0-9]{2})([0-9]{2})-[0-9]{4}[a-y]$/i.exec(cedula);
    if (!fecha || !cedulaEsValida(cedula)) {
        return null;
    }

    const [, dia, mes, anioCorto] = fecha.map(Number);
    const partes = formatoFechaNicaragua.formatToParts(fechaActual);
    const anioActual = Number(partes.find(parte => parte.type === 'year').value);
    const mesActual = Number(partes.find(parte => parte.type === 'month').value);
    const diaActual = Number(partes.find(parte => parte.type === 'day').value);
    const antesDelCumpleanios = mesActual < mes || (mesActual === mes && diaActual < dia);
    const anioInicial = Math.floor(anioActual / 100) * 100 + anioCorto;

    // El patrón gregoriano de años bisiestos se repite cada 400 años.
    for (let anio = anioInicial; anio > 0 && anio >= anioInicial - 400; anio -= 100) {
        if (anio > anioActual || (anio === anioActual && antesDelCumpleanios)) {
            continue;
        }
        const nacimiento = new Date(0);
        nacimiento.setUTCFullYear(anio, mes - 1, dia);
        if (nacimiento.getUTCMonth() === mes - 1 && nacimiento.getUTCDate() === dia) {
            return anioActual - anio - Number(antesDelCumpleanios);
        }
    }

    return null;
}

function cedulaEsValida(cedula) {

    var cedulaValida = false;

    var arregloCedula = [
        { Key: 'A', Val: 0 },
        { Key: 'B', Val: 1 },
        { Key: 'C', Val: 2 },
        { Key: 'D', Val: 3 },
        { Key: 'E', Val: 4 },
        { Key: 'F', Val: 5 },
        { Key: 'G', Val: 6 },
        { Key: 'H', Val: 7 },
        { Key: 'J', Val: 8 },
        { Key: 'K', Val: 9 },
        { Key: 'L', Val: 10 },
        { Key: 'M', Val: 11 },
        { Key: 'N', Val: 12 },
        { Key: 'P', Val: 13 },
        { Key: 'Q', Val: 14 },
        { Key: 'R', Val: 15 },
        { Key: 'S', Val: 16 },
        { Key: 'T', Val: 17 },
        { Key: 'U', Val: 18 },
        { Key: 'V', Val: 19 },
        { Key: 'W', Val: 20 },
        { Key: 'X', Val: 21 },
        { Key: 'Y', Val: 22 }
    ];

    //Creamos un arreglo con el valor de la cedula.
    var numeroCedula = cedula.match(/\d+/g);

    if (numeroCedula == null)
        return false;

    numeroCedula = numeroCedula.toString().replaceAll(',', '');

    var result = (numeroCedula / arregloCedula.length);
    var valorEntero = parseInt(result);
    var numeroPorLetra = numeroCedula - (valorEntero * arregloCedula.length);
    var letraCedula = "";

    if (cedula.match(/[a-zA-Z]+/g) != null)
        letraCedula = cedula.match(/[a-zA-Z]+/g).toString();

    $.each(arregloCedula, function (ind, val) {

        if (val.Key == letraCedula.toUpperCase() && val.Val == numeroPorLetra)
            cedulaValida = true;
    });

    return cedulaValida;
}

function calcularCuota(modeloCuota) {
    const xhr = $.ajax({
        url: Url,
        type: "POST",
        data: {
            "modalidad": modeloCuota.modalidad,
            "capital": modeloCuota.capital,
            "seguro": modeloCuota.seguro,
            "interesMensual": modeloCuota.interesMensual,
            "plazoMeses": modeloCuota.plazoMeses,
            "cuotaDigitada": modeloCuota.montoCuota,
            "diasDeCredito": modeloCuota.diasDeCredito
        }
    });
    xhr.done(function (response) {
        if (response.success) {
            $('.info-cuotas').html(`<span class="lead"><b>${response.numeroCuotas}</b> cuotas de <b>${response.totalCouta}</b> córdobas</span>`);
            $('.cuota-calculada').val(response.totalCouta);
            $('.numero-cuotas').val(response.numeroCuotas);
            $('.tasa-mensual').val(response.interesMensual);

            $('.tasa-mensual').removeClass("required-field");
            $('.cuota-calculada').removeClass("required-field");
            actualizarTotalesFinancieros();
        }
    });
}
