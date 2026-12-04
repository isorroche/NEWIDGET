using System.Globalization;

namespace WidgetMonitor.Helpers;

public static class Formatos
{
    static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    public static string Moneda(decimal importe) => "$" + importe.ToString("N0", Ar);

    public static string Numero(int n) => n.ToString("N0", Ar);

    public static string FechaHora(DateTime d) => d.ToString("dd/MM/yyyy HH:mm", Ar);

    /// <summary>"2 d 5 h 18 min", "4 h 7 min" o "35 min".</summary>
    public static string Duracion(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        var partes = new List<string>();
        if (t.Days > 0) partes.Add($"{t.Days} d");
        if (t.Days > 0 || t.Hours > 0) partes.Add($"{t.Hours} h");
        partes.Add($"{t.Minutes} min");
        return string.Join(" ", partes);
    }
}
