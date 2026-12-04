namespace WidgetMonitor.Models;

/// <summary>
/// Grupo de estado operativo tal como lo envía el servicio.
/// El color es configurable desde la herramienta principal, por eso viaja como hexadecimal.
/// </summary>
public class EstadoOperativo
{
    public string Nombre { get; set; } = string.Empty;   // ej: "No operativo"
    public string ColorHex { get; set; } = "#888888";    // ej: "#D92D20"
    public int Prioridad { get; set; }                   // menor = más grave (para el ícono de la bandeja)

    public Color Color => Color.FromArgb(ColorHex);
}
