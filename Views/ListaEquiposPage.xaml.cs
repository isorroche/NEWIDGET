using WidgetMonitor.ViewModels;
#if WINDOWS
using WidgetMonitor.Platforms.Windows;
#endif

namespace WidgetMonitor.Views;

public partial class ListaEquiposPage : ContentPage
{
    public const double AnchoLista = 400;
    const double Separacion = 12;   // espacio libre entre la lista y el semáforo

    public ListaEquiposPage(SemaforoViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    /// <summary>
    /// A la izquierda del semáforo y alineada abajo con él (los dos se anclan al mismo margen inferior).
    /// El alto se ajusta a la cantidad de equipos, con un máximo; más allá aparece el desplazamiento.
    /// </summary>
    public void Reubicar()
    {
        Dispatcher.Dispatch(async () =>
        {
            await Task.Delay(30);   // deja que la lista termine de llenarse
            if (Window is null) return;
#if WINDOWS
            double alto = Math.Ceiling(Raiz.Measure(UbicacionVentana.AnchoContenido(Window, AnchoLista), double.PositiveInfinity).Height);
#else
            double alto = Math.Ceiling(Raiz.Measure(AnchoLista, double.PositiveInfinity).Height);
#endif
#if WINDOWS
            UbicacionVentana.AnclarAbajoDerecha(Window, AnchoLista, alto,
                separacionDerecha: SemaforoPage.AnchoVentana + Separacion);
#endif
            // Al abrir o cambiar de estado, la lista arranca desde el primer equipo
            // (si no, la ventana conserva el desplazamiento anterior o el del primer armado)
            await Desplazable.ScrollToAsync(0, 0, false);
        });
    }
}
