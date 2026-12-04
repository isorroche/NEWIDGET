using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WidgetMonitor.Helpers;
using WidgetMonitor.Models;
using WidgetMonitor.Services;

namespace WidgetMonitor.ViewModels;

public partial class IncidenteItemViewModel : ObservableObject
{
    readonly IMonitorService _servicio;
    readonly bool _permiteDescargo;

    public Incidente Modelo { get; }

    public IncidenteItemViewModel(Incidente incidente, IMonitorService servicio, bool oscuro)
    {
        Modelo = incidente;
        _servicio = servicio;
        _permiteDescargo = servicio.Configuracion.PermiteDescargo;
        ActualizarColores(oscuro);
    }

    public string Descripcion => Modelo.Descripcion;
    public string Inicio => Textos.T("Inicio", Formatos.FechaHora(Modelo.Inicio));
    public string Duracion => Formatos.Duracion(DateTime.Now - Modelo.Inicio);

    public Color ColorEstado => Modelo.Estado.Color;
    [ObservableProperty] Color colorTinte = Colors.Transparent;
    [ObservableProperty] Color colorFrente = Colors.Black;

    public void ActualizarColores(bool oscuro)
    {
        ColorTinte = ColorHelper.Tinte(ColorEstado, oscuro);
        ColorFrente = ColorHelper.FrenteSobreTinte(ColorEstado, oscuro);
    }

    /// <summary>Se llama periódicamente para refrescar "2 d 5 h 18 min".</summary>
    public void RefrescarDuracion() => OnPropertyChanged(nameof(Duracion));

    /// <summary>Al cambiar el idioma.</summary>
    public void RefrescarTextos() => OnPropertyChanged(nameof(Inicio));

    // ---- Descargo ----

    /// <summary>True mientras se ve el botón azul que entra desde la derecha.</summary>
    [ObservableProperty] bool revelado;

    /// <summary>True mientras el formulario de descargo está abierto.</summary>
    [ObservableProperty] bool editando;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnviarCommand))]
    string borrador = string.Empty;

    [RelayCommand]
    void AlternarRevelado()
    {
        if (!_permiteDescargo || Editando) return;   // con el formulario abierto, el clic no hace nada
        Revelado = !Revelado;
    }

    [RelayCommand]
    void AbrirDescargo()
    {
        Revelado = false;
        Borrador = string.Empty;
        Editando = true;
    }

    [RelayCommand]
    void Cancelar()
    {
        Editando = false;
        Borrador = string.Empty;
    }

    bool PuedeEnviar() => !string.IsNullOrWhiteSpace(Borrador);

    [RelayCommand(CanExecute = nameof(PuedeEnviar))]
    async Task Enviar()
    {
        await _servicio.EnviarDescargoAsync(Modelo.Id, Borrador.Trim());
        Editando = false;
        Borrador = string.Empty;
    }
}
