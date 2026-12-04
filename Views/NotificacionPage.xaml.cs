using WidgetMonitor.Converters;
using WidgetMonitor.Helpers;
using WidgetMonitor.Models;
using WidgetMonitor.Services;

namespace WidgetMonitor.Views;

public partial class NotificacionPage : ContentPage
{
    public const double Ancho = 360;

    readonly GestorVentanas _ventanas;
    readonly string _codigoEquipo;
    readonly TimeSpan _duracion;
    readonly bool _hastaCerrar;
    readonly DateTime _llegada = DateTime.Now;
    TimeSpan _restante;
    IDispatcherTimer? _reloj;
    bool _pausada;

    public NotificacionPage(GestorVentanas ventanas, Equipo equipo, Incidente incidente)
    {
        InitializeComponent();
        _ventanas = ventanas;
        _codigoEquipo = equipo.Codigo;
        _duracion = _restante = TimeSpan.FromSeconds(PreferenciasUsuario.SegundosNotificacion);
        // "Mantener en pantalla": sin barra de tiempo; queda hasta que el usuario la abre o la cierra
        _hastaCerrar = PreferenciasUsuario.NotificacionHastaCerrar;
        RielTiempo.IsVisible = !_hastaCerrar;

        // Toda la tarjeta con el color del estado del incidente; texto blanco u oscuro según luminosidad
        var fondo = incidente.Estado.Color;
        var texto = ColorHelper.TextoSobre(fondo);
        bool textoOscuro = !texto.Equals(Colors.White);

        BackgroundColor = fondo;
        foreach (var l in new[] { Encabezado, TextoCodigo, TextoSucursal, TextoIncidente }) l.TextColor = texto;
        Encabezado.Opacity = TextoSucursal.Opacity = 0.85;
        IconoCerrar.Stroke = texto;

        RecuadroTom.BackgroundColor = textoOscuro ? Color.FromRgba(43, 29, 0, 0.12) : Color.FromRgba(255, 255, 255, 0.18);
        IconoTom.Stroke = texto;
        IconoTom.Data = (Microsoft.Maui.Controls.Shapes.Geometry?)new TrazoAGeometriaConverter()
            .Convert(equipo.Tipo, typeof(Microsoft.Maui.Controls.Shapes.Geometry), null, System.Globalization.CultureInfo.InvariantCulture);

        TextoCodigo.Text = equipo.Codigo;
        TextoSucursal.Text = equipo.Sucursal;
        TextoIncidente.Text = incidente.Descripcion;

        RielTiempo.BackgroundColor = textoOscuro ? Color.FromRgba(43, 29, 0, 0.10) : Color.FromRgba(0, 0, 0, 0.12);
        BarraTiempo.Color = textoOscuro ? Color.FromRgba(43, 29, 0, 0.40) : Color.FromRgba(255, 255, 255, 0.55);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(30);   // da tiempo a que el contenido tenga tamaño para medirlo
            _ventanas.ReubicarNotificaciones();
        });

        _reloj = Dispatcher.CreateTimer();
        _reloj.Interval = TimeSpan.FromMilliseconds(100);
        _reloj.Tick += (_, _) =>
        {
            ActualizarEncabezado();
            if (_hastaCerrar || _pausada) return;
            _restante -= _reloj.Interval;
            BarraTiempo.WidthRequest = Math.Max(0, Width * (_restante / _duracion));
            if (_restante <= TimeSpan.Zero) Cerrar();
        };
        _reloj.Start();
    }

    /// <summary>"Nuevo incidente · ahora" y, si queda en pantalla, "· hace 5 min", "· hace 1 h 20 min".</summary>
    void ActualizarEncabezado()
    {
        var transcurrido = DateTime.Now - _llegada;
        string texto = transcurrido.TotalMinutes < 1 ? Textos.T("NuevoIncidenteAhora") : Textos.T("NuevoIncidenteHace", Formatos.Duracion(transcurrido));
        if (Encabezado.Text != texto) Encabezado.Text = texto;
    }

    /// <summary>Alto que necesita el contenido (el incidente puede ocupar dos líneas).</summary>
    public double AltoContenido => Math.Ceiling(Tarjeta.Measure(
#if WINDOWS
        Window is null ? Ancho : WidgetMonitor.Platforms.Windows.UbicacionVentana.AnchoContenido(Window, Ancho),
#else
        Ancho,
#endif
        double.PositiveInfinity).Height);

    /// <summary>Junto al reloj, en el lugar que le toca en la pila (lo calcula GestorVentanas).</summary>
    public void Ubicar(double separacionAbajo, double separacionDerecha = 0)
    {
        if (Window is null) return;
#if WINDOWS
        WidgetMonitor.Platforms.Windows.UbicacionVentana.AnclarAbajoDerecha(Window, Ancho, AltoContenido,
            separacionDerecha: separacionDerecha, separacionAbajo: separacionAbajo);
        WidgetMonitor.Platforms.Windows.UbicacionVentana.AlFrenteSinActivar(Window);
#endif
    }

    // Pausa mientras el mouse está encima, para poder leer tranquilo
    void Mouse_Entro(object? sender, PointerEventArgs e) => _pausada = true;
    void Mouse_Salio(object? sender, PointerEventArgs e) => _pausada = false;

    void Abrir_Tapped(object? sender, TappedEventArgs e)
    {
        _ventanas.AbrirDetalle(_codigoEquipo);
        Cerrar();
    }

    void Cerrar_Tapped(object? sender, TappedEventArgs e) => Cerrar();

    void Cerrar()
    {
        _reloj?.Stop();
        GestorVentanas.Cerrar(Window);
    }
}
