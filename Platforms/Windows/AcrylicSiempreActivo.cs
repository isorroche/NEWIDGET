using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace WidgetMonitor.Platforms.Windows;

/// <summary>
/// Fondo Acrylic que se ve igual con o sin foco.
/// El DesktopAcrylicBackdrop estándar cambia a un color sólido más claro cuando la ventana no está activa,
/// y las ventanas del widget se abren desde la bandeja muchas veces sin foco: el semáforo se veía
/// más claro al abrir y transparente recién después del primer clic.
/// Acá la configuración queda siempre "activa" y solo sigue el tema (claro/oscuro) de la app.
/// </summary>
sealed class AcrylicSiempreActivo : SystemBackdrop
{
    DesktopAcrylicController? _controlador;
    SystemBackdropConfiguration? _configuracion;
    FrameworkElement? _raiz;

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop destino, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(destino, xamlRoot);

        _configuracion = new SystemBackdropConfiguration { IsInputActive = true };
        _raiz = xamlRoot.Content as FrameworkElement;
        if (_raiz is not null) _raiz.ActualThemeChanged += AlCambiarTema;
        // El tema elegido en Configuración cambia el de la app; WinUI no siempre avisa a la ventana
        if (Microsoft.Maui.Controls.Application.Current is { } app) app.RequestedThemeChanged += AlCambiarTemaApp;
        AplicarTema();

        _controlador = new DesktopAcrylicController();
        _controlador.AddSystemBackdropTarget(destino);
        _controlador.SetSystemBackdropConfiguration(_configuracion);
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop destino)
    {
        base.OnTargetDisconnected(destino);

        if (_raiz is not null) _raiz.ActualThemeChanged -= AlCambiarTema;
        if (Microsoft.Maui.Controls.Application.Current is { } app) app.RequestedThemeChanged -= AlCambiarTemaApp;
        _raiz = null;

        _controlador?.RemoveSystemBackdropTarget(destino);
        _controlador?.Dispose();
        _controlador = null;
        _configuracion = null;
    }

    /// <summary>
    /// WinUI avisa acá cuando cambia la configuración por defecto (por ejemplo, el tema). No se llama a la base:
    /// la configuración es propia (siempre activa) y la implementación base falla con "argumento inválido"
    /// cuando hay varias ventanas abiertas, lo que cerraba la app al pasar a tema oscuro.
    /// </summary>
    protected override void OnDefaultSystemBackdropConfigurationChanged(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
        => AplicarTema();

    void AlCambiarTema(FrameworkElement sender, object args) => AplicarTema();

    void AlCambiarTemaApp(object? sender, Microsoft.Maui.Controls.AppThemeChangedEventArgs e) => AplicarTema();

    /// <summary>
    /// El tema sale de la app (Claro, Oscuro o Según Windows), no de la ventana: una ventana recién creada
    /// todavía tiene el tema claro por defecto, y el Acrylic arrancaba claro y se oscurecía en ~200 ms
    /// (un pantallazo claro al abrir en tema oscuro).
    /// </summary>
    void AplicarTema()
    {
        if (_configuracion is null) return;
        var tema = Microsoft.Maui.Controls.Application.Current?.RequestedTheme switch
        {
            Microsoft.Maui.ApplicationModel.AppTheme.Dark => ElementTheme.Dark,
            Microsoft.Maui.ApplicationModel.AppTheme.Light => ElementTheme.Light,
            _ => _raiz?.ActualTheme ?? ElementTheme.Default
        };
        _configuracion.Theme = tema switch
        {
            ElementTheme.Dark => SystemBackdropTheme.Dark,
            ElementTheme.Light => SystemBackdropTheme.Light,
            _ => SystemBackdropTheme.Default
        };
    }
}
