using WidgetMonitor.Models;

namespace WidgetMonitor.Helpers;

/// <summary>
/// Trazos de los íconos (grilla de 24 x 24, solo contorno).
/// Son provisorios: reemplazar por los gráficos oficiales de la app del celular cuando estén disponibles.
/// </summary>
public static class IconosTom
{
    public const string Atm = "M6,2.5 H18 A2,2 0 0 1 20,4.5 V19.5 A2,2 0 0 1 18,21.5 H6 A2,2 0 0 1 4,19.5 V4.5 A2,2 0 0 1 6,2.5 Z M8,5.5 H16 A1,1 0 0 1 17,6.5 V10.5 A1,1 0 0 1 16,11.5 H8 A1,1 0 0 1 7,10.5 V6.5 A1,1 0 0 1 8,5.5 Z M8,15 H16 M8,18 H11";
    public const string Tas = "M6.5,2.5 H17.5 A1.5,1.5 0 0 1 19,4 V12 A1.5,1.5 0 0 1 17.5,13.5 H6.5 A1.5,1.5 0 0 1 5,12 V4 A1.5,1.5 0 0 1 6.5,2.5 Z M8,6.5 H16 M8,9.5 H13 M9.5,13.5 V17.5 H14.5 V13.5 M7,21.5 H17 M12,17.5 V21.5";
    public const string GrupoElectrogeno = "M5,6 H19 A2,2 0 0 1 21,8 V16 A2,2 0 0 1 19,18 H5 A2,2 0 0 1 3,16 V8 A2,2 0 0 1 5,6 Z M13,8.5 L10,12.5 H14 L11,16.5 M6,18 V20.5 M18,18 V20.5";
    public const string Ups = "M9,2.5 H15 A2,2 0 0 1 17,4.5 V19.5 A2,2 0 0 1 15,21.5 H9 A2,2 0 0 1 7,19.5 V4.5 A2,2 0 0 1 9,2.5 Z M12.5,6.5 L10.5,10 H13.5 L11.5,13.5 M10,17.5 H14";
    public const string PanelSolar = "M4,14 L6,5 H18 L20,14 Z M5,9.5 H19 M10,5 L9,14 M14,5 L15,14 M12,14 V21 M8,21 H16";

    public static string Para(TipoObjeto tipo) => tipo switch
    {
        TipoObjeto.Tas => Tas,
        TipoObjeto.GrupoElectrogeno => GrupoElectrogeno,
        TipoObjeto.Ups => Ups,
        TipoObjeto.PanelSolar => PanelSolar,
        _ => Atm
    };
}
