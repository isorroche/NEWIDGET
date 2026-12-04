using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using WidgetMonitor.Services;
using WidgetMonitor.ViewModels;
using WidgetMonitor.Views;

namespace WidgetMonitor;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.ConfigureLifecycleEvents(eventos =>
        {
#if WINDOWS
            // Todas las ventanas estilo widget: sin barra de título, Acrylic, siempre visibles
            eventos.AddWindows(w => w.OnWindowCreated(ventana =>
                WidgetMonitor.Platforms.Windows.VentanaWidget.Configurar(ventana)));
#endif
        });

        // Servicio: reemplazar MonitorServiceDemo por la implementación real cuando esté lista
        builder.Services.AddSingleton<IMonitorService, MonitorServiceDemo>();
        builder.Services.AddSingleton<GestorVentanas>();

        // Notificaciones
        builder.Services.AddSingleton<NotificadorWidget>();
        builder.Services.AddSingleton<INotificador, NotificadorSegunPreferencia>();

        // Pantallas
        builder.Services.AddSingleton<SemaforoViewModel>();
        builder.Services.AddSingleton<SemaforoPage>();
        builder.Services.AddTransient<ListaEquiposPage>();   // panel aparte, comparte el ViewModel del semáforo
        builder.Services.AddTransient<DetalleEquipoViewModel>();
        builder.Services.AddTransient<DetalleEquipoPage>();
        builder.Services.AddTransient<ConfiguracionViewModel>();
        builder.Services.AddTransient<ConfiguracionPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
