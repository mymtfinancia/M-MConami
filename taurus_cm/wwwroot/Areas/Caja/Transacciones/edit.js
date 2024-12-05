$(document).ready(function () {
  

    $('#date-transaccion').datepicker({
        format: 'dd/mm/yyyy',
        autoclose: true,
        orientation: 'bottom'
    });

    //$('.btn-guardar').click(function () {
    //    const tipodetransaccion = $('.TiposdeTransaccion').val();
    //    const movimiento = $('.TipodeMovimiento').val();
    //    const monto = $('.Monto').val();
    //    const monedaid = $('.Moneda').val();
    //    const descripcion = $('.Descripcion').val();
    //    const referencia = $('.Referencia').val();
    //    const creadopor = $('.Creadopor').val();
    //    const fechadetransaccion = $('#date-transaccion').val();

    //    if (tipodetransaccion == '' || movimientoid == '' || monto == '' || descripcion == '' || referencia == '') {
    //        toastr.warning("Ingrese el todos los datos de la transaccion");
    //        return;
    //    }
    //    $(this).addClass('disabled');
    //    const xhr = $.ajax({
    //        url: '@Url.Action("GuardarTransaccion")',
    //        type: "POST",
    //        data: {
    //            tipodetransaccion = tipodetransaccion,
    //            movimiento = movimineto,
    //            monto = monto,
    //            tipodemoneda = tipomoneda,
    //            descripcion = descripcion,
    //            referencia = referencia,
    //            creadopor = creadopor,
    //            fechadetransaccion = fechadetransaccion


    //        }
    //    });

    //    xhr.done(function (response) {
    //        toastr.success("Registro guardado");
    //        //limpiar cajas
    //    });
    //    xhr.fail(function (dp, textStatus) {
    //        toastr.error("Se produjo un error al obtener la informacion");
    //    });
    //    xhr.always(function () { $('.btn-guardar').removeClass('disabled'); });
    //});

    $('.TiposdeTransaccion').on('change', () => {

        let tipotransaccionid = $(".TiposdeTransaccion option:selected").val();
        
        if (tipotransaccionid === '1') {
            $('.TipodeMovimiento option[value="2"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none'))
            {
                $('.seccionSucursal').addClass('d-none');
            }
        } else if (tipotransaccionid === '2') {
            $('.TipodeMovimiento option[value="2"]').prop('selected', 'selected');
            $('.seccionSucursal').removeClass('d-none');
        } else if (tipotransaccionid === '3') {
            $('.TipodeMovimiento option[value="1"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none'))
            {
                $('.seccionSucursal').addClass('d-none');
            }
        } else {
            $('.TipodeMovimiento option[value="0"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none'))
            {
                $('.seccionSucursal').addClass('d-none');
            }
        }

    });



});