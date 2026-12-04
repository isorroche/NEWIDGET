using System.Runtime.InteropServices;
using Bitmap = System.Drawing.Bitmap;
using Graphics = System.Drawing.Graphics;
using Icon = System.Drawing.Icon;
using Pen = System.Drawing.Pen;
using SolidBrush = System.Drawing.SolidBrush;
using SDColor = System.Drawing.Color;
using SDPointF = System.Drawing.PointF;
using GraphicsPath = System.Drawing.Drawing2D.GraphicsPath;
using SmoothingMode = System.Drawing.Drawing2D.SmoothingMode;
using SDLineCap = System.Drawing.Drawing2D.LineCap;
using SDLineJoin = System.Drawing.Drawing2D.LineJoin;

namespace WidgetMonitor.Platforms.Windows;

/// <summary>
/// Dibuja el logo de la app (lupa con rayos y pulso) con el color del peor estado operativo.
/// Capa fija: lupa negra. Capa coloreable: rayos e interior de la lupa. Pulso: blanco.
/// No hace falta tener una imagen por color: el color llega de configuración y puede cambiar.
/// </summary>
public static class GeneradorIconoBandeja
{
    // Diseño en una grilla de 32 x 32 (mismas coordenadas que el mockup)
    const float Cx = 13f, Cy = 13f, RadioLupa = 6.6f;
    static readonly float[] LargosRayos = { 12.6f, 10.4f, 11.6f, 10.0f, 12.2f, 10.8f };

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool DestroyIcon(IntPtr hIcon);

    /// <summary>Crea el ícono. Quien lo recibe debe hacer Dispose del anterior al reemplazarlo.</summary>
    public static Icon Crear(Microsoft.Maui.Graphics.Color colorEstado, int tamanio = 32)
    {
        var color = SDColor.FromArgb(
            (int)(colorEstado.Red * 255), (int)(colorEstado.Green * 255), (int)(colorEstado.Blue * 255));

        using var bmp = new Bitmap(tamanio, tamanio);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SDColor.Transparent);
            g.ScaleTransform(tamanio / 32f, tamanio / 32f);

            // Rayos de distinto largo, sin el espacio donde sale el mango (45°)
            using (var lapizRayo = new Pen(color, 2.2f) { StartCap = SDLineCap.Round, EndCap = SDLineCap.Round })
            {
                int i = 0;
                for (int grados = 0; grados < 360; grados += 24)
                {
                    if (grados is >= 36 and <= 60) continue;
                    double r = grados * Math.PI / 180;
                    float largo = LargosRayos[i++ % LargosRayos.Length];
                    g.DrawLine(lapizRayo,
                        Cx + 8.6f * (float)Math.Cos(r), Cy + 8.6f * (float)Math.Sin(r),
                        Cx + largo * (float)Math.Cos(r), Cy + largo * (float)Math.Sin(r));
                }
            }

            // Mango cónico (más ancho abajo)
            using (var mango = new GraphicsPath())
            {
                mango.AddLine(19.26f, 17.14f, 28.98f, 25.02f);
                mango.AddArc(27f - 2.8f, 27f - 2.8f, 5.6f, 5.6f, -45, 180);
                mango.AddLine(25.02f, 28.98f, 17.14f, 19.26f);
                mango.CloseFigure();
                using var negro = new SolidBrush(SDColor.FromArgb(17, 17, 17));
                g.FillPath(negro, mango);
            }

            // Lupa: interior del color del estado, aro negro
            using (var relleno = new SolidBrush(color))
                g.FillEllipse(relleno, Cx - RadioLupa, Cy - RadioLupa, RadioLupa * 2, RadioLupa * 2);
            using (var aro = new Pen(SDColor.FromArgb(17, 17, 17), 1.8f))
                g.DrawEllipse(aro, Cx - RadioLupa, Cy - RadioLupa, RadioLupa * 2, RadioLupa * 2);

            // Pulso blanco
            using (var pulso = new Pen(SDColor.White, 1.6f) { StartCap = SDLineCap.Round, EndCap = SDLineCap.Round, LineJoin = SDLineJoin.Round })
                g.DrawLines(pulso, new[]
                {
                    new SDPointF(8.4f, 13.2f), new SDPointF(10.6f, 13.2f), new SDPointF(11.9f, 10.2f),
                    new SDPointF(14.1f, 16.2f), new SDPointF(15.4f, 13.2f), new SDPointF(17.6f, 13.2f)
                });
        }

        // GetHicon crea un recurso de Windows que hay que liberar: se clona el ícono y se destruye el handle.
        IntPtr handle = bmp.GetHicon();
        try
        {
            using var temporal = Icon.FromHandle(handle);
            return (Icon)temporal.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }
}
