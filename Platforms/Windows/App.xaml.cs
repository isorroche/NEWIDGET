namespace WidgetMonitor.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        this.InitializeComponent();

        // Registro de errores no controlados: la app vive en la bandeja y, si se cae, el usuario no ve nada.
        // Queda en %LOCALAPPDATA%\WidgetMonitor\errores.log para poder diagnosticar.
        UnhandledException += (_, e) => RegistrarError("WinUI", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => RegistrarError("AppDomain", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => RegistrarError("Task", e.Exception);
    }

    static void RegistrarError(string origen, Exception? ex)
    {
        try
        {
            var carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WidgetMonitor");
            Directory.CreateDirectory(carpeta);
            File.AppendAllText(Path.Combine(carpeta, "errores.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{origen}] {ex}\n\n");
        }
        catch { /* el registro nunca debe provocar otro error */ }
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
