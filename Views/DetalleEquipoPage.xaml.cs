using System.ComponentModel;
using WidgetMonitor.ViewModels;

namespace WidgetMonitor.Views;

public partial class DetalleEquipoPage : ContentPage
{
    readonly DetalleEquipoViewModel _vm;
    IDispatcherTimer? _reloj;

    /// <summary>Código del equipo a mostrar (lo define quien abre la ventana: semáforo, lista o notificación).</summary>
    public string CodigoEquipo { get; set; } = "S1BBM385";

    public DetalleEquipoPage(DetalleEquipoViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.PropertyChanged += AlCambiarVm;
    }

    // Con otro idioma los textos cambian de largo (y alguno puede ocupar otra línea).
    // Solo mientras la ventana está abierta: una ya cerrada no se puede medir (la app se caía).
    void AlCambiarIdioma(object? sender, EventArgs e)
    {
        if (Window?.Handler is null) return;
        _vm.RefrescarTextos();
        AjustarAltoVentana();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Helpers.Textos.IdiomaCambiado += AlCambiarIdioma;
        await _vm.CargarAsync(CodigoEquipo);
        foreach (var incidente in _vm.Incidentes)
            incidente.PropertyChanged += (_, ev) =>
            {
                if (ev.PropertyName == nameof(IncidenteItemViewModel.Editando)) AjustarAltoVentana();
            };
        AjustarAltoVentana();

        // Refresca "2 d 5 h 18 min" cada minuto
        _reloj ??= Dispatcher.CreateTimer();
        _reloj.Interval = TimeSpan.FromMinutes(1);
        _reloj.Tick += (_, _) => _vm.RefrescarDuraciones();
        _reloj.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _reloj?.Stop();
        Helpers.Textos.IdiomaCambiado -= AlCambiarIdioma;
    }

    void AlCambiarVm(object? sender, PropertyChangedEventArgs e)
    {
        // Lo que cambia el alto de la ventana
        if (e.PropertyName is nameof(DetalleEquipoViewModel.Compacto)
                           or nameof(DetalleEquipoViewModel.IncidentesExpandidos)
                           or nameof(DetalleEquipoViewModel.HoppersExpandidos))
            AjustarAltoVentana();
    }

    bool _ubicada;

    /// <summary>
    /// La ventana acompaña al contenido: se achica en modo compacto y crece al desplegar.
    /// La primera vez se abre centrada en la pantalla; después queda donde el usuario la deje.
    /// </summary>
    void AjustarAltoVentana()
    {
        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(30);   // deja que se apliquen los IsVisible
            if (Window is null) return;
#if WINDOWS
            double ancho = WidgetMonitor.Platforms.Windows.UbicacionVentana.AnchoContenido(Window, Window.Width);
#else
            double ancho = Window.Width;
#endif
            double alto = Math.Ceiling(Raiz.Measure(ancho, double.PositiveInfinity).Height);
#if WINDOWS
            if (!_ubicada)
            {
                // En cascada con los otros detalles abiertos, para que no queden uno encima del otro
                var otros = Application.Current?.Windows.Where(v => v != Window && v.Page is DetalleEquipoPage);
                WidgetMonitor.Platforms.Windows.UbicacionVentana.Centrar(Window, Window.Width, alto, otros);
                // Se arrastra desde el encabezado; el ícono del TOM (modo compacto) y la X siguen siendo botones
                WidgetMonitor.Platforms.Windows.VentanaWidget.DefinirZonaArrastre(Window, Encabezado, BotonCompacto, BotonCerrar);
                // El recuadro del TOM también arrastra: clic alterna el modo compacto, apretar y mover mueve la ventana
                WidgetMonitor.Platforms.Windows.VentanaWidget.ArrastrarTambienDesde(Window, BotonCompacto,
                    () => _vm.AlternarCompactoCommand.Execute(null));
                _ubicada = true;
            }
            else
                WidgetMonitor.Platforms.Windows.UbicacionVentana.CambiarAlto(Window, alto);
#else
            Window.Height = alto;
#endif
        });
    }

    void Cerrar_Tapped(object? sender, TappedEventArgs e)
    {
        WidgetMonitor.Services.GestorVentanas.Cerrar(Window);
    }
}
