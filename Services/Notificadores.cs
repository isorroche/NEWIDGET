using WidgetMonitor.Models;
using WidgetMonitor.Views;

namespace WidgetMonitor.Services;

/// <summary>Notificación "De Widget": ventana propia en la esquina, con el diseño del widget.</summary>
public class NotificadorWidget : INotificador
{
    readonly GestorVentanas _ventanas;
    public NotificadorWidget(GestorVentanas ventanas) => _ventanas = ventanas;

    public void MostrarIncidente(Equipo equipo, Incidente incidente)
        => _ventanas.AbrirNotificacion(new NotificacionPage(_ventanas, equipo, incidente));
}

#if WINDOWS
/// <summary>
/// Notificación "De Windows": nativa, queda en el centro de notificaciones.
/// Windows maneja el tiempo en pantalla, el sonido y el modo "No molestar".
/// </summary>
public class NotificadorWindows : INotificador
{
    public void MostrarIncidente(Equipo equipo, Incidente incidente)
    {
        var aviso = new Microsoft.Windows.AppNotifications.Builder.AppNotificationBuilder()
            .AddArgument("equipo", equipo.Codigo)
            .AddText($"{equipo.Codigo} · {incidente.Estado.Nombre}")
            .AddText(incidente.Descripcion)
            .AddText(equipo.Sucursal)
            .BuildNotification();

        Microsoft.Windows.AppNotifications.AppNotificationManager.Default.Show(aviso);
    }
}
#endif

/// <summary>Elige la implementación según la preferencia del usuario (se lee en cada aviso, así el cambio aplica al instante).</summary>
public class NotificadorSegunPreferencia : INotificador
{
    readonly NotificadorWidget _widget;
#if WINDOWS
    readonly NotificadorWindows _windows = new();
#endif

    public NotificadorSegunPreferencia(NotificadorWidget widget) => _widget = widget;

    public void MostrarIncidente(Equipo equipo, Incidente incidente)
    {
#if WINDOWS
        if (PreferenciasUsuario.TipoNotificacion == "Windows")
        {
            _windows.MostrarIncidente(equipo, incidente);
            return;
        }
#endif
        _widget.MostrarIncidente(equipo, incidente);
    }
}
