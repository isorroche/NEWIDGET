namespace WidgetMonitor.Models;

public class Equipo
{
    public string Codigo { get; set; } = string.Empty;        // ej: "S1BBM385"
    public TipoObjeto Tipo { get; set; }
    public string Sucursal { get; set; } = string.Empty;      // ej: "131 - Sucursal San Martín"
    public string Direccion { get; set; } = string.Empty;
    public EstadoOperativo Estado { get; set; } = new();

    /// <summary>Ordenados por prioridad: el primero es el incidente principal.</summary>
    public List<Incidente> Incidentes { get; set; } = new();

    /// <summary>Solo ATM y TAS. Vacío si el usuario no tiene permiso para ver efectivo.</summary>
    public List<Hopper> Hoppers { get; set; } = new();

    public DateTime UltimaActualizacion { get; set; }
}
