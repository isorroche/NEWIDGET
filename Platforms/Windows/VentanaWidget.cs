using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;

namespace WidgetMonitor.Platforms.Windows;

/// <summary>
/// Configuración específica de Windows para que las ventanas se vean como un widget de Windows 11.
/// </summary>
public static class VentanaWidget
{
    public static void Configurar(Microsoft.UI.Xaml.Window ventana)
    {
        // Sin barra de título: el contenido ocupa toda la ventana.
        // Se mantiene el borde para conservar las esquinas redondeadas y la sombra de Windows 11.
        ventana.ExtendsContentIntoTitleBar = true;

        if (ventana.AppWindow.Presenter is OverlappedPresenter presentador)
        {
            presentador.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
            presentador.IsResizable = false;
            presentador.IsMaximizable = false;
            presentador.IsMinimizable = false;
            presentador.IsAlwaysOnTop = true;
        }

        // Fondo translúcido y desenfocado (Acrylic). En equipos donde no está disponible
        // (o con "Efectos de transparencia" desactivados) Windows muestra un fondo sólido.
        // Se ve igual con o sin foco (ver AcrylicSiempreActivo).
        if (DesktopAcrylicController.IsSupported())
            ventana.SystemBackdrop = new AcrylicSiempreActivo();

        // MAUI dibuja su propia barra de título (gris, con el título de la ventana) dentro del contenido,
        // deja un margen arriba para ella y pinta un fondo sólido que tapa el Acrylic.
        // El widget no lleva título: se corrige en cuanto MAUI arma la vista raíz.
        bool barraEnganchada = false;
        void Enganchar() { if (!barraEnganchada) barraEnganchada = OcultarBarraMaui(ventana); }
        ventana.DispatcherQueue.TryEnqueue(Enganchar);
        ventana.Activated += (_, _) => Enganchar();

        // Aunque la barra no se vea, Windows sigue reservando los 32 de arriba para arrastrar la ventana:
        // los clics ahí no llegan a los botones (la X de la lista, del detalle, etc.). Se quita esa zona
        // cada vez que la ventana se activa o cambia de tamaño (MAUI la vuelve a definir).
        // Las ventanas que se arrastran (el detalle) definen su propia zona con DefinirZonaArrastre.
        ventana.Activated += (_, _) => AplicarZonaArrastre(ventana);
        ventana.AppWindow.Changed += (_, cambio) =>
        {
            if (cambio.DidSizeChange || cambio.DidPositionChange || cambio.DidVisibilityChange)
                ventana.DispatcherQueue.TryEnqueue(() => AplicarZonaArrastre(ventana));
        };

        // La app vive en la bandeja: sus ventanas no aparecen en la barra de tareas ni en Alt+Tab.
        // Siempre visibles (IsAlwaysOnTop), así que no se pierden detrás de otras ventanas.
        ventana.AppWindow.IsShownInSwitchers = false;

        // Sin pantallazo blanco al abrir: nace cubierta y se descubre cuando ya dibujó su contenido
        // y llegó a su lugar en la pantalla (nace fuera de la pantalla, en X = Y = -32000).
        Cubrir(ventana);
        ventana.AppWindow.Changed += (_, cambio) =>
        {
            if (cambio.DidPositionChange && ventana.AppWindow.IsVisible && ventana.AppWindow.Position.X > -10000)
                DescubrirCuandoDibuje(ventana);
        };
    }

    /// <summary>
    /// Escala de la pantalla donde está la ventana (1 = 100 %, 2 = 200 %...). Recién creada, la ventana
    /// todavía no tiene XamlRoot: se le pregunta a Windows. Si no, se tomaba 1 y la ventana quedaba
    /// a la mitad de su tamaño en pantallas al 200 % (pasó con Configuración).
    /// </summary>
    internal static double Escala(Microsoft.UI.Xaml.Window ventana)
    {
        if (ventana.Content?.XamlRoot?.RasterizationScale is double escala and > 0) return escala;
        uint dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(ventana));
        return dpi > 0 ? dpi / 96.0 : 1.0;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr hwnd);

    // ---- Sin pantallazo al abrir ----
    // Al mostrarse, Windows pinta la ventana de blanco hasta que la app dibuja el primer cuadro (~50 ms):
    // se ve como un destello, sobre todo en tema oscuro. Con el "cloak" de DWM la ventana está visible
    // para Windows (se activa, recibe el foco, la app dibuja) pero no aparece en pantalla hasta descubrirla.

    const int DWMWA_CLOAK = 13;

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int atributo, ref int valor, int tamanio);

    static readonly HashSet<IntPtr> _cubiertas = [];

    internal static void Cubrir(Microsoft.UI.Xaml.Window ventana)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(ventana);
        int si = 1;
        DwmSetWindowAttribute(hwnd, DWMWA_CLOAK, ref si, sizeof(int));
        _cubiertas.Add(hwnd);
    }

    /// <summary>La descubre cuando la app ya dibujó algunos cuadros con el contenido (como máximo, 400 ms).</summary>
    internal static async void DescubrirCuandoDibuje(Microsoft.UI.Xaml.Window ventana)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(ventana);
        if (!_cubiertas.Remove(hwnd)) return;   // ya descubierta o esperando

        int cuadros = 0;
        void AlDibujar(object? s, object e) => cuadros++;
        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering += AlDibujar;
        var reloj = System.Diagnostics.Stopwatch.StartNew();
        while ((cuadros < 3 || reloj.ElapsedMilliseconds < 80) && reloj.ElapsedMilliseconds < 400)
            await Task.Delay(16);
        Microsoft.UI.Xaml.Media.CompositionTarget.Rendering -= AlDibujar;

        int no = 0;
        DwmSetWindowAttribute(hwnd, DWMWA_CLOAK, ref no, sizeof(int));
    }

    /// <summary>Zona de arrastre de cada ventana que se puede mover: área para agarrar y botones que quedan afuera.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Microsoft.UI.Xaml.Window, ZonaArrastre> _zonas = new();

    sealed record ZonaArrastre(Microsoft.Maui.Controls.VisualElement Area, Microsoft.Maui.Controls.VisualElement[] Botones);

    /// <summary>
    /// La ventana se arrastra desde el área indicada (extendida hasta el borde de arriba, 16 por debajo
    /// y a todo el ancho), salvo los botones, que siguen recibiendo los clics.
    /// </summary>
    public static void DefinirZonaArrastre(Microsoft.Maui.Controls.Window ventana, Microsoft.Maui.Controls.VisualElement area,
                                           params Microsoft.Maui.Controls.VisualElement[] botones)
    {
        if (ventana.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativa) return;
        _zonas.AddOrUpdate(nativa, new ZonaArrastre(area, botones));
        AplicarZonaArrastre(nativa);
    }

    /// <summary>
    /// Un botón que también sirve para arrastrar la ventana: un clic sin moverse es clic;
    /// si se aprieta y se mueve el mouse más de 4, arrastra (como desde la barra de título).
    /// Lo usa el recuadro del TOM del detalle, que alterna el modo compacto.
    /// </summary>
    public static void ArrastrarTambienDesde(Microsoft.Maui.Controls.Window ventana, Microsoft.Maui.Controls.VisualElement boton, Action alHacerClic)
    {
        if (ventana.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativa
            || boton.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement elemento) return;

        // Punto donde se apretó, dentro de la ventana. Al arrastrar, la ventana se corre lo que el mouse
        // se alejó de ese punto, así queda siempre debajo del cursor. No depende de coordenadas de pantalla
        // (GetCursorPos llegaba tarde y GetMessagePos no siempre corresponde al evento).
        global::Windows.Foundation.Point? inicio = null;
        bool arrastrando = false;
        void Terminar() => inicio = null;

        elemento.AddHandler(Microsoft.UI.Xaml.UIElement.PointerPressedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_, e) =>
            {
                var p = e.GetCurrentPoint(null);
                if (!p.Properties.IsLeftButtonPressed) return;
                inicio = p.Position;
                arrastrando = false;
                elemento.CapturePointer(e.Pointer);
                e.Handled = true;
            }), true);

        elemento.AddHandler(Microsoft.UI.Xaml.UIElement.PointerMovedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_, e) =>
            {
                if (inicio is not { } i) return;
                var p = e.GetCurrentPoint(null);
                if (!p.Properties.IsLeftButtonPressed) { Terminar(); return; }
                double dx = p.Position.X - i.X, dy = p.Position.Y - i.Y;   // unidades de la ventana
                if (!arrastrando && Math.Abs(dx) < 4 && Math.Abs(dy) < 4) return;
                arrastrando = true;
                double escala = Escala(nativa);
                var pos = nativa.AppWindow.Position;
                nativa.AppWindow.Move(new global::Windows.Graphics.PointInt32(
                    pos.X + (int)Math.Round(dx * escala), pos.Y + (int)Math.Round(dy * escala)));
            }), true);

        elemento.AddHandler(Microsoft.UI.Xaml.UIElement.PointerReleasedEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_, e) =>
            {
                if (inicio is null) return;
                Terminar();
                elemento.ReleasePointerCapture(e.Pointer);
                if (!arrastrando) alHacerClic();   // sin moverse: es un clic
            }), true);

        elemento.AddHandler(Microsoft.UI.Xaml.UIElement.PointerCaptureLostEvent,
            new Microsoft.UI.Xaml.Input.PointerEventHandler((_, _) => Terminar()), true);
    }

    static void AplicarZonaArrastre(Microsoft.UI.Xaml.Window ventana)
    {
        try
        {
            if (ventana.AppWindow.TitleBar.PreferredHeightOption != TitleBarHeightOption.Collapsed)
                ventana.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Collapsed;

            var noCliente = Microsoft.UI.Input.InputNonClientPointerSource.GetForWindowId(ventana.AppWindow.Id);
            if (!_zonas.TryGetValue(ventana, out var zona) || Limites(zona.Area, ventana) is not { } area)
            {
                noCliente.ClearRegionRects(Microsoft.UI.Input.NonClientRegionKind.Caption);
                return;
            }

            // Desde el borde de arriba hasta el final del área más el margen de abajo (16, el de la ventana),
            // a todo el ancho: en el detalle compacto se agarra la ventana entera, salvo los botones
            var cliente = ventana.AppWindow.ClientSize;
            double escala = VentanaWidget.Escala(ventana);
            int abajo = Math.Min(cliente.Height, area.Y + area.Height + (int)Math.Ceiling(16 * escala));
            noCliente.SetRegionRects(Microsoft.UI.Input.NonClientRegionKind.Caption,
                new[] { new global::Windows.Graphics.RectInt32(0, 0, cliente.Width, abajo) });

            // Los botones quedan afuera (Passthrough tiene prioridad sobre Caption)
            var botones = zona.Botones.Select(b => Limites(b, ventana)).OfType<global::Windows.Graphics.RectInt32>().ToArray();
            noCliente.SetRegionRects(Microsoft.UI.Input.NonClientRegionKind.Passthrough, botones);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"No se pudo definir la zona de arrastre: {ex.Message}");
        }
    }

    /// <summary>Rectángulo del elemento dentro de la ventana, en píxeles físicos.</summary>
    static global::Windows.Graphics.RectInt32? Limites(Microsoft.Maui.Controls.VisualElement elemento, Microsoft.UI.Xaml.Window ventana)
    {
        if (elemento.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement fe || fe.XamlRoot is null || fe.ActualWidth <= 0) return null;
        var r = fe.TransformToVisual(null).TransformBounds(new global::Windows.Foundation.Rect(0, 0, fe.ActualWidth, fe.ActualHeight));
        double escala = fe.XamlRoot.RasterizationScale;
        return new global::Windows.Graphics.RectInt32(
            (int)Math.Floor(r.X * escala), (int)Math.Floor(r.Y * escala),
            (int)Math.Ceiling(r.Width * escala), (int)Math.Ceiling(r.Height * escala));
    }

    /// <summary>Devuelve true si encontró la vista raíz y quedó enganchado.</summary>
    static bool OcultarBarraMaui(Microsoft.UI.Xaml.Window ventana)
    {
        // En MAUI 10 el contenido es un WindowRootViewContainer que tiene adentro el WindowRootView
        var raiz = ventana.Content as Microsoft.Maui.Platform.WindowRootView
            ?? (ventana.Content as Microsoft.UI.Xaml.Controls.Panel)?.Children
                .OfType<Microsoft.Maui.Platform.WindowRootView>().FirstOrDefault();
        if (raiz is null) return false;

        // Son elementos internos de MAUI: se buscan por nombre en el árbol visual (una sola vez cada uno).
        // - AppTitleBarContainer: la barra gris con el título.
        // - ContentGrid: el contenido de la navegación, que deja un margen arriba del alto de esa barra.
        Microsoft.UI.Xaml.FrameworkElement? barra = null, contenido = null;
        int intentos = 0;
        void Ocultar()
        {
            if ((barra is null || contenido is null) && intentos++ < 20)
            {
                barra ??= Buscar(raiz, "AppTitleBarContainer");
                contenido ??= Buscar(raiz, "ContentGrid");
            }
            if (barra is not null && barra.Visibility != Microsoft.UI.Xaml.Visibility.Collapsed)
                barra.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed;
            if (contenido is not null && contenido.Margin.Top != 0)
                contenido.Margin = new Microsoft.UI.Xaml.Thickness(contenido.Margin.Left, 0, contenido.Margin.Right, contenido.Margin.Bottom);
            // Ese mismo contenedor pinta un fondo sólido que tapa el Acrylic de la ventana
            if (contenido is Microsoft.UI.Xaml.Controls.Panel panel && panel.Background is not null)
                panel.Background = null;
        }

        Ocultar();
        raiz.Loaded += (_, _) => Ocultar();
        // MAUI puede volver a mostrarla al actualizar el título: se vuelve a esconder
        raiz.LayoutUpdated += (_, _) => Ocultar();
        return true;
    }

    static Microsoft.UI.Xaml.FrameworkElement? Buscar(Microsoft.UI.Xaml.DependencyObject padre, string nombre)
    {
        int hijos = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(padre);
        for (int i = 0; i < hijos; i++)
        {
            var hijo = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(padre, i);
            if (hijo is Microsoft.UI.Xaml.FrameworkElement fe && fe.Name == nombre) return fe;
            if (Buscar(hijo, nombre) is { } encontrado) return encontrado;
        }
        return null;
    }
}

/// <summary>Posición y visibilidad de las ventanas del widget.</summary>
public static class UbicacionVentana
{
    static Microsoft.UI.Xaml.Window? Nativa(Microsoft.Maui.Controls.Window ventana)
        => ventana.Handler?.PlatformView as Microsoft.UI.Xaml.Window;

    /// <summary>
    /// Ubica la ventana en la esquina inferior derecha del área de trabajo (encima de la barra de tareas),
    /// donde está el ícono de la bandeja. Ancho y alto en unidades de MAUI.
    /// Con separacionDerecha se corre hacia la izquierda (la lista, al lado del semáforo).
    /// </summary>
    public static void AnclarAbajoDerecha(Microsoft.Maui.Controls.Window ventana, double ancho, double alto, int margen = 12,
                                          double separacionDerecha = 0, double separacionAbajo = 0)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;

        var appWindow = nativa.AppWindow;
        var area = AreaTrabajo(nativa);
        double escala = VentanaWidget.Escala(nativa);   // escala de Windows: 100 %, 125 %, 150 %...

        int w = (int)Math.Ceiling(ancho * escala);
        int m = (int)Math.Ceiling(margen * escala);
        int h = Math.Min((int)Math.Ceiling(alto * escala) + MarcoAlto(nativa), area.Height - 2 * m);   // nunca más alta que la pantalla
        int s = (int)Math.Ceiling(separacionDerecha * escala);
        int sa = (int)Math.Ceiling(separacionAbajo * escala);

        appWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(
            area.X + area.Width - w - m - s, area.Y + area.Height - h - m - sa, w, h));
    }

    // El borde de Windows (ventana sin barra de título, pero con borde redondeado y sombra) le quita
    // al contenido unos píxeles de ancho y de alto (13 y 6 a 100 %). Los altos que se piden son
    // del contenido: se les suma el borde. Y el contenido se mide con el ancho de adentro (AnchoContenido),
    // si no los textos largos ocupan una línea más de lo calculado y el pie queda tapado.

    static int MarcoAlto(Microsoft.UI.Xaml.Window nativa)
        => Math.Max(0, nativa.AppWindow.Size.Height - nativa.AppWindow.ClientSize.Height);

    /// <summary>Ancho disponible para el contenido en una ventana de <paramref name="anchoVentana"/> (unidades de MAUI).</summary>
    public static double AnchoContenido(Microsoft.Maui.Controls.Window ventana, double anchoVentana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return anchoVentana;
        int marco = Math.Max(0, nativa.AppWindow.Size.Width - nativa.AppWindow.ClientSize.Width);
        return anchoVentana - marco / VentanaWidget.Escala(nativa);
    }

    /// <summary>Alto de la ventana en unidades de MAUI.</summary>
    public static double Alto(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return 0;
        return nativa.AppWindow.Size.Height / (VentanaWidget.Escala(nativa));
    }

    public static double Ancho(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return 0;
        return nativa.AppWindow.Size.Width / (VentanaWidget.Escala(nativa));
    }

    /// <summary>Alto del área de trabajo (pantalla sin la barra de tareas) donde está la ventana, en unidades de MAUI.</summary>
    public static double AltoAreaTrabajo(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return double.PositiveInfinity;
        return AreaTrabajo(nativa).Height / (VentanaWidget.Escala(nativa));
    }

    /// <summary>
    /// Área de trabajo (pantalla sin la barra de tareas) de la pantalla donde está la ventana, en píxeles.
    /// Las ventanas nacen fuera de la pantalla: ahí se usa la principal (la de la bandeja).
    /// </summary>
    static global::Windows.Graphics.RectInt32 AreaTrabajo(Microsoft.UI.Xaml.Window nativa)
    {
        return nativa.AppWindow.Position.X < -10000
            ? DisplayArea.Primary.WorkArea
            : DisplayArea.GetFromWindowId(nativa.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
    }

    /// <summary>La pone por encima de las demás ventanas "siempre visibles" sin activarla.</summary>
    public static void AlFrenteSinActivar(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;
        const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
        SetWindowPos(WinRT.Interop.WindowNative.GetWindowHandle(nativa), new IntPtr(-1) /* HWND_TOPMOST */,
                     0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    /// <summary>
    /// Centra la ventana en el área de trabajo de la pantalla donde está (o la principal). Unidades de MAUI.
    /// Si ya hay otras ventanas (<paramref name="otras"/>) en ese lugar, la corre en cascada (32 a la derecha
    /// y 32 abajo por cada una) para que no queden exactamente una encima de la otra.
    /// </summary>
    public static void Centrar(Microsoft.Maui.Controls.Window ventana, double ancho, double alto,
                               IEnumerable<Microsoft.Maui.Controls.Window>? otras = null)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;

        var appWindow = nativa.AppWindow;
        var area = AreaTrabajo(nativa);
        double escala = VentanaWidget.Escala(nativa);

        int w = (int)Math.Ceiling(ancho * escala);
        int m = (int)Math.Ceiling(12 * escala);
        int h = Math.Min((int)Math.Ceiling(alto * escala) + MarcoAlto(nativa), area.Height - 2 * m);   // nunca más alta que la pantalla
        int x = area.X + (area.Width - w) / 2, y = area.Y + (area.Height - h) / 2;

        // Lugares ocupados por las otras ventanas (esquina de arriba a la izquierda)
        var ocupados = (otras ?? [])
            .Select(Nativa).OfType<Microsoft.UI.Xaml.Window>()
            .Where(n => n != nativa && n.AppWindow.IsVisible && n.AppWindow.Position.X > -10000)
            .Select(n => n.AppWindow.Position).ToList();
        int paso = (int)Math.Ceiling(32 * escala);
        // Se compara solo la X: centradas, las de distinto alto quedan a distinta altura pero se tapan igual.
        // Cada una baja 32 desde el borde de arriba de la anterior, así se ven los encabezados escalonados.
        for (int i = 1; i <= 10; i++)
        {
            var debajo = ocupados.Where(p => Math.Abs(p.X - x) < paso / 2).Select(p => (int?)p.Y).FirstOrDefault();
            if (debajo is null) break;                              // lugar libre
            int cx = x + paso;
            if (cx + w > area.X + area.Width - m) break;            // ya no entra a la derecha: queda en la última
            x = cx;
            y = Math.Max(area.Y + m, Math.Min(debajo.Value + paso, area.Y + area.Height - m - h));   // si es muy alta, solo se corre a la derecha
        }

        appWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(x, y, w, h));
    }

    /// <summary>
    /// Cambia el alto sin mover la ventana (queda donde el usuario la dejó). Unidades de MAUI.
    /// Nunca más alta que la pantalla; si al crecer se pasa del borde de abajo, sube lo justo.
    /// </summary>
    public static void CambiarAlto(Microsoft.Maui.Controls.Window ventana, double alto)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;
        var appWindow = nativa.AppWindow;
        var area = AreaTrabajo(nativa);
        double escala = VentanaWidget.Escala(nativa);
        int m = (int)Math.Ceiling(12 * escala);
        int h = Math.Min((int)Math.Ceiling(alto * escala) + MarcoAlto(nativa), area.Height - 2 * m);

        var pos = appWindow.Position;
        int y = Math.Max(area.Y + m, Math.Min(pos.Y, area.Y + area.Height - m - h));
        appWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(pos.X, y, appWindow.Size.Width, h));
    }

    /// <summary>La ventana de Windows que tiene el foco ahora (de cualquier app).</summary>
    public static IntPtr VentanaConFoco() => GetForegroundWindow();

    /// <summary>
    /// La ventana se muestra y recibe clics, pero no se activa: el teclado sigue en la app que se estaba usando.
    /// Es el estilo de los avisos flotantes de Windows (WS_EX_NOACTIVATE).
    /// </summary>
    public static void NoActivar(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(nativa);
        const int GWL_EXSTYLE = -20;
        const long WS_EX_NOACTIVATE = 0x08000000;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, (IntPtr)((long)GetWindowLongPtr(hwnd, GWL_EXSTYLE) | WS_EX_NOACTIVATE));
    }

    /// <summary>Si una ventana nuestra se activó igual (MAUI la activa al abrirla), el foco vuelve a donde estaba.</summary>
    public static void DevolverFoco(IntPtr anterior)
    {
        // Solo a una ventana visible: devolvérselo a una oculta (el semáforo cerrado) la vuelve a mostrar
        if (anterior != IntPtr.Zero && GetForegroundWindow() != anterior && IsWindowVisible(anterior))
            SetForegroundWindow(anterior);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    /// <summary>True si la ventana es la que tiene el foco en Windows.</summary>
    public static bool EsPrimerPlano(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        return nativa is not null && GetForegroundWindow() == WinRT.Interop.WindowNative.GetWindowHandle(nativa);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    public static void Mostrar(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;
        nativa.AppWindow.Show();
        nativa.Activate();
        // Activate() no siempre la trae al frente cuando se abre desde la bandeja: sin el foco real,
        // el clic afuera no la oculta. El clic en el ícono de la bandeja habilita a la app a tomar el foco.
        SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(nativa));
        // Si estaba oculta (cubierta), se ve recién cuando dibujó: sin pantallazo
        if (nativa.AppWindow.Position.X > -10000) VentanaWidget.DescubrirCuandoDibuje(nativa);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);

    /// <summary>La cubre (sin animación de cierre ni fondo blanco) justo antes de cerrarla.</summary>
    public static void CubrirParaCerrar(Microsoft.Maui.Controls.Window ventana)
    {
        if (Nativa(ventana) is { } nativa) VentanaWidget.Cubrir(nativa);
    }

    public static void Ocultar(Microsoft.Maui.Controls.Window ventana)
    {
        var nativa = Nativa(ventana);
        if (nativa is null) return;
        nativa.AppWindow.Hide();
        VentanaWidget.Cubrir(nativa);   // la próxima vez que se muestre, sin pantallazo
    }

    public static bool EstaVisible(Microsoft.Maui.Controls.Window ventana) => Nativa(ventana)?.AppWindow.IsVisible ?? false;
}
