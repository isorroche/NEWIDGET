using CommunityToolkit.Mvvm.ComponentModel;
using WidgetMonitor.Helpers;
using WidgetMonitor.Services;

namespace WidgetMonitor.ViewModels;

/// <summary>
/// Preferencias del usuario. Cada cambio se aplica y se guarda al instante (sin botón Guardar).
/// El sonido y el inicio con Windows no están acá: son configuración general del administrador.
/// </summary>
public partial class ConfiguracionViewModel : ObservableObject
{
    public ConfiguracionViewModel()
    {
        // Al asignar se vuelve a guardar el mismo valor y a aplicar el mismo tema: no cambia nada
        TipoNotificacion = PreferenciasUsuario.TipoNotificacion;
        Segundos = PreferenciasUsuario.SegundosNotificacion;
        HastaCerrar = PreferenciasUsuario.NotificacionHastaCerrar;
        Tema = PreferenciasUsuario.Tema;
    }

    // ---- Notificaciones ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsWidget), nameof(EsWindows))]
    public partial string TipoNotificacion { get; set; }

    public bool EsWidget
    {
        get => TipoNotificacion == "Widget";
        set { if (value) TipoNotificacion = "Widget"; }
    }

    public bool EsWindows
    {
        get => TipoNotificacion == "Windows";
        set { if (value) TipoNotificacion = "Windows"; }
    }

    partial void OnTipoNotificacionChanged(string value) => PreferenciasUsuario.TipoNotificacion = value;

    /// <summary>Tiempo en pantalla de la notificación "De Widget", de 5 a 60 segundos.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoSegundos))]
    public partial double Segundos { get; set; }

    public string TextoSegundos => HastaCerrar ? Textos.T("SinLimite") : $"{(int)Segundos} s";

    /// <summary>La notificación queda en pantalla hasta que el usuario la abre o la cierra.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoSegundos), nameof(PermiteElegirSegundos))]
    public partial bool HastaCerrar { get; set; }

    public bool PermiteElegirSegundos => !HastaCerrar;

    partial void OnHastaCerrarChanged(bool value) => PreferenciasUsuario.NotificacionHastaCerrar = value;

    partial void OnSegundosChanged(double value)
    {
        int redondeado = (int)(Math.Round(value / 5) * 5);   // pasos de 5 segundos
        if (Math.Abs(redondeado - value) > 0.01) { Segundos = redondeado; return; }
        PreferenciasUsuario.SegundosNotificacion = redondeado;
    }

    // ---- Apariencia ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsClaro), nameof(EsOscuro), nameof(EsSistema))]
    public partial string Tema { get; set; }

    public bool EsClaro { get => Tema == "Claro"; set { if (value) Tema = "Claro"; } }
    public bool EsOscuro { get => Tema == "Oscuro"; set { if (value) Tema = "Oscuro"; } }
    public bool EsSistema { get => Tema == "Sistema"; set { if (value) Tema = "Sistema"; } }

    partial void OnTemaChanged(string value)
    {
        PreferenciasUsuario.Tema = value;
        if (Application.Current is not null)
            Application.Current.UserAppTheme = PreferenciasUsuario.TemaComoAppTheme;   // se ve al instante en todas las ventanas
    }

    public string Version => Textos.T("Version", AppInfo.VersionString);

    // ---- Idioma ----
    public bool EsEspanol { get => Textos.Idioma == Textos.Espanol; set { if (value) CambiarIdioma(Textos.Espanol); } }
    public bool EsIngles { get => Textos.Idioma == Textos.Ingles; set { if (value) CambiarIdioma(Textos.Ingles); } }

    void CambiarIdioma(string idioma)
    {
        Textos.Idioma = idioma;   // se ve al instante en todas las ventanas
        OnPropertyChanged(string.Empty);
    }
}
