using WidgetMonitor.Models;

namespace WidgetMonitor.Services;

/// <summary>
/// Contrato con el servicio de monitoreo. La implementación real se conecta al backend de NetController;
/// <see cref="MonitorServiceDemo"/> devuelve datos de ejemplo para probar las pantallas.
/// </summary>
public interface IMonitorService
{
    Task<Equipo?> ObtenerEquipoAsync(string codigo);

    Task<IReadOnlyList<Equipo>> ObtenerEquiposAsync();

    /// <summary>Grupos de estado operativo con sus colores configurados, ordenados por prioridad (más grave primero).</summary>
    Task<IReadOnlyList<EstadoOperativo>> ObtenerEstadosAsync();

    /// <summary>Envía el descargo de un incidente. Solo se usa si <see cref="ConfiguracionGeneral.PermiteDescargo"/> está activo.</summary>
    Task EnviarDescargoAsync(string incidenteId, string texto);

    ConfiguracionGeneral Configuracion { get; }

    /// <summary>Llega un incidente nuevo: se muestra la notificación y se recalcula el ícono de la bandeja.</summary>
    event EventHandler<IncidenteNuevoEventArgs>? IncidenteNuevo;

    /// <summary>Cambió el estado de algún equipo: se recalcula el ícono de la bandeja y el semáforo.</summary>
    event EventHandler? EstadosActualizados;
}

public class IncidenteNuevoEventArgs : EventArgs
{
    public required Equipo Equipo { get; init; }
    public required Incidente Incidente { get; init; }
}

/// <summary>Parámetros generales (los define el administrador, no el usuario).</summary>
public class ConfiguracionGeneral
{
    public bool PermiteDescargo { get; set; } = true;
    public bool PermisoEfectivo { get; set; } = true;
    public bool SonidoActivo { get; set; } = true;
    public double UmbralEfectivoBajo { get; set; } = 0.25;   // por debajo, la barra se pinta en ámbar
}
