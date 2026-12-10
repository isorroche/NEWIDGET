using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WidgetMonitor.Helpers;
using WidgetMonitor.Models;
using WidgetMonitor.Services;

namespace WidgetMonitor.ViewModels;

public partial class DetalleEquipoViewModel : ObservableObject
{
    readonly IMonitorService _servicio;
    Equipo? _equipo;

    public DetalleEquipoViewModel(IMonitorService servicio)
    {
        _servicio = servicio;
        Preferences.Remove(nameof(Compacto));   // versiones anteriores lo guardaban; ya no se recuerda
        if (Application.Current is not null)
            Application.Current.RequestedThemeChanged += (_, _) => ActualizarColores();
    }

    /// <summary>Al cambiar el idioma (lo llama la página mientras está abierta).</summary>
    public void RefrescarTextos()
    {
        OnPropertyChanged(string.Empty);
        foreach (var i in Incidentes) i.RefrescarTextos();
        foreach (var h in Hoppers) h.RefrescarTextos();
    }

    public async Task CargarAsync(string codigo)
    {
        _equipo = await _servicio.ObtenerEquipoAsync(codigo);
        if (_equipo is null) return;

        bool oscuro = EsOscuro;
        var conf = _servicio.Configuracion;

        Incidentes.Clear();
        foreach (var inc in _equipo.Incidentes)
            Incidentes.Add(new IncidenteItemViewModel(inc, _servicio, oscuro));

        Hoppers.Clear();
        if (conf.PermisoEfectivo && _equipo.Tipo is TipoObjeto.Atm or TipoObjeto.Tas)
            foreach (var h in _equipo.Hoppers)
                Hoppers.Add(new HopperItemViewModel(h, conf.UmbralEfectivoBajo));

        ActualizarColores();
        OnPropertyChanged(string.Empty);   // refresca todas las propiedades calculadas
    }

    static bool EsOscuro => Application.Current?.RequestedTheme == AppTheme.Dark;

    // ---- Encabezado ----
    public string Codigo => _equipo?.Codigo ?? string.Empty;
    public TipoObjeto Tipo => _equipo?.Tipo ?? TipoObjeto.Atm;
    public string Sucursal => _equipo?.Sucursal ?? string.Empty;
    public string Direccion => _equipo?.Direccion ?? string.Empty;

    // ---- Estado operativo (color configurable) ----
    public string EstadoNombre => _equipo?.Estado.Nombre ?? string.Empty;
    public Color ColorEstado => _equipo?.Estado.Color ?? Colors.Gray;
    [ObservableProperty] public partial Color ColorEstadoTinte { get; set; } = Colors.Transparent;
    [ObservableProperty] public partial Color ColorEstadoFrente { get; set; } = Colors.Black;

    void ActualizarColores()
    {
        bool oscuro = EsOscuro;
        ColorEstadoTinte = ColorHelper.Tinte(ColorEstado, oscuro);
        ColorEstadoFrente = ColorHelper.FrenteSobreTinte(ColorEstado, oscuro);
        foreach (var i in Incidentes) i.ActualizarColores(oscuro);
        OnPropertyChanged(nameof(ColorTextoPorcentaje));
    }

    // ---- Modo compacto (clic en el ícono del TOM) ----
    // Vale solo para esta ventana: cada detalle se abre completo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Expandido), nameof(TextoBotonCompacto))]
    public partial bool Compacto { get; set; }

    public bool Expandido => !Compacto;
    public string TextoBotonCompacto => Compacto ? Textos.T("MostrarDetalleCompleto") : Textos.T("Minimizar");


    [RelayCommand] void AlternarCompacto() => Compacto = !Compacto;

    // ---- Incidentes ----
    public ObservableCollection<IncidenteItemViewModel> Incidentes { get; } = new();
    public IncidenteItemViewModel? IncidentePrincipal => Incidentes.FirstOrDefault();
    public IEnumerable<IncidenteItemViewModel> OtrosIncidentes => Incidentes.Skip(1);
    public bool HayIncidentes => Incidentes.Count > 0;
    public bool SinIncidentes => Incidentes.Count == 0;
    public bool VariosIncidentes => Incidentes.Count > 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonIncidentes))]
    public partial bool IncidentesExpandidos { get; set; }

    public string TextoBotonIncidentes
    {
        get
        {
            if (IncidentesExpandidos) return Textos.T("OcultarIncidentes");
            int n = Incidentes.Count - 1;
            return n == 1 ? Textos.T("VerUnIncidente") : Textos.T("VerNIncidentes", n);
        }
    }

    [RelayCommand] void AlternarIncidentes() => IncidentesExpandidos = !IncidentesExpandidos;

    // ---- Efectivo (solo ATM/TAS y con permiso) ----
    public ObservableCollection<HopperItemViewModel> Hoppers { get; } = new();
    public bool VerEfectivo => Hoppers.Count > 0;

    decimal TotalInicial => _equipo?.Hoppers.Sum(h => h.ImporteInicial) ?? 0;
    decimal TotalRemanente => _equipo?.Hoppers.Sum(h => h.ImporteRemanente) ?? 0;
    decimal TotalDispensado => _equipo?.Hoppers.Sum(h => h.ImporteDispensado) ?? 0;

    public string TextoRemanente => Formatos.Moneda(TotalRemanente);
    public string TextoDispensado => Textos.T("Dispensado", Formatos.Moneda(TotalDispensado));
    public string TextoTotal => Textos.T("Total", Formatos.Moneda(TotalInicial));
    public double PorcentajeTotal => TotalInicial == 0 ? 0 : (double)(TotalRemanente / TotalInicial);
    public string TextoPorcentajeTotal => $"{Math.Round(PorcentajeTotal * 100)}%";
    public string TooltipTotal => Textos.T("RemanenteSobreTotal", TextoPorcentajeTotal, TextoRemanente, Formatos.Moneda(TotalInicial));
    public Color ColorBarraTotal => PorcentajeTotal < _servicio.Configuracion.UmbralEfectivoBajo ? Color.FromArgb("#E0900B") : Color.FromArgb("#2F6FE4");
    public Color ColorTextoPorcentaje => PorcentajeTotal >= 0.55 ? Colors.White : (EsOscuro ? Color.FromArgb("#E8EBEF") : Color.FromArgb("#161B22"));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonHoppers))]
    public partial bool HoppersExpandidos { get; set; }

    public string TextoBotonHoppers => HoppersExpandidos ? Textos.T("OcultarDetalle") : Textos.T("VerDetallePorHopper");

    [RelayCommand] void AlternarHoppers() => HoppersExpandidos = !HoppersExpandidos;

    // ---- Pie ----
    public string TextoActualizacion => _equipo is null ? string.Empty : Textos.T("UltimaActualizacion", _equipo.UltimaActualizacion.ToString("HH:mm"));

    [RelayCommand]
    async Task Actualizar()
    {
        if (_equipo is not null) await CargarAsync(_equipo.Codigo);
    }

    /// <summary>Refresca las duraciones de los incidentes (llamar cada minuto).</summary>
    public void RefrescarDuraciones()
    {
        foreach (var i in Incidentes) i.RefrescarDuracion();
    }
}
