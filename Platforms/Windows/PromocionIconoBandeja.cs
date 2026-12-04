using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WidgetMonitor.Platforms.Windows;

/// <summary>
/// Deja el ícono de la app siempre visible junto al reloj, en vez de escondido en la flechita "^".
///
/// Windows 11 guarda esa elección del usuario en HKCU\Control Panel\NotifyIconSettings\&lt;id&gt;\IsPromoted.
/// No es una API documentada: si Microsoft la cambia, el ícono vuelve a quedar en "^" sin romper nada.
/// Se hace una sola vez por ubicación del .exe: si después el usuario lo saca a propósito, se respeta.
/// En Windows 10 la clave no existe y no hace nada.
/// Alternativa para los bancos: aplicar el mismo valor por política de dominio (GPO).
/// </summary>
static class PromocionIconoBandeja
{
    const string ClaveRegistro = @"Control Panel\NotifyIconSettings";
    const string ClavePreferencia = "IconoBandejaPromovidoEn";

    /// <summary>Windows crea la entrada poco después de registrar el ícono: se reintenta un rato.</summary>
    public static async Task IntentarAsync()
    {
        try
        {
            var rutaExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(rutaExe)) return;
            if (string.Equals(Preferences.Get(ClavePreferencia, ""), rutaExe, StringComparison.OrdinalIgnoreCase)) return;

            for (int intento = 0; intento < 15; intento++)
            {
                if (Promover(rutaExe))
                {
                    Preferences.Set(ClavePreferencia, rutaExe);
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
        catch (Exception ex)
        {
            // Nunca debe impedir que la app funcione
            System.Diagnostics.Debug.WriteLine($"No se pudo fijar el ícono en la bandeja: {ex.Message}");
        }
    }

    /// <summary>Devuelve true si encontró la entrada de esta app y la marcó como visible.</summary>
    static bool Promover(string rutaExe)
    {
        using var raiz = Registry.CurrentUser.OpenSubKey(ClaveRegistro);
        if (raiz is null) return false;   // Windows 10 o versión sin esta clave

        foreach (var nombre in raiz.GetSubKeyNames())
        {
            using var entrada = raiz.OpenSubKey(nombre, writable: true);
            if (entrada?.GetValue("ExecutablePath") is not string ruta) continue;
            if (!string.Equals(ExpandirCarpetaConocida(ruta), rutaExe, StringComparison.OrdinalIgnoreCase)) continue;

            entrada.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Windows guarda las rutas de carpetas conocidas con su GUID, por ejemplo
    /// "{6D809377-6AF0-444B-8957-A3773F02200E}\SYSASAP\WidgetMonitor.exe" para Program Files.
    /// </summary>
    static string ExpandirCarpetaConocida(string ruta)
    {
        if (!ruta.StartsWith('{')) return ruta;
        int cierre = ruta.IndexOf('}');
        if (cierre < 0 || !Guid.TryParse(ruta[..(cierre + 1)], out var carpeta)) return ruta;

        if (SHGetKnownFolderPath(carpeta, 0, IntPtr.Zero, out var puntero) != 0) return ruta;
        try
        {
            return Marshal.PtrToStringUni(puntero) + ruta[(cierre + 1)..];
        }
        finally
        {
            Marshal.FreeCoTaskMem(puntero);
        }
    }

    [DllImport("shell32.dll")]
    static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint dwFlags, IntPtr hToken, out IntPtr ppszPath);
}
