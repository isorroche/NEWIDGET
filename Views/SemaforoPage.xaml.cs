using System.ComponentModel;
using WidgetMonitor.Services;
using WidgetMonitor.ViewModels;
#if WINDOWS
using WidgetMonitor.Platforms.Windows;
#endif

namespace WidgetMonitor.Views;

public partial class SemaforoPage : ContentPage
{
    /// <summary>Ancho del panel del semáforo: 296 de contenido + 16 de margen a cada lado.</summary>
    public const double AnchoVentana = 328;

    readonly SemaforoViewModel _vm;
    readonly GestorVentanas _ventanas;

    public SemaforoPage(SemaforoViewModel vm, GestorVentanas ventanas)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
        _ventanas = ventanas;
        _vm.PropertyChanged += AlCambiarVm;
    }

    /// <summary>Se llama cada vez que se abre desde la bandeja o cambian los estados.</summary>
    public async void Refrescar()
    {
        await _vm.CargarAsync();
        Reubicar();
        _ventanas.ActualizarLista();
    }

    void AlCambiarVm(object? sender, PropertyChangedEventArgs e)
    {
        // Abrir, cambiar o cerrar la lista: el panel de la lista se muestra, se reacomoda o se oculta
        if (e.PropertyName == nameof(SemaforoViewModel.CantidadLista) || e.PropertyName == nameof(SemaforoViewModel.ListaAbierta))
            _ventanas.ActualizarLista();
    }

    /// <summary>Anclado abajo a la derecha, junto al reloj; el alto se ajusta a la cantidad de estados.</summary>
    void Reubicar()
    {
        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(30);
            if (Window is null) return;
#if WINDOWS
            double alto = Math.Ceiling(Raiz.Measure(UbicacionVentana.AnchoContenido(Window, AnchoVentana), double.PositiveInfinity).Height);
#else
            double alto = Math.Ceiling(Raiz.Measure(AnchoVentana, double.PositiveInfinity).Height);
#endif
#if WINDOWS
            UbicacionVentana.AnclarAbajoDerecha(Window, AnchoVentana, alto);
#endif
            _ventanas.ReubicarNotificaciones();   // si hay notificaciones, se apilan encima del semáforo
        });
    }
}
