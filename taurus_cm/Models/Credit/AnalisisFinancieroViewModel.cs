using System.Globalization;
using taurus_cm.Models.Cliente;

namespace taurus_cm.Models.Credit;

public sealed record ConceptoFinanciero(string Nombre, decimal? Importe);

public sealed record VentaAnalizada(string Producto, decimal? Cantidad, decimal? Precio,
    decimal? CostoUnitario, decimal? Ventas, decimal? Costo)
{
    public decimal? Ganancia => Ventas - Costo;
    public decimal? Margen => AnalisisFinancieroViewModel.Porcentaje(Ganancia, Ventas);
}

public sealed record DiaVentas(string Nombre, string Nivel, decimal? Importe);

public sealed record CapacidadPago(decimal? Excedente, decimal? CuotaVigente, decimal? CuotaNueva)
{
    public decimal? Disponibilidad => Excedente - CuotaNueva;
    public decimal? Compromiso => AnalisisFinancieroViewModel.Porcentaje(CuotaNueva, Excedente);
    public decimal? Cobertura => AnalisisFinancieroViewModel.Dividir(Excedente + CuotaVigente, CuotaVigente + CuotaNueva);
}

public sealed class AnalisisFinancieroViewModel
{
    public const int SemanasPorMes = 4;
    public IReadOnlyList<ConceptoFinanciero> Activos { get; }
    public IReadOnlyList<ConceptoFinanciero> Pasivos { get; }
    public IReadOnlyList<ConceptoFinanciero> OtrosIngresos { get; }
    public IReadOnlyList<ConceptoFinanciero> OtrosEgresos { get; }
    public IReadOnlyList<ConceptoFinanciero> Compras { get; }
    public IReadOnlyList<VentaAnalizada> Ventas { get; }
    public IReadOnlyList<DiaVentas> Dias { get; }
    public List<string> Alertas { get; } = [];

    public bool TieneCaptura { get; }
    public bool CapturaParcial { get; }
    public decimal? TotalActivos { get; }
    public decimal? TotalPasivos { get; }
    public decimal? TotalIngresos { get; }
    public decimal? TotalEgresos { get; }
    public decimal? VentasMensuales { get; }
    public decimal? CostoVentas { get; }
    public decimal? ComprasMensuales { get; }
    public decimal? CuotaVigente { get; }
    public decimal? CuotaNueva { get; }
    public CapacidadPago Ficha { get; }
    public CapacidadPago Economico { get; }

    public decimal? Patrimonio => TotalActivos - TotalPasivos;
    public decimal? Endeudamiento => Porcentaje(TotalPasivos, TotalActivos);
    public decimal? Autonomia => Porcentaje(Patrimonio, TotalActivos);
    public decimal? Solvencia => Dividir(TotalActivos, TotalPasivos);
    public decimal? Apalancamiento => Dividir(TotalPasivos, Patrimonio);
    public decimal? LiquidezInmediata { get; }
    public decimal? GananciaBruta => VentasMensuales - CostoVentas;
    public decimal? MargenBruto => Porcentaje(GananciaBruta, VentasMensuales);
    public decimal? Concentracion => Ventas.Count > 0 && Ventas.All(v => v.Ventas.HasValue)
        ? Porcentaje(Ventas.Max(v => v.Ventas), VentasMensuales) : null;
    public decimal? CargaFinanciera => Porcentaje(CuotaVigente + CuotaNueva, TotalIngresos);
    public decimal? VentasSemanales => SumaCompleta(Dias.Select(d => d.Importe));
    public decimal? VentasPatronMensual => VentasSemanales * SemanasPorMes;
    public decimal? DiferenciaVentas => VentasPatronMensual - VentasMensuales;
    public decimal? DiferenciaCompras => ComprasMensuales - CostoVentas;
    public decimal? DependenciaOtrosIngresos => Porcentaje(SumaDeclarada(OtrosIngresos), TotalIngresos);
    public decimal? EgresosEconomicos => SumaCompleta([SumaDeclarada(OtrosEgresos) ?? 0, CostoVentas]);

    public AnalisisFinancieroViewModel(InformacionFinancieraInput informacion)
    {
        var d = informacion.Datos;
        var t = informacion.Resultados;
        Activos = [new("Efectivo en caja", d.EfectivoCaja), new("Cuentas de ahorro", d.CuentasAhorro),
            new("Cuentas por cobrar", d.CuentasCobrar), new("Inventarios", d.Inventarios),
            new("Bienes muebles", d.BienesMuebles), new("Equipos de trabajo", d.EquiposTrabajo),
            new("Vehículos y maquinaria", d.VehiculosMaquinaria), new("Terrenos", d.Terrenos),
            new("Edificios", d.Edificios), new("Ganado", d.Ganado), new("Otros activos", d.OtrosActivos)];
        Pasivos = [new("Préstamos a bancos", d.PrestamosBancos), new("Préstamos a instituciones", d.PrestamosInstituciones),
            new("Préstamos a familiares", d.PrestamosFamiliares), new("Adeudos comerciales", d.AdeudosCasasComerciales),
            new("Cuentas por pagar a proveedores", d.CuentasPagarProveedores), new("Anticipos de clientes", d.AnticiposClientes),
            new("Pasivo laboral", d.PasivoLaboral), new("Gastos acumulados", d.GastosAcumulados), new("Otros pasivos", d.OtrosPasivos)];
        OtrosIngresos = [new("Aportes del cónyuge", d.AportesConyuge), new("Aportes familiares", d.AportesFamiliares),
            new("Remesas familiares", d.RemesasFamiliares), new("Pensión", d.PensionJubilacion),
            new("Ingresos de otros negocios", d.IngresosOtrosNegocios), new("Sueldos y salarios", d.SueldosSalarios),
            new("Alquileres", d.IngresosAlquiler), new("Remesas o mesada", d.RemesasMesada)];
        OtrosEgresos = [new("Gastos familiares", d.GastosFamiliares), new("Servicios básicos", d.ServiciosBasicos),
            new("Cuotas vigentes", d.CuotasPrestamosVigentes), new("Pago de empleados", d.PagoEmpleados),
            new("Alquiler", d.EgresosAlquiler), new("Impuestos", d.PagoImpuestos), new("INSS e INATEC", d.PagoInssInatec),
            new("INSS e INATEC como empleado", d.PagoInssInatecEmpleado),
            new(string.IsNullOrWhiteSpace(d.DescripcionOtrosEgresos) ? "Otros egresos" : $"Otros egresos ({d.DescripcionOtrosEgresos})", d.OtrosEgresos)];
        Compras = [new("Contado", informacion.Compras.Contado), new("Crédito", informacion.Compras.Credito),
            new("Consignación", informacion.Compras.Consignacion)];
        Ventas = informacion.Ventas.Select(v => new VentaAnalizada(v.Producto, v.CantidadMensual, v.PrecioUnitario,
            v.CostoUnitario, MultiplicarImportes(v.CantidadMensual, v.PrecioUnitario),
            MultiplicarImportes(v.CantidadMensual, v.CostoUnitario))).ToList();
        var e = informacion.Estacionalidad;
        Dias = [CrearDia("Lunes", e.Lunes, e), CrearDia("Martes", e.Martes, e), CrearDia("Miércoles", e.Miercoles, e),
            CrearDia("Jueves", e.Jueves, e), CrearDia("Viernes", e.Viernes, e), CrearDia("Sábado", e.Sabado, e),
            CrearDia("Domingo", e.Domingo, e)];

        var conceptos = Activos.Concat(Pasivos).Concat(OtrosIngresos).Concat(OtrosEgresos).Concat(Compras).ToList();
        TieneCaptura = conceptos.Any(c => c.Importe.HasValue) || Ventas.Count > 0 ||
            Dias.Any(dia => dia.Nivel != "Sin información") || e.MontoNormal.HasValue || e.MontoAlta.HasValue || e.MontoBaja.HasValue;
        CapturaParcial = TieneCaptura && (conceptos.Any(c => !c.Importe.HasValue) || Ventas.Count == 0 ||
            Ventas.Any(v => !v.Ventas.HasValue || !v.Costo.HasValue) || Dias.Any(dia => !dia.Importe.HasValue));

        TotalActivos = SumaDeclarada(Activos).HasValue ? LeerTotal(t.TotalActivos) : null;
        TotalPasivos = SumaDeclarada(Pasivos).HasValue ? LeerTotal(t.TotalPasivos) : null;
        VentasMensuales = SumaCompleta(Ventas.Select(v => v.Ventas)).HasValue ? LeerTotal(t.VentasMensualesNegocio) : null;
        CostoVentas = SumaCompleta(Ventas.Select(v => v.Costo));
        ComprasMensuales = SumaDeclarada(Compras).HasValue ? LeerTotal(t.ComprasMensualesMercaderia) : null;
        TotalIngresos = VentasMensuales.HasValue || SumaDeclarada(OtrosIngresos).HasValue ? LeerTotal(t.TotalIngresos) : null;
        TotalEgresos = ComprasMensuales.HasValue || SumaDeclarada(OtrosEgresos).HasValue ? LeerTotal(t.TotalEgresos) : null;
        CuotaVigente = d.CuotasPrestamosVigentes;
        var cuotaProyectada = LeerTotal(t.CuotaProyectadaMensual);
        CuotaNueva = cuotaProyectada > 0 ? cuotaProyectada : null;
        LiquidezInmediata = d.EfectivoCaja + d.CuentasAhorro;

        Ficha = new(TotalIngresos.HasValue && TotalEgresos.HasValue ? LeerTotal(t.ResultadoIngresosEgresos) : null, CuotaVigente, CuotaNueva);
        Economico = new(TotalIngresos - EgresosEconomicos, CuotaVigente, CuotaNueva);

        if (CapturaParcial) Alertas.Add("Información financiera parcial. Los totales de la ficha consideran los importes vacíos como cero.");
        if (!CuotaNueva.HasValue) Alertas.Add("No se dispone de una cuota mensual proyectada válida.");
        if (!CuotaVigente.HasValue) Alertas.Add("Las cuotas vigentes no fueron informadas. La cobertura de deuda y la carga financiera no están disponibles.");
        if (Ficha.Disponibilidad < 0) Alertas.Add("La disponibilidad posterior al crédito es negativa según la ficha financiera.");
        if (Economico.Disponibilidad < 0) Alertas.Add("La disponibilidad posterior al crédito es negativa según el resultado económico.");
        if (Patrimonio < 0) Alertas.Add("El patrimonio declarado es negativo.");
        if (GananciaBruta < 0) Alertas.Add("El costo de ventas supera las ventas mensuales.");
        if (Ventas.Any(v => v.Ganancia < 0)) Alertas.Add("Hay productos con pérdida bruta.");
        if (DiferenciaVentas.HasValue && DiferenciaVentas != 0) Alertas.Add("Las dos estimaciones de ventas presentan diferencias. Revisar su origen.");
        if (DiferenciaCompras.HasValue && DiferenciaCompras != 0) Alertas.Add("Las compras difieren del costo de ventas. Revisar abastecimiento e inventario.");
    }

    public static decimal? Dividir(decimal? numerador, decimal? denominador)
    {
        try { return denominador > 0 ? numerador / denominador : null; }
        catch (OverflowException) { return null; }
    }

    public static decimal? Porcentaje(decimal? numerador, decimal? denominador)
    {
        try { return Dividir(numerador, denominador) * 100; }
        catch (OverflowException) { return null; }
    }

    private static decimal? LeerTotal(string? valor) => decimal.TryParse(valor, NumberStyles.Number,
        CultureInfo.InvariantCulture, out var importe) ? importe : null;

    private static decimal? MultiplicarImportes(decimal? cantidad, decimal? precio)
    {
        try { return cantidad.HasValue && precio.HasValue ? decimal.Round(cantidad.Value * precio.Value, 2, MidpointRounding.AwayFromZero) : null; }
        catch (OverflowException) { return null; }
    }

    private static decimal? SumaCompleta(IEnumerable<decimal?> valores)
    {
        var importes = valores.ToList();
        if (importes.Count == 0 || importes.Any(v => !v.HasValue)) return null;
        try { return importes.Sum(); }
        catch (OverflowException) { return null; }
    }

    private static decimal? SumaDeclarada(IEnumerable<ConceptoFinanciero> conceptos)
    {
        var importes = conceptos.Where(c => c.Importe.HasValue).Select(c => c.Importe).ToList();
        return importes.Count > 0 ? importes.Sum() : null;
    }

    private static DiaVentas CrearDia(string nombre, int? nivel, EstacionalidadVentasInput datos) => nivel switch
    {
        1 => new(nombre, "Normal", datos.MontoNormal),
        2 => new(nombre, "Alta", datos.MontoAlta),
        3 => new(nombre, "Baja", datos.MontoBaja),
        4 => new(nombre, "Cerrado", 0),
        _ => new(nombre, "Sin información", null)
    };
}
