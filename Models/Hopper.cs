namespace WidgetMonitor.Models;

public class Hopper
{
    public string Letra { get; set; } = string.Empty;
    public decimal Denominacion { get; set; }
    public int Inicial { get; set; }
    public int Remanente { get; set; }

    public int Dispensado => Inicial - Remanente;
    public decimal ImporteRemanente => Remanente * Denominacion;
    public decimal ImporteDispensado => Dispensado * Denominacion;
    public decimal ImporteInicial => Inicial * Denominacion;
    public double Porcentaje => Inicial == 0 ? 0 : (double)Remanente / Inicial;
}
