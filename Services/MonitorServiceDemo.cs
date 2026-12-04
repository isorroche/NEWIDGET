using WidgetMonitor.Models;

namespace WidgetMonitor.Services;

public class MonitorServiceDemo : IMonitorService
{
    static readonly EstadoOperativo NoOperativo = new() { Nombre = "No operativo", ColorHex = "#D92D20", Prioridad = 1 };
    static readonly EstadoOperativo Parcial = new() { Nombre = "Parcialmente operativo", ColorHex = "#E0900B", Prioridad = 2 };
    static readonly EstadoOperativo Operativo = new() { Nombre = "Operativo", ColorHex = "#12935B", Prioridad = 3 };

    readonly List<Equipo> _equipos;

    public MonitorServiceDemo()
    {
        _equipos = CrearEquipos();

        // Demo: 15 segundos después de iniciar llegan tres incidentes nuevos, cada 5 segundos,
        // para ver la notificación y cómo se apilan.
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(15));
            var conIncidente = _equipos.Where(e => e.Incidentes.Count > 0).ToList();
            var equipos = new[] { conIncidente.First(e => e.Codigo == "S1ABM002") }
                .Concat(conIncidente.Where(e => e.Codigo != "S1ABM002").Take(2));
            foreach (var equipo in equipos)
            {
                var incidente = equipo.Incidentes.First();
                MainThread.BeginInvokeOnMainThread(() =>
                    IncidenteNuevo?.Invoke(this, new IncidenteNuevoEventArgs { Equipo = equipo, Incidente = incidente }));
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        });
    }

    public ConfiguracionGeneral Configuracion { get; } = new();

    public event EventHandler<IncidenteNuevoEventArgs>? IncidenteNuevo;
    public event EventHandler? EstadosActualizados;

    public Task<IReadOnlyList<EstadoOperativo>> ObtenerEstadosAsync()
        => Task.FromResult<IReadOnlyList<EstadoOperativo>>(new[] { NoOperativo, Parcial, Operativo });

    public Task<Equipo?> ObtenerEquipoAsync(string codigo)
        => Task.FromResult(_equipos.FirstOrDefault(e => e.Codigo == codigo));

    public Task<IReadOnlyList<Equipo>> ObtenerEquiposAsync()
        => Task.FromResult<IReadOnlyList<Equipo>>(_equipos);

    public Task EnviarDescargoAsync(string incidenteId, string texto)
    {
        System.Diagnostics.Debug.WriteLine($"[Demo] Descargo enviado para {incidenteId}: {texto}");
        return Task.CompletedTask;
    }

    /// <summary>Para pruebas: fuerza el recálculo de bandeja y semáforo.</summary>
    public void SimularCambioDeEstados() => EstadosActualizados?.Invoke(this, EventArgs.Empty);

    static List<Equipo> CrearEquipos()
    {
        var ahora = DateTime.Now;
        DateTime Hace(int minutos) => ahora.AddMinutes(-minutos);

        Equipo Simple(string codigo, TipoObjeto tipo, string sucursal, string direccion) => new()
        {
            Codigo = codigo, Tipo = tipo, Sucursal = sucursal, Direccion = direccion,
            Estado = Operativo, UltimaActualizacion = ahora
        };

        return new List<Equipo>
        {
            new()
            {
                Codigo = "S1BBM385", Tipo = TipoObjeto.Atm,
                Sucursal = "131 - Sucursal San Martín", Direccion = "San Martín 785",
                Estado = NoOperativo, UltimaActualizacion = ahora,
                Incidentes =
                {
                    new() { Id = "INC-1", Descripcion = "Sin comunicaciones", Inicio = Hace(2 * 1440 + 5 * 60 + 18), Estado = NoOperativo },
                    new() { Id = "INC-2", Descripcion = "Lectora de tarjetas con error", Inicio = Hace(4 * 60 + 7), Estado = Parcial },
                    new() { Id = "INC-3", Descripcion = "Impresora de recibos sin papel", Inicio = Hace(35), Estado = Parcial }
                },
                Hoppers =
                {
                    new() { Letra = "A", Denominacion = 1000, Inicial = 2000, Remanente = 1500 },
                    new() { Letra = "B", Denominacion = 2000, Inicial = 2000, Remanente = 1200 },
                    new() { Letra = "C", Denominacion = 10000, Inicial = 2000, Remanente = 800 },
                    new() { Letra = "D", Denominacion = 20000, Inicial = 2000, Remanente = 400 }
                }
            },
            new()
            {
                Codigo = "S1ABM002", Tipo = TipoObjeto.Atm,
                Sucursal = "001 - Casa Central", Direccion = "Andrés Lamas 2000",
                Estado = NoOperativo, UltimaActualizacion = ahora,
                Incidentes = { new() { Id = "INC-4", Descripcion = "Falla de comunicación con el host autorizador por tiempo de espera agotado", Inicio = Hace(6 * 60 + 40), Estado = NoOperativo } },
                Hoppers =
                {
                    new() { Letra = "A", Denominacion = 1000, Inicial = 2000, Remanente = 900 },
                    new() { Letra = "B", Denominacion = 2000, Inicial = 2000, Remanente = 1100 },
                    new() { Letra = "C", Denominacion = 10000, Inicial = 2000, Remanente = 1300 },
                    new() { Letra = "D", Denominacion = 20000, Inicial = 2000, Remanente = 1700 }
                }
            },
            new()
            {
                Codigo = "T1BBT210", Tipo = TipoObjeto.Tas,
                Sucursal = "045 - Sucursal Palermo", Direccion = "Santa Fe 3200",
                Estado = Parcial, UltimaActualizacion = ahora,
                Incidentes = { new() { Id = "INC-5", Descripcion = "Lectora de tarjetas con error", Inicio = Hace(4 * 60 + 7), Estado = Parcial } }
            },
            Simple("S1ABM011", TipoObjeto.Atm, "001 - Casa Central", "Andrés Lamas 2000"),
            Simple("T1BBT120", TipoObjeto.Tas, "052 - Sucursal Belgrano", "Cabildo 1800"),
            Simple("GE-001", TipoObjeto.GrupoElectrogeno, "001 - Casa Central", "Andrés Lamas 2000"),
            Simple("UPS-078", TipoObjeto.Ups, "078 - Sucursal Caballito", "Rivadavia 5100"),
            Simple("PS-112", TipoObjeto.PanelSolar, "112 - Sucursal Quilmes", "Rivadavia 300"),
            // Más operativos, para ver la lista con desplazamiento (más equipos de los que entran)
            Simple("S1ABM014", TipoObjeto.Atm, "001 - Casa Central", "Andrés Lamas 2000"),
            Simple("S1BBM390", TipoObjeto.Atm, "131 - Sucursal San Martín", "San Martín 785"),
            Simple("S1BBM402", TipoObjeto.Atm, "045 - Sucursal Palermo", "Santa Fe 3200"),
            Simple("T1BBT215", TipoObjeto.Tas, "045 - Sucursal Palermo", "Santa Fe 3200"),
            Simple("S1BBM417", TipoObjeto.Atm, "052 - Sucursal Belgrano", "Cabildo 1800"),
            Simple("UPS-052", TipoObjeto.Ups, "052 - Sucursal Belgrano", "Cabildo 1800"),
            Simple("S1BBM433", TipoObjeto.Atm, "078 - Sucursal Caballito", "Rivadavia 5100"),
            Simple("GE-045", TipoObjeto.GrupoElectrogeno, "045 - Sucursal Palermo", "Santa Fe 3200"),
            Simple("S1BBM448", TipoObjeto.Atm, "112 - Sucursal Quilmes", "Rivadavia 300"),
            Simple("T1BBT230", TipoObjeto.Tas, "131 - Sucursal San Martín", "San Martín 785")
        };
    }
}
