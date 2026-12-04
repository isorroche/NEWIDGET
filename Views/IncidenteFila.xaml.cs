using System.ComponentModel;
using WidgetMonitor.ViewModels;

namespace WidgetMonitor.Views;

public partial class IncidenteFila : ContentView
{
    const double AnchoAccion = 52;
    const double Desplazamiento = 60;
    const uint DuracionAnimacion = 250;

    public static readonly BindableProperty EsPrincipalProperty = BindableProperty.Create(
        nameof(EsPrincipal), typeof(bool), typeof(IncidenteFila), false, propertyChanged: (b, _, _) => ((IncidenteFila)b).AplicarVariante());

    /// <summary>El principal lleva recuadro con ícono y título grande; los desplegados, un punto de color.</summary>
    public bool EsPrincipal
    {
        get => (bool)GetValue(EsPrincipalProperty);
        set => SetValue(EsPrincipalProperty, value);
    }

    IncidenteItemViewModel? _vm;

    public IncidenteFila()
    {
        InitializeComponent();
        AplicarVariante();
    }

    void AplicarVariante()
    {
        IconoPrincipal.IsVisible = EsPrincipal;
        Punto.IsVisible = !EsPrincipal;
        Titulo.FontSize = EsPrincipal ? TamanioPrincipal() : 14;
        Titulo.FontAttributes = EsPrincipal ? FontAttributes.Bold : FontAttributes.None;
        ChipDuracion.IsVisible = true;
        // El botón oculto ocupa todo el alto de la fila: el margen vertical va dentro del contenido.
        Contenido.Padding = EsPrincipal ? new Thickness(0, 6) : new Thickness(0, 12);
        Formulario.Margin = EsPrincipal ? new Thickness(48, 0, 0, 0) : new Thickness(20, 0, 0, 12);
    }

    /// <summary>Largo (en letras) que todavía entra en un renglón a 18 en el detalle.</summary>
    const int LargoUnRenglon = 22;

    /// <summary>
    /// El incidente principal va a 18 si entra en un renglón; si el nombre es largo, a 15
    /// (con 2 renglones como máximo), para que el recuadro no crezca.
    /// </summary>
    double TamanioPrincipal() => (_vm?.Descripcion.Length ?? 0) > LargoUnRenglon ? 15 : 18;

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        if (_vm is not null) _vm.PropertyChanged -= AlCambiarVm;
        _vm = BindingContext as IncidenteItemViewModel;
        if (_vm is not null) _vm.PropertyChanged += AlCambiarVm;
        AplicarVariante();   // el tamaño del título depende del largo del nombre
    }

    async void AlCambiarVm(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IncidenteItemViewModel.Revelado) || _vm is null) return;

        bool revelado = _vm.Revelado;
        await Task.WhenAll(
            Contenido.TranslateToAsync(revelado ? -Desplazamiento : 0, 0, DuracionAnimacion, Easing.CubicOut),
            Accion.TranslateToAsync(revelado ? 0 : AnchoAccion, 0, DuracionAnimacion, Easing.CubicOut));
    }
}
