namespace WidgetMonitor.Models;

public class Incidente
{
    public string Id { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;   // ej: "Sin comunicaciones"
    public DateTime Inicio { get; set; }
    public EstadoOperativo Estado { get; set; } = new();       // color del incidente = color de su estado operativo
}
