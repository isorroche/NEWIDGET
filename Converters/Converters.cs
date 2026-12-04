using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using WidgetMonitor.Helpers;
using WidgetMonitor.Models;

namespace WidgetMonitor.Converters;

/// <summary>Texto blanco u oscuro según la luminosidad del color de fondo.</summary>
public class ColorATextoConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Color c ? ColorHelper.TextoSobre(c) : Colors.White;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Convierte un trazo SVG (string) en Geometry para usar en Path.Data.</summary>
public class TrazoAGeometriaConverter : IValueConverter
{
    static readonly PathGeometryConverter Conversor = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var trazo = value switch
        {
            TipoObjeto t => IconosTom.Para(t),
            string s => s,
            _ => null
        };
        return trazo is null ? null : Conversor.ConvertFromInvariantString(trazo);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Multiplica un porcentaje (0 a 1) por el tamaño máximo pasado como parámetro.</summary>
public class PorcentajeATamanioConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double max = double.TryParse(parameter?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var m) ? m : 100;
        double p = value is double d ? Math.Clamp(d, 0, 1) : 0;
        return p * max;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class InvertirBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is bool b && !b;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is bool b && !b;
}
