namespace WidgetMonitor.Helpers;

/// <summary>
/// Todo lo que se deriva del color de estado que llega de configuración.
/// Nunca se asume un color fijo: rojo, amarillo o verde pueden cambiar en la herramienta principal.
/// </summary>
public static class ColorHelper
{
    static readonly Color TextoOscuro = Color.FromArgb("#2B1D00");

    /// <summary>Luminancia relativa (WCAG) entre 0 (negro) y 1 (blanco).</summary>
    public static double Luminancia(Color c)
    {
        static double Canal(float v) => v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        return 0.2126 * Canal(c.Red) + 0.7152 * Canal(c.Green) + 0.0722 * Canal(c.Blue);
    }

    /// <summary>Texto que se lee bien sobre un fondo sólido de ese color.</summary>
    public static Color TextoSobre(Color fondo) => Luminancia(fondo) > 0.4 ? TextoOscuro : Colors.White;

    /// <summary>Fondo suave del estado (recuadros, franja de estado).</summary>
    public static Color Tinte(Color estado, bool oscuro) =>
        oscuro ? Mezclar(estado, Color.FromArgb("#1D2127"), 0.22) : Mezclar(estado, Colors.White, 0.12);

    /// <summary>Color del texto/ícono sobre el fondo suave del estado.</summary>
    public static Color FrenteSobreTinte(Color estado, bool oscuro) =>
        oscuro ? Mezclar(estado, Colors.White, 0.55) : Mezclar(estado, Colors.Black, 0.72);

    /// <summary>Mezcla <paramref name="a"/> sobre <paramref name="b"/> con la proporción indicada de <paramref name="a"/>.</summary>
    public static Color Mezclar(Color a, Color b, double proporcionA)
    {
        float p = (float)proporcionA;
        return new Color(a.Red * p + b.Red * (1 - p), a.Green * p + b.Green * (1 - p), a.Blue * p + b.Blue * (1 - p));
    }
}
