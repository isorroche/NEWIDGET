using WidgetMonitor.Services;
using WidgetMonitor.ViewModels;

namespace WidgetMonitor.Views;

public partial class ConfiguracionPage : ContentPage
{
    readonly GestorVentanas _ventanas;

    public ConfiguracionPage(ConfiguracionViewModel vm, GestorVentanas ventanas)
    {
        InitializeComponent();
        _ventanas = ventanas;
        BindingContext = vm;
        vm.PropertyChanged += (_, e) =>
        {
            // EsWidget muestra u oculta el tiempo; con el idioma cambian los largos de los textos
            if (e.PropertyName is nameof(ConfiguracionViewModel.EsWidget) or "" or null) AjustarAlto();
            if (e.PropertyName is nameof(ConfiguracionViewModel.HastaCerrar) or nameof(ConfiguracionViewModel.Tema)) PintarMantener();
        };
        PintarMantener();
        // La primera medición puede quedar corta (los RadioButton toman su alto final después):
        // cuando el contenido ya tiene su tamaño real, la ventana se ajusta otra vez
        Contenido.SizeChanged += (_, _) => AjustarAlto();
#if WINDOWS
        Desplazable.HandlerChanged += (_, _) =>
        {
            if (Desplazable.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.ScrollViewer nativo
                && nativo.Content is Microsoft.UI.Xaml.FrameworkElement interior)
                interior.SizeChanged += (_, _) => AjustarAlto();
        };
#endif
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AjustarAlto();
        if (Application.Current is not null) Application.Current.RequestedThemeChanged += AlCambiarTema;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (Application.Current is not null) Application.Current.RequestedThemeChanged -= AlCambiarTema;
    }

    void AlCambiarTema(object? sender, AppThemeChangedEventArgs e) => PintarMantener();

    /// <summary>
    /// "Mantener en pantalla" con el mismo aspecto que los RadioButton de WinUI:
    /// marcado, círculo con el color de acento de Windows y punto en el centro; sin marcar, solo el aro.
    /// </summary>
    void PintarMantener()
    {
        if (BindingContext is not ConfiguracionViewModel vm) return;
        bool oscuro = Application.Current?.RequestedTheme == AppTheme.Dark;
        if (vm.HastaCerrar)
        {
            var acento = ColorAcento(oscuro);
            AroMantener.Fill = acento;
            AroMantener.Stroke = acento;
            PuntoMantener.Fill = oscuro ? Colors.Black : Colors.White;
            PuntoMantener.IsVisible = true;
        }
        else
        {
            AroMantener.Fill = oscuro ? Color.FromRgba(0, 0, 0, 0.10) : Color.FromRgba(0, 0, 0, 0.024);
            AroMantener.Stroke = oscuro ? Color.FromRgba(255, 255, 255, 0.545) : Color.FromRgba(0, 0, 0, 0.447);
            PuntoMantener.IsVisible = false;
        }
    }

    /// <summary>Color de acento de Windows, como lo usan los controles de WinUI en cada tema.</summary>
    static Color ColorAcento(bool oscuro)
    {
#if WINDOWS
        var c = new global::Windows.UI.ViewManagement.UISettings().GetColorValue(oscuro
            ? global::Windows.UI.ViewManagement.UIColorType.AccentLight2
            : global::Windows.UI.ViewManagement.UIColorType.AccentDark1);
        return Color.FromRgba(c.R, c.G, c.B, c.A);
#else
        return Color.FromArgb("#1D5FD1");
#endif
    }

    void AjustarAlto()
    {
        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(30);
            if (Window?.Handler is null) return;   // ya cerrada
            // Título + contenido completo (medido aparte: medir la raíz con el ScrollView se quedaba corto
            // y la versión del pie quedaba tapada)
#if WINDOWS
            double ancho = WidgetMonitor.Platforms.Windows.UbicacionVentana.AnchoContenido(Window, Window.Width) - Raiz.Padding.HorizontalThickness;
#else
            double ancho = Window.Width - Raiz.Padding.HorizontalThickness;
#endif
            double contenido = Contenido.Measure(ancho, double.PositiveInfinity).Height;
#if WINDOWS
            // Windows dibuja algunos controles (RadioButton) más altos de lo que MAUI mide: vale el alto
            // que pide el contenido nativo (no el que ocupa: se estira hasta llenar la ventana y no bajaría nunca)
            if (Desplazable.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.ScrollViewer { Content: Microsoft.UI.Xaml.FrameworkElement interior })
                contenido = Math.Max(contenido, interior.DesiredSize.Height);
#endif
            double alto = Math.Ceiling(Raiz.Padding.VerticalThickness
                + Titulo.Measure(ancho, double.PositiveInfinity).Height
                + Desplazable.Margin.VerticalThickness
                + contenido);
#if WINDOWS
            // Junto al reloj, como el semáforo desde el que se abre
            WidgetMonitor.Platforms.Windows.UbicacionVentana.AnclarAbajoDerecha(Window, Window.Width, alto);
            _ventanas.ReubicarNotificaciones();   // si hay notificaciones, se apilan encima
#else
            Window.Height = alto;
#endif
        });
    }

    // Clic en el texto: también marca o desmarca la casilla
    void HastaCerrar_Tapped(object? sender, TappedEventArgs e)
    {
        if (BindingContext is ConfiguracionViewModel vm) vm.HastaCerrar = !vm.HastaCerrar;
    }

    // Si se abrió desde el semáforo, se vuelve a él (sigue abierto)
    void Cerrar_Tapped(object? sender, TappedEventArgs e) => _ventanas.CerrarConfiguracion();
}
