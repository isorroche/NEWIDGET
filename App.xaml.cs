using WidgetMonitor.Services;
using WidgetMonitor.Views;
#if WINDOWS
using WidgetMonitor.Platforms.Windows;
#endif

namespace WidgetMonitor;

/// <summary>
/// La app vive en la bandeja del sistema:
/// - ícono junto al reloj con el color del peor estado → clic abre el semáforo;
/// - incidente nuevo → notificación (De Widget o De Windows, según Configuración);
/// - desde el semáforo, la lista o la notificación se abre el detalle del equipo.
/// </summary>
public partial class App : Application
{
    readonly IServiceProvider _servicios;
    readonly IMonitorService _monitor;
    readonly GestorVentanas _ventanas;
    readonly INotificador _notificador;
#if WINDOWS
    BandejaSistema? _bandeja;
#endif

    public App(IServiceProvider servicios)
    {
        InitializeComponent();
        _servicios = servicios;
        _monitor = servicios.GetRequiredService<IMonitorService>();
        _ventanas = servicios.GetRequiredService<GestorVentanas>();
        _notificador = servicios.GetRequiredService<INotificador>();

        // Tema elegido en Configuración: Claro, Oscuro o Según Windows (por defecto, sigue a Windows en vivo)
        UserAppTheme = PreferenciasUsuario.TemaComoAppTheme;

        _monitor.IncidenteNuevo += (_, e) =>
        {
            _notificador.MostrarIncidente(e.Equipo, e.Incidente);
            _ = ActualizarBandejaAsync();
        };
        _monitor.EstadosActualizados += (_, _) =>
        {
            _ = ActualizarBandejaAsync();
            if (_ventanas.VentanaSemaforo?.Page is SemaforoPage semaforo) semaforo.Refrescar();
        };
        Helpers.Textos.IdiomaCambiado += (_, _) => _ = ActualizarBandejaAsync();   // resumen del ícono
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Ventana principal = semáforo. Arranca oculta y se muestra desde el ícono de la bandeja.
        var semaforo = _servicios.GetRequiredService<SemaforoPage>();
        // Arranca fuera de la pantalla: MAUI muestra la ventana principal al iniciar y, aunque se oculta
        // enseguida, no debe verse ni un instante. Al abrirla desde la bandeja se ancla junto al reloj.
        var ventana = new Window(semaforo) { Title = Helpers.Textos.T("MonitoreoDeEquipos"), Width = 328, Height = 300, X = -32000, Y = -32000 };
        _ventanas.VentanaSemaforo = ventana;

#if WINDOWS
        ventana.Created += (_, _) =>
        {
            UbicacionVentana.Ocultar(ventana);
            _bandeja = new BandejaSistema(() => MainThread.BeginInvokeOnMainThread(_ventanas.AlternarSemaforo));
            _ = ActualizarBandejaAsync();
            RegistrarNotificacionesDeWindows();
        };

        // MAUI activa (y vuelve a mostrar) la ventana principal después de crearla: si no se abrió
        // desde la bandeja, se oculta de nuevo y el teclado vuelve a la app que se estaba usando
        // (si no, al iniciar con Windows la app le sacaría el foco a lo que el usuario esté haciendo).
        var focoAlIniciar = UbicacionVentana.VentanaConFoco();
        ventana.Activated += (_, _) =>
        {
            if (_ventanas.SemaforoAbierto) return;
            UbicacionVentana.Ocultar(ventana);
            UbicacionVentana.DevolverFoco(focoAlIniciar);
        };

        // Como los menús flotantes de Windows: al hacer clic afuera se ocultan el semáforo y la lista
        ventana.Deactivated += (_, _) => _ventanas.AlDesactivarPanel();
        ventana.Destroying += (_, _) => _bandeja?.Dispose();
#endif
        return ventana;
    }

    /// <summary>Color del logo = peor estado entre todos los equipos (ATM, TAS y demás TOM).</summary>
    async Task ActualizarBandejaAsync()
    {
#if WINDOWS
        if (_bandeja is null) return;
        var equipos = await _monitor.ObtenerEquiposAsync();
        var estados = await _monitor.ObtenerEstadosAsync();
        if (equipos.Count == 0 || estados.Count == 0) return;

        var peor = equipos.Select(e => e.Estado).OrderBy(e => e.Prioridad).First();

        var conteo = estados.OrderBy(e => e.Prioridad)
            .Select(e => $"{equipos.Count(x => x.Estado.Nombre == e.Nombre)} {e.Nombre.ToLowerInvariant()}");
        string resumen = Helpers.Textos.T("TotalDeEquipos", equipos.Count) + "\n" + string.Join(" · ", conteo);

        MainThread.BeginInvokeOnMainThread(() => _bandeja.Actualizar(peor.Color, resumen));
#else
        await Task.CompletedTask;
#endif
    }

#if WINDOWS
    /// <summary>Clic en una notificación nativa de Windows: abre el detalle del equipo.</summary>
    void RegistrarNotificacionesDeWindows()
    {
        var manager = Microsoft.Windows.AppNotifications.AppNotificationManager.Default;
        manager.NotificationInvoked += (_, args) =>
        {
            if (args.Arguments.TryGetValue("equipo", out var codigo))
                MainThread.BeginInvokeOnMainThread(() => _ventanas.AbrirDetalle(codigo));
        };
        manager.Register();
    }
#endif
}
