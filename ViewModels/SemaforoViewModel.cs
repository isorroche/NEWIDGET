using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WidgetMonitor.Helpers;
using WidgetMonitor.Models;
using WidgetMonitor.Services;

namespace WidgetMonitor.ViewModels;

public partial class SemaforoViewModel : ObservableObject
{
    readonly IMonitorService _servicio;
    readonly GestorVentanas _ventanas;
    IReadOnlyList<Equipo> _equipos = Array.Empty<Equipo>();

    public SemaforoViewModel(IMonitorService servicio, GestorVentanas ventanas)
    {
        _servicio = servicio;
        _ventanas = ventanas;
        Textos.IdiomaCambiado += AlCambiarIdioma;
        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += (_, _) => AlCambiarTema();
    }

    /// <summary>Los tonos suaves se calculan según el tema: al cambiarlo se recalculan.</summary>
    void AlCambiarTema()
    {
        OnPropertyChanged(nameof(TinteLista));
        OnPropertyChanged(nameof(FrenteLista));
        foreach (var l in Luces) l.RefrescarTema();
        LlenarLista();   // las filas calculan su tono al crearse
    }

    DateTime _ultimaActualizacion;

    void ArmarTextos()
    {
        TextoTotal = Textos.T("EquiposEnTotal", _equipos.Count);
        TextoActualizacion = Textos.T("UltimaActualizacion", _ultimaActualizacion.ToString("HH:mm"));
    }

    void AlCambiarIdioma(object? sender, EventArgs e)
    {
        ArmarTextos();
        LlenarLista();   // las filas arman sus textos al crearse
    }

    public ObservableCollection<LuzViewModel> Luces { get; } = new();
    public ObservableCollection<EquipoFilaViewModel> Equipos { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ListaAbierta), nameof(TituloLista), nameof(CantidadLista), nameof(ColorLista), nameof(TinteLista), nameof(FrenteLista))]
    public partial EstadoOperativo? EstadoSeleccionado { get; set; }

    public bool ListaAbierta => EstadoSeleccionado is not null;
    public string TituloLista => EstadoSeleccionado?.Nombre ?? string.Empty;
    public string CantidadLista => Equipos.Count == 1 ? Textos.T("UnEquipo") : Textos.T("NEquipos", Equipos.Count);
    public Color ColorLista => EstadoSeleccionado?.Color ?? Colors.Transparent;
    public Color TinteLista => EstadoSeleccionado is null ? Colors.Transparent : ColorHelper.Tinte(EstadoSeleccionado.Color, EsOscuro);
    public Color FrenteLista => EstadoSeleccionado is null ? Colors.Black : ColorHelper.FrenteSobreTinte(EstadoSeleccionado.Color, EsOscuro);

    [ObservableProperty] public partial string TextoTotal { get; set; } = string.Empty;
    [ObservableProperty] public partial string TextoActualizacion { get; set; } = string.Empty;

    static bool EsOscuro => Application.Current?.RequestedTheme == AppTheme.Dark;

    public async Task CargarAsync()
    {
        var estados = await _servicio.ObtenerEstadosAsync();
        _equipos = await _servicio.ObtenerEquiposAsync();

        Luces.Clear();
        foreach (var estado in estados.OrderBy(e => e.Prioridad))
        {
            int cantidad = _equipos.Count(e => e.Estado.Nombre == estado.Nombre);
            Luces.Add(new LuzViewModel(estado, cantidad, SeleccionarCommand));
        }

        _ultimaActualizacion = DateTime.Now;
        ArmarTextos();

        // Si la lista estaba abierta, se refresca con los datos nuevos
        if (EstadoSeleccionado is not null)
        {
            EstadoSeleccionado = estados.FirstOrDefault(e => e.Nombre == EstadoSeleccionado.Nombre);
            LlenarLista();
        }
        MarcarSeleccion();
    }

    /// <summary>Clic en una luz: abre su lista a la izquierda; clic en la misma luz la cierra.</summary>
    [RelayCommand]
    void Seleccionar(EstadoOperativo estado)
    {
        EstadoSeleccionado = EstadoSeleccionado?.Nombre == estado.Nombre ? null : estado;
        LlenarLista();
        MarcarSeleccion();
    }

    [RelayCommand]
    void CerrarLista()
    {        EstadoSeleccionado = null;
        LlenarLista();
        MarcarSeleccion();
    }

    [RelayCommand] void AbrirDetalle(string codigo) => _ventanas.AbrirDetalle(codigo);

    [RelayCommand] void AbrirConfiguracion() => _ventanas.AbrirConfiguracion();

    void LlenarLista()
    {
        Equipos.Clear();
        if (EstadoSeleccionado is null) return;
        foreach (var e in _equipos.Where(e => e.Estado.Nombre == EstadoSeleccionado.Nombre))
            Equipos.Add(new EquipoFilaViewModel(e, EsOscuro, AbrirDetalleCommand));
        OnPropertyChanged(nameof(CantidadLista));
    }

    void MarcarSeleccion()
    {
        foreach (var l in Luces) l.Seleccionada = l.Estado.Nombre == EstadoSeleccionado?.Nombre;
    }
}

/// <summary>Una luz del semáforo: color del estado, cantidad de equipos y si está seleccionada.</summary>
public partial class LuzViewModel : ObservableObject
{
    public LuzViewModel(EstadoOperativo estado, int cantidad, IRelayCommand<EstadoOperativo> seleccionar)
    {
        Estado = estado;
        Cantidad = cantidad;
        SeleccionarCommand = seleccionar;
    }

    public EstadoOperativo Estado { get; }
    public int Cantidad { get; }
    public IRelayCommand<EstadoOperativo> SeleccionarCommand { get; }

    public string Nombre => Estado.Nombre;
    public bool Encendida => Cantidad > 0;
    public bool Apagada => Cantidad == 0;

    /// <summary>Con 0 equipos la luz se ve apagada (borde punteado).</summary>
    public Color ColorLuz => Encendida ? Estado.Color : Colors.Transparent;

    /// <summary>Número blanco u oscuro según la luminosidad del color configurado.</summary>
    public Color ColorNumero => Encendida ? ColorHelper.TextoSobre(Estado.Color) : Color.FromArgb("#5B6470");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ColorResaltado))]
    public partial bool Seleccionada { get; set; }

    /// <summary>Franja que "nace" de la luz cuando está seleccionada.</summary>
    public void RefrescarTema() => OnPropertyChanged(nameof(ColorResaltado));

    public Color ColorResaltado => Seleccionada
        ? ColorHelper.Tinte(Estado.Color, Application.Current?.RequestedTheme == AppTheme.Dark)
        : Colors.Transparent;
}

/// <summary>Fila de la lista de equipos de un estado.</summary>
public class EquipoFilaViewModel
{
    public EquipoFilaViewModel(Equipo equipo, bool oscuro, IRelayCommand<string> abrirDetalle)
    {
        Equipo = equipo;
        Tinte = ColorHelper.Tinte(equipo.Estado.Color, oscuro);
        Frente = ColorHelper.FrenteSobreTinte(equipo.Estado.Color, oscuro);
        AbrirDetalleCommand = abrirDetalle;
    }

    public Equipo Equipo { get; }
    public IRelayCommand<string> AbrirDetalleCommand { get; }

    public string Codigo => Equipo.Codigo;
    public TipoObjeto Tipo => Equipo.Tipo;
    public string Sucursal => Equipo.Sucursal;
    public string Incidente => Equipo.Incidentes.FirstOrDefault()?.Descripcion ?? Textos.T("SinIncidentes");
    public string DescripcionVerDetalle => Textos.T("VerDetalleDe", Codigo);
    public string Duracion => Equipo.Incidentes.FirstOrDefault() is { } i ? Formatos.Duracion(DateTime.Now - i.Inicio) : string.Empty;
    public Color Tinte { get; }
    public Color Frente { get; }
}
