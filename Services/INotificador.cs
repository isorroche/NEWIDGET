using WidgetMonitor.Models;

namespace WidgetMonitor.Services;

/// <summary>
/// Muestra un incidente nuevo. Hay dos implementaciones y el usuario elige en Configuración:
/// "De Widget" (ventana propia, se ve aunque Windows esté en "No molestar") o "De Windows" (nativa, queda en el historial).
/// </summary>
public interface INotificador
{
    void MostrarIncidente(Equipo equipo, Incidente incidente);
}

public static class PreferenciasUsuario
{
    public const string ClaveTipoNotificacion = "TipoNotificacion";   // "Widget" | "Windows"
    public const string ClaveSegundos = "SegundosNotificacion";
    public const string ClaveTema = "Tema";                           // "Claro" | "Oscuro" | "Sistema"

    public static string TipoNotificacion
    {
        get => Preferences.Get(ClaveTipoNotificacion, "Widget");
        set => Preferences.Set(ClaveTipoNotificacion, value);
    }

    public static int SegundosNotificacion
    {
        get => Preferences.Get(ClaveSegundos, 10);
        set => Preferences.Set(ClaveSegundos, value);
    }

    public const string ClaveHastaCerrar = "NotificacionHastaCerrar";

    /// <summary>La notificación "De Widget" no se cierra sola: queda hasta que el usuario la abre o la cierra.</summary>
    public static bool NotificacionHastaCerrar
    {
        get => Preferences.Get(ClaveHastaCerrar, false);
        set => Preferences.Set(ClaveHastaCerrar, value);
    }

    public static string Tema
    {
        get => Preferences.Get(ClaveTema, "Sistema");
        set => Preferences.Set(ClaveTema, value);
    }

    public static AppTheme TemaComoAppTheme => Tema switch
    {
        "Claro" => AppTheme.Light,
        "Oscuro" => AppTheme.Dark,
        _ => AppTheme.Unspecified   // sigue a Windows en vivo
    };
}
