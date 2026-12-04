using H.NotifyIcon;
using CommunityToolkit.Mvvm.Input;

namespace WidgetMonitor.Platforms.Windows;

/// <summary>
/// Ícono de la app junto al reloj de Windows.
/// Toma el color del peor estado entre todos los equipos monitoreados (ATM, TAS y demás TOM).
/// </summary>
public sealed class BandejaSistema : IDisposable
{
    readonly TaskbarIcon _icono;
    System.Drawing.Icon? _imagenActual;

    public BandejaSistema(Action alHacerClic)
    {
        _icono = new TaskbarIcon
        {
            ToolTipText = WidgetMonitor.Helpers.Textos.T("MonitoreoDeEquipos"),
            LeftClickCommand = new RelayCommand(alHacerClic),
            NoLeftClickDelay = true
        };
        // Crea el ícono aunque no esté dentro de un árbol visual de XAML
        _icono.ForceCreate(enablesEfficiencyMode: false);

        // Siempre visible junto al reloj, no escondido en la flechita "^" (solo la primera vez)
        _ = PromocionIconoBandeja.IntentarAsync();
    }

    /// <summary>Actualiza el color del logo y el resumen que aparece al pasar el mouse.</summary>
    public void Actualizar(Color colorPeorEstado, string resumen)
    {
        var nueva = GeneradorIconoBandeja.Crear(colorPeorEstado);
        _icono.UpdateIcon(nueva);
        _icono.ToolTipText = resumen;

        _imagenActual?.Dispose();   // libera el ícono anterior para no acumular memoria durante el día
        _imagenActual = nueva;
    }

    public void Dispose()
    {
        _icono.Dispose();
        _imagenActual?.Dispose();
    }
}
