namespace taurus_cm.Helpers
{
    public static class ReporteCierreHelper
    {
        private static readonly TimeSpan InicioVentanaCierre = new(23, 28, 0);
        private static readonly TimeSpan FinVentanaCierre = new(23, 59, 59);

        public const string MensajeBloqueoIndicadores =
            "Este reporte esta bloqueado temporalmente por el proceso de cierre diario. Intente nuevamente despues de medianoche.";

        public static bool EstaEnVentanaCierreIndicadores(DateTime fechaActual)
        {
            var horaActual = fechaActual.TimeOfDay;
            return horaActual >= InicioVentanaCierre && horaActual <= FinVentanaCierre;
        }

        public static object ObtenerRespuestaBloqueoIndicadores()
        {
            return new
            {
                success = false,
                bloqueadoPorCierre = true,
                message = MensajeBloqueoIndicadores
            };
        }
    }
}
