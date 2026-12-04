using WidgetMonitor.Views;
#if WINDOWS
using WidgetMonitor.Platforms.Windows;
#endif

namespace WidgetMonitor.Services;

/// <summary>Abre, ubica y cierra las ventanas del widget.</summary>
public class GestorVentanas
{
    readonly IServiceProvider _servicios;

    public GestorVentanas(IServiceProvider servicios) => _servicios = servicios;

    /// <summary>Ventana principal: el semáforo. Vive oculta y se muestra desde el ícono de la bandeja.</summary>
    public Window? VentanaSemaforo { get; set; }

    /// <summary>Panel de la lista de equipos, a la izquierda del semáforo. Se crea la primera vez que se abre.</summary>
    public Window? VentanaLista { get; private set; }

    DateTime _ocultadoPorClicAfuera;

    /// <summary>
    /// Estado propio de "semáforo abierto". No se le pregunta a Windows: la ventana arranca oculta
    /// pero Windows la sigue dando por visible y activa hasta el primer cambio de foco.
    /// </summary>
    bool _abierto;
    int _aperturas;

    /// <summary>True si el semáforo se abrió desde la bandeja y sigue abierto.</summary>
    public bool SemaforoAbierto => _abierto;
    public void AlternarSemaforo()
    {
        if (VentanaSemaforo is null) return;
#if WINDOWS
        if (_abierto)
        {
            OcultarPaneles();
            return;
        }
        // El clic en el ícono primero le quita el foco al semáforo y lo oculta:
        // ese mismo clic no lo tiene que volver a abrir.
        if ((DateTime.Now - _ocultadoPorClicAfuera).TotalMilliseconds < 400) return;

        _abierto = true;
        _aperturas++;
        UbicacionVentana.Mostrar(VentanaSemaforo);
        if (VentanaSemaforo.Page is SemaforoPage pagina) pagina.Refrescar();
#endif
    }

    /// <summary>
    /// Muestra, reacomoda u oculta el panel de la lista según el estado elegido en el semáforo.
    /// Solo se muestra junto con el semáforo.
    /// </summary>
    public void ActualizarLista()
    {
#if WINDOWS
        bool abierta = _abierto && _servicios.GetRequiredService<ViewModels.SemaforoViewModel>().ListaAbierta;
        if (!abierta)
        {
            if (VentanaLista is null || !UbicacionVentana.EstaVisible(VentanaLista)) return;
            bool teniaFoco = UbicacionVentana.EsPrimerPlano(VentanaLista);
            UbicacionVentana.Ocultar(VentanaLista);
            // Cerrada con su X: el foco vuelve al semáforo (si no, Windows se lo da a otra app y se cierra todo)
            if (_abierto && teniaFoco && VentanaSemaforo is not null) UbicacionVentana.Mostrar(VentanaSemaforo);
            return;
        }

        if (VentanaLista is null)
        {
            var pagina = _servicios.GetRequiredService<ListaEquiposPage>();
            // Nace fuera de la pantalla: se ve recién cuando queda ubicada al lado del semáforo
            var ventana = new Window(pagina) { Title = Helpers.Textos.T("Equipos"), Width = ListaEquiposPage.AnchoLista, Height = 300, X = -32000, Y = -32000 };
            ventana.Created += (_, _) => pagina.Reubicar();
            ventana.Deactivated += (_, _) => AlDesactivarPanel();            ventana.Destroying += (_, _) => { if (VentanaLista == ventana) VentanaLista = null; };
            VentanaLista = ventana;
            Application.Current?.OpenWindow(ventana);
        }
        else
        {
            if (VentanaLista.Page is ListaEquiposPage pagina) pagina.Reubicar();
            UbicacionVentana.Mostrar(VentanaLista);
        }
#endif
    }

    /// <summary>
    /// Como los menús flotantes de Windows: al hacer clic afuera se ocultan el semáforo y la lista.
    /// Pasar de un panel al otro no cuenta como clic afuera.
    /// </summary>
    public void AlDesactivarPanel()
    {
#if WINDOWS
        // Una pérdida de foco de cuando el semáforo estaba cerrado no cuenta (por ejemplo, la del mismo clic que lo abre)
        if (!_abierto) return;
        int apertura = _aperturas;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(300);   // da tiempo a que se active el otro panel (la lista tarda más la primera vez)
            if (!_abierto || apertura != _aperturas || EsPanelActivo()) return;
            OcultarPaneles();
            _ocultadoPorClicAfuera = DateTime.Now;
        });
#endif
    }

#if WINDOWS
    // Configuración se abre desde el engranaje del semáforo: pasar a ella tampoco cierra el semáforo
    bool EsPanelActivo() =>
        (VentanaSemaforo is not null && UbicacionVentana.EsPrimerPlano(VentanaSemaforo)) ||
        (VentanaLista is not null && UbicacionVentana.EsPrimerPlano(VentanaLista)) ||
        (_configuracion?.Handler is not null && UbicacionVentana.EsPrimerPlano(_configuracion));

    void OcultarPaneles()
    {
        _abierto = false;
        if (VentanaLista is not null) UbicacionVentana.Ocultar(VentanaLista);
        if (VentanaSemaforo is not null) UbicacionVentana.Ocultar(VentanaSemaforo);

        // La próxima vez el semáforo abre limpio: sin estado elegido ni lista abierta
        var vm = _servicios.GetRequiredService<ViewModels.SemaforoViewModel>();
        if (vm.ListaAbierta) vm.CerrarListaCommand.Execute(null);

        ReubicarNotificaciones();   // si había notificaciones apiladas sobre el semáforo, vuelven a la esquina
    }
#endif

    /// <summary>Detalles abiertos, por código de equipo: uno solo por equipo.</summary>
    readonly Dictionary<string, Window> _detalles = new(StringComparer.OrdinalIgnoreCase);

    public void AbrirDetalle(string codigoEquipo)
    {
        // Si ese equipo ya está abierto, se trae al frente (donde y como el usuario lo dejó)
        if (_detalles.TryGetValue(codigoEquipo, out var abierta) && abierta.Handler is not null)
        {
#if WINDOWS
            UbicacionVentana.Mostrar(abierta);
#endif
            return;
        }

        var pagina = _servicios.GetRequiredService<DetalleEquipoPage>();
        pagina.CodigoEquipo = codigoEquipo;
        // Nace fuera de la pantalla: se ve recién cuando tiene el alto del contenido y queda junto al reloj
        var ventana = new Window(pagina) { Title = Helpers.Textos.T("DetalleDelEquipo"), Width = 420, Height = 760, X = -32000, Y = -32000 };
        ventana.Destroying += (_, _) =>
        {
            if (_detalles.TryGetValue(codigoEquipo, out var v) && v == ventana) _detalles.Remove(codigoEquipo);
        };
        _detalles[codigoEquipo] = ventana;
        Application.Current?.OpenWindow(ventana);
    }

    public void AbrirConfiguracion()
    {
#if WINDOWS
        // Una sola: si ya está abierta, se trae al frente
        if (_configuracion is not null) { UbicacionVentana.Mostrar(_configuracion); return; }
#endif
#if WINDOWS
        // Va en el mismo rincón que el semáforo y es más ancha: la lista quedaría tapada en parte
        var vm = _servicios.GetRequiredService<ViewModels.SemaforoViewModel>();
        if (vm.ListaAbierta) vm.CerrarListaCommand.Execute(null);
#endif
        var pagina = _servicios.GetRequiredService<ConfiguracionPage>();
        var ventana = new Window(pagina) { Title = Helpers.Textos.T("Configuracion"), Width = 400, Height = 480, X = -32000, Y = -32000 };
        ventana.Destroying += (_, _) => { _configuracion = null; ReubicarNotificaciones(); };
        _configuracion = ventana;
        Application.Current?.OpenWindow(ventana);
    }

    /// <summary>
    /// Cierra Configuración. Si se abrió desde el semáforo, se vuelve a él, que sigue abierto.
    /// El foco se le pasa al semáforo antes de cerrar, mientras la app todavía lo tiene: después
    /// Windows ya se lo dio a otra app, no deja recuperarlo y el semáforo se ocultaba por perder el foco.
    /// </summary>
    public void CerrarConfiguracion()
    {
        if (_configuracion is not { } ventana) return;
#if WINDOWS
        UbicacionVentana.CubrirParaCerrar(ventana);   // que no se vea pasar el semáforo por delante
        if (_abierto && VentanaSemaforo is not null) UbicacionVentana.Mostrar(VentanaSemaforo);
#endif
        Cerrar(ventana);
    }

    /// <summary>Configuración abierta (va junto al reloj, como el semáforo): las notificaciones se apilan encima.</summary>
    Window? _configuracion;

    public void AbrirNotificacion(NotificacionPage pagina)
    {
        // Nace fuera de la pantalla: se ve recién cuando la página midió su alto y quedó en la esquina
        var ventana = new Window(pagina) { Title = Helpers.Textos.T("NuevoIncidente"), Width = NotificacionPage.Ancho, Height = 160, X = -32000, Y = -32000 };
#if WINDOWS
        // Como las notificaciones de Windows: se ve y recibe clics, pero no le quita el teclado a la app
        // que el usuario está usando (ni cierra el semáforo por perder el foco).
        var conFoco = UbicacionVentana.VentanaConFoco();
        ventana.Created += (_, _) => UbicacionVentana.NoActivar(ventana);
        ventana.Activated += (_, _) =>
        {
            UbicacionVentana.DevolverFoco(conFoco);
            UbicacionVentana.AlFrenteSinActivar(ventana);
        };
        // Al cerrarse una, las de arriba bajan a ocupar su lugar
        ventana.Destroying += (_, _) => { if (_notificaciones.Remove(ventana)) ReubicarNotificaciones(); };
#endif
        _notificaciones.Insert(0, ventana);

        // Con "Mantener en pantalla" se pueden juntar varias: se apilan hasta MaxNotificaciones
        // y, si llega otra, se cierra la más vieja (el incidente sigue en el semáforo y en el ícono).
        if (_notificaciones.Count > MaxNotificaciones) Cerrar(_notificaciones[^1]);

        Application.Current?.OpenWindow(ventana);
    }

    const int MaxNotificaciones = 4;

    /// <summary>Notificaciones abiertas, la más nueva primero.</summary>
    readonly List<Window> _notificaciones = [];

    /// <summary>
    /// Apila las notificaciones en la esquina, junto al reloj: la más nueva abajo y las anteriores encima,
    /// con 12 de separación. Si el semáforo o la configuración están abiertos (también van junto al reloj),
    /// la pila va encima del más alto para no taparlo; si ahí no entra, va a su izquierda, alineada abajo.
    /// </summary>
    public void ReubicarNotificaciones()
    {
#if WINDOWS
        var paginas = _notificaciones.Where(v => v.Handler is not null).Select(v => v.Page).OfType<NotificacionPage>().ToList();
        if (paginas.Count == 0) return;

        // El panel abierto junto al reloj más alto: semáforo o configuración
        Window? panel = null;
        if (_abierto && VentanaSemaforo is not null) panel = VentanaSemaforo;
        if (_configuracion?.Handler is not null && UbicacionVentana.EstaVisible(_configuracion) &&
            (panel is null || UbicacionVentana.Alto(_configuracion) > UbicacionVentana.Alto(panel)))
            panel = _configuracion;

        double abajo = 0, derecha = 0;
        if (panel is not null)
        {
            double altoPila = paginas.Sum(p => p.AltoContenido + 16);   // 12 de separación + el borde de la ventana
            abajo = UbicacionVentana.Alto(panel) + 12;
            if (abajo + altoPila + 12 > UbicacionVentana.AltoAreaTrabajo(panel))
            {
                abajo = 0;
                derecha = UbicacionVentana.Ancho(panel) + 12;
            }
        }

        foreach (var pagina in paginas)
        {
            pagina.Ubicar(abajo, derecha);
            abajo += (pagina.Window is { } v ? UbicacionVentana.Alto(v) : pagina.AltoContenido) + 12;   // alto real (con el borde)
        }
#endif
    }

    public static void Cerrar(Window? ventana)
    {
        if (ventana is null) return;
#if WINDOWS
        // Se cubre antes de cerrarla: si no, Windows la muestra blanca un instante y la desvanece (pantallazo al cerrar)
        UbicacionVentana.CubrirParaCerrar(ventana);
#endif
        Application.Current?.CloseWindow(ventana);
    }
}
