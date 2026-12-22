namespace taurus_cm.Helpers;

public static class EdadCedulaNicaraguense
{
    private static readonly TimeZoneInfo ZonaNicaragua = TimeZoneInfo.FindSystemTimeZoneById("America/Managua");

    public static DateOnly Hoy => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, ZonaNicaragua).Date);

    public static int? Calcular(string cedula, DateOnly hoy)
    {
        if (cedula.Length != 16 || cedula[3] != '-' || cedula[10] != '-'
            || !int.TryParse(cedula.AsSpan(4, 2), out var dia) || dia < 1 || dia > 31
            || !int.TryParse(cedula.AsSpan(6, 2), out var mes) || mes < 1 || mes > 12
            || !int.TryParse(cedula.AsSpan(8, 2), out var anioCorto) || anioCorto < 0)
        {
            return null;
        }

        var anioInicial = hoy.Year / 100 * 100 + anioCorto;
        // El patrón gregoriano de años bisiestos se repite cada 400 años.
        for (var anio = anioInicial; anio > 0 && anio >= anioInicial - 400; anio -= 100)
        {
            if (anio > hoy.Year || dia > DateTime.DaysInMonth(anio, mes))
                continue;

            var nacimiento = new DateOnly(anio, mes, dia);
            if (nacimiento <= hoy)
            {
                var antesDelCumpleanios = hoy.Month < mes || (hoy.Month == mes && hoy.Day < dia);
                return hoy.Year - anio - (antesDelCumpleanios ? 1 : 0);
            }
        }

        return null;
    }
}
