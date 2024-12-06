
$(document).ready(function () {  
    // Captura el evento click del botón
    $('.btn-guardar').on('click', () => {
    
        // Obtener los valores para la transacción
        let tipodetransaccion = $('.TiposdeTransaccion').val(); 
        let movimiento = $('.TipodeMovimiento').val();
        let monto = $('.Monto').val();
        let tipodemoneda = $('.Moneda').val();; 
        let descripcion = $('.Descripcion').val(); 
        let referencia = $('.Referencia').val();
        let fechadetransaccion = $("#date-transaccion").val();
        let sucursal = $('.Sucursales').val();

        console.info(tipodetransaccion);
        console.info(movimiento);
        console.info(monto);
        console.info(tipodemoneda);
        console.info(descripcion);
        console.info(referencia);
        console.info(fechadetransaccion);
        console.info(sucursal);
        // Realizar la petición AJAX
        //$.ajax({
        //    url: '/Caja/TransaccionesCaja/GuardarTransaccion', // Ruta al método en el controlador
        //    type: 'POST',
        //    data: {
        //        TipoTransaccion: tipodetransaccion,
        //        Movimiento: movimiento,
        //        Monto: monto,
        //        Moneda: tipodemoneda,
        //        Descripcion: descripcion,
        //        Referencia: referencia,
        //        FechaTransaccion: fechadetransaccion,
        //        Sucursal: sucursal
        //    },
        //    success: function (response) {
        //        if (response.Success) {
        //            alert("Transacción guardada exitosamente: " + response.Message);
        //        } else {
        //            alert("Error al guardar la transacción");
        //        }
        //    },
        //    error: function (xhr, status, error) {
        //        console.error("Error en la petición AJAX:", error);
        //        alert("Ocurrió un error al guardar la transacción");
        //    }
        //});
    });

    $('.TiposdeTransaccion').on('change', () => {
        let tipotransaccionid = $(".TiposdeTransaccion option:selected").val();

        if (tipotransaccionid === '1') {
            $('.TipodeMovimiento option[value="2"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none')) {
                $('.seccionSucursal').addClass('d-none');
            }
            $('.seccionSucursal option[value="0"]').prop('selected', 'selected');
        } else if (tipotransaccionid === '2') {
            $('.TipodeMovimiento option[value="2"]').prop('selected', 'selected');
            $('.seccionSucursal').removeClass('d-none');
        } else if (tipotransaccionid === '3') {
            $('.TipodeMovimiento option[value="1"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none')) {
                $('.seccionSucursal').addClass('d-none');
            }
            $('.seccionSucursal option[value="0"]').prop('selected', 'selected');
        } else {
            $('.TipodeMovimiento option[value="0"]').prop('selected', 'selected');
            if (!$('.seccionSucursal').hasClass('d-none')) {
                $('.seccionSucursal').addClass('d-none');
            }
            $('.seccionSucursal option[value="0"]').prop('selected', 'selected');
        }
    });
});  