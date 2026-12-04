using System.ComponentModel;

namespace WidgetMonitor.Helpers;

/// <summary>
/// Textos de la interfaz en español (por defecto) e inglés. El idioma se elige en Configuración
/// y cambia al instante en todas las ventanas abiertas.
/// - En XAML: <c>Text="{h:T Clave}"</c> (se actualiza solo al cambiar el idioma).
/// - En código: <c>Textos.T("Clave")</c> o <c>Textos.T("Clave", valor)</c> para los que llevan {0}.
///   Quien arma textos en código se suscribe a <see cref="IdiomaCambiado"/> para refrescarlos.
/// Lo que viene del servicio (nombres de los estados, incidentes, sucursales) no se traduce:
/// se configura en la herramienta principal.
/// </summary>
public sealed class Textos : INotifyPropertyChanged
{
    public static Textos Instancia { get; } = new();

    const string ClaveIdioma = "Idioma";
    public const string Espanol = "es";
    public const string Ingles = "en";

    public event PropertyChangedEventHandler? PropertyChanged;

    static readonly Microsoft.Maui.WeakEventManager _eventos = new();

    /// <summary>Se avisa después de cambiar el idioma (suscripción débil: no retiene a quien escucha).</summary>
    public static event EventHandler IdiomaCambiado
    {
        add => _eventos.AddEventHandler(value);
        remove => _eventos.RemoveEventHandler(value);
    }

    /// <summary>"es" o "en". Se guarda en las preferencias del usuario.</summary>
    public static string Idioma
    {
        get => Preferences.Get(ClaveIdioma, Espanol) == Ingles ? Ingles : Espanol;
        set
        {
            if (value == Idioma) return;
            Preferences.Set(ClaveIdioma, value);
            Instancia.PropertyChanged?.Invoke(Instancia, new PropertyChangedEventArgs(null));   // todos los {h:T}
            _eventos.HandleEvent(Instancia, EventArgs.Empty, nameof(IdiomaCambiado));
        }
    }

    public string this[string clave] => T(clave);

    public static string T(string clave)
    {
        var tabla = Idioma == Ingles ? En : Es;
        return tabla.TryGetValue(clave, out var texto) ? texto
             : Es.TryGetValue(clave, out var enEspanol) ? enEspanol
             : clave;
    }

    public static string T(string clave, params object[] valores) => string.Format(T(clave), valores);

    static readonly Dictionary<string, string> Es = new()
    {
        // Ventanas
        ["MonitoreoDeEquipos"] = "Monitoreo de equipos",
        ["Equipos"] = "Equipos",
        ["DetalleDelEquipo"] = "Detalle del equipo",
        ["Configuracion"] = "Configuración",
        ["Cerrar"] = "Cerrar",

        // Semáforo y lista
        ["EquiposEnTotal"] = "{0} equipos en total",
        ["UltimaActualizacion"] = "Última actualización {0}",
        ["UnEquipo"] = "1 equipo",
        ["NEquipos"] = "{0} equipos",
        ["CerrarLista"] = "Cerrar lista",
        ["VerDetalle"] = "Ver detalle",
        ["VerDetalleDe"] = "Ver detalle de {0}",
        ["SinIncidentes"] = "Sin incidentes",
        ["TotalDeEquipos"] = "Total de equipos: {0}",

        // Notificación
        ["NuevoIncidente"] = "Nuevo incidente",
        ["NuevoIncidenteAhora"] = "Nuevo incidente · ahora",
        ["NuevoIncidenteHace"] = "Nuevo incidente · hace {0}",
        ["CerrarNotificacion"] = "Cerrar notificación",

        // Detalle
        ["Minimizar"] = "Minimizar",
        ["MostrarDetalleCompleto"] = "Mostrar detalle completo",
        ["IncidentePrincipal"] = "Incidente principal",
        ["SinIncidentesAbiertos"] = "Sin incidentes abiertos",
        ["OcultarIncidentes"] = "Ocultar incidentes",
        ["VerUnIncidente"] = "Ver 1 incidente más",          // "más": se suman al principal, que ya se ve
        ["VerNIncidentes"] = "Ver {0} incidentes más",
        ["Inicio"] = "Inicio {0}",
        ["AgregarDescargo"] = "Agregar descargo",
        ["DescargoDelIncidente"] = "Descargo del incidente",
        ["EscribirDescargo"] = "Escribir descargo…",
        ["Cancelar"] = "Cancelar",
        ["Enviar"] = "Enviar",
        ["EfectivoRemanente"] = "Efectivo remanente",
        ["Carga"] = "Inicial {0}",   // como en la app de la empresa
        ["Dispensado"] = "Dispensado {0}",
        ["Total"] = "Total {0}",
        ["RemanenteSobreTotal"] = "Remanente sobre total cargado: {0} ({1} de {2})",
        ["VerDetallePorHopper"] = "Ver detalle por hopper",
        ["OcultarDetalle"] = "Ocultar detalle",
        ["RemanenteDeInicial"] = " · {0} de {1}",
        ["Actualizar"] = "Actualizar",

        // Configuración
        ["CerrarConfiguracion"] = "Cerrar configuración",
        ["Notificaciones"] = "Notificaciones",
        ["TipoNotificacion"] = "Tipo de notificación",
        ["DeWidget"] = "De Widget",
        ["DeWidgetDescripcion"] = "Propia del Widget. Se ve aunque Windows esté en \"No molestar\".",
        ["DeWindows"] = "De Windows",
        ["DeWindowsDescripcion"] = "Estilo de Windows. Queda en el centro de notificaciones.",
        ["TiempoEnPantalla"] = "Tiempo en pantalla",
        ["SinLimite"] = "Sin límite",
        ["MantenerEnPantalla"] = "Mantener en pantalla",
        ["MantenerDescripcion"] = "La notificación permanece visible hasta que el usuario la abra o la descarte.",
        ["Apariencia"] = "Apariencia",
        ["Tema"] = "Tema",
        ["Claro"] = "Claro",
        ["Oscuro"] = "Oscuro",
        ["SegunWindows"] = "Según Windows",
        ["Idioma"] = "Idioma",
        ["Version"] = "Versión {0}",
    };

    static readonly Dictionary<string, string> En = new()
    {
        ["MonitoreoDeEquipos"] = "Device monitor",
        ["Equipos"] = "Devices",
        ["DetalleDelEquipo"] = "Device details",
        ["Configuracion"] = "Settings",
        ["Cerrar"] = "Close",

        ["EquiposEnTotal"] = "{0} devices in total",
        ["UltimaActualizacion"] = "Last updated {0}",
        ["UnEquipo"] = "1 device",
        ["NEquipos"] = "{0} devices",
        ["CerrarLista"] = "Close list",
        ["VerDetalle"] = "View details",
        ["VerDetalleDe"] = "View details of {0}",
        ["SinIncidentes"] = "No incidents",
        ["TotalDeEquipos"] = "Total devices: {0}",

        ["NuevoIncidente"] = "New incident",
        ["NuevoIncidenteAhora"] = "New incident · now",
        ["NuevoIncidenteHace"] = "New incident · {0} ago",
        ["CerrarNotificacion"] = "Close notification",

        ["Minimizar"] = "Minimize",
        ["MostrarDetalleCompleto"] = "Show full details",
        ["IncidentePrincipal"] = "Main incident",
        ["SinIncidentesAbiertos"] = "No open incidents",
        ["OcultarIncidentes"] = "Hide incidents",
        ["VerUnIncidente"] = "View 1 more incident",
        ["VerNIncidentes"] = "View {0} more incidents",
        ["Inicio"] = "Started {0}",
        ["AgregarDescargo"] = "Add explanation",
        ["DescargoDelIncidente"] = "Incident explanation",
        ["EscribirDescargo"] = "Write an explanation…",
        ["Cancelar"] = "Cancel",
        ["Enviar"] = "Send",
        ["EfectivoRemanente"] = "Remaining cash",
        ["Carga"] = "Initial {0}",
        ["Dispensado"] = "Dispensed {0}",
        ["Total"] = "Total {0}",
        ["RemanenteSobreTotal"] = "Remaining of total loaded: {0} ({1} of {2})",
        ["VerDetallePorHopper"] = "View details by hopper",
        ["OcultarDetalle"] = "Hide details",
        ["RemanenteDeInicial"] = " · {0} of {1}",
        ["Actualizar"] = "Refresh",

        ["CerrarConfiguracion"] = "Close settings",
        ["Notificaciones"] = "Notifications",
        ["TipoNotificacion"] = "Notification type",
        ["DeWidget"] = "Widget",
        ["DeWidgetDescripcion"] = "The widget's own. Shows even when Windows is on \"Do not disturb\".",
        ["DeWindows"] = "Windows",
        ["DeWindowsDescripcion"] = "Windows style. Stays in the notification center.",
        ["TiempoEnPantalla"] = "Time on screen",
        ["SinLimite"] = "No limit",
        ["MantenerEnPantalla"] = "Keep on screen",
        ["MantenerDescripcion"] = "The notification stays visible until the user opens or dismisses it.",
        ["Apariencia"] = "Appearance",
        ["Tema"] = "Theme",
        ["Claro"] = "Light",
        ["Oscuro"] = "Dark",
        ["SegunWindows"] = "System default",   // corto: comparte la fila con el idioma
        ["Idioma"] = "Language",
        ["Version"] = "Version {0}",
    };
}

/// <summary>
/// <c>{h:T Clave}</c> en XAML: el texto de la clave en el idioma elegido, y cambia solo si el usuario cambia el idioma.
/// </summary>
[ContentProperty(nameof(Clave))]
public sealed class TExtension : IMarkupExtension<BindingBase>
{
    public string Clave { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
        => new Binding($"[{Clave}]", BindingMode.OneWay, source: Textos.Instancia);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
