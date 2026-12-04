using WidgetMonitor.Helpers;
using WidgetMonitor.Models;

namespace WidgetMonitor.ViewModels;

public class HopperItemViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    /// <summary>Al cambiar el idioma.</summary>
    public void RefrescarTextos() => OnPropertyChanged(string.Empty);

    public Hopper Modelo { get; }
    readonly double _umbral;

    public HopperItemViewModel(Hopper hopper, double umbralBajo)
    {
        Modelo = hopper;
        _umbral = umbralBajo;
    }

    public string Letra => Modelo.Letra;
    public string Denominacion => Formatos.Moneda(Modelo.Denominacion);
    public string RemanenteDeInicial => Textos.T("RemanenteDeInicial", Formatos.Numero(Modelo.Remanente), Formatos.Numero(Modelo.Inicial));
    public string PorcentajeTexto => $"{Math.Round(Modelo.Porcentaje * 100)}%";
    public double Porcentaje => Modelo.Porcentaje;
    public string Importe => Formatos.Moneda(Modelo.ImporteRemanente);
    public string Carga => Textos.T("Carga", Formatos.Moneda(Modelo.ImporteInicial));
    public string Dispensado => Textos.T("Dispensado", Formatos.Moneda(Modelo.ImporteDispensado));
    public Color ColorBarra => Modelo.Porcentaje < _umbral ? Color.FromArgb("#E0900B") : Color.FromArgb("#2F6FE4");
}
