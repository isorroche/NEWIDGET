# CLAUDE.md — Monitor de equipos (widget de escritorio)

Contexto para Claude Code. Resume las decisiones tomadas durante el diseño del widget con Nacho (SYSASAP).
Antes de cambiar algo de diseño o comportamiento, revisar esta lista: casi todo ya fue discutido y acordado.

## Qué es

Rediseño del widget de escritorio de **NetController** (SYSASAP) que monitorea equipos de bancos.
El widget actual está en Windows Forms con un look antiguo; se rehace en **.NET MAUI** (decisión de la empresa).

- Monitorea **TOM** (tipos de objeto monitoreado): **ATM, TAS, grupos electrógenos, UPS y paneles solares**. No solo cajeros.
- Los datos (estado operativo, incidentes, efectivo) vienen del servicio de NetController.
- La app móvil hermana es **NCDroid** (Xamarin.Forms). El widget debe sentirse de la misma familia.
- Diseño visual de referencia (lienzo con todas las pantallas): https://claude.ai/artifact/RgdAu866gKK2dfh6JgZXfL

## Stack y entorno

- **.NET 10**, .NET MAUI, **solo Windows** (`net10.0-windows10.0.19041.0`). No se apunta a Mac ni a móvil: todo lo que hace que se comporte como widget es específico de Windows.
- App **sin empaquetar** (`WindowsPackageType=None`).
- Paquetes: `CommunityToolkit.Mvvm` (MVVM con source generators), `H.NotifyIcon.WinUI` (bandeja), `System.Drawing.Common` (dibujo del ícono de la bandeja).
- Destino: **Windows 11** (algunos puestos todavía en Windows 10, en migración). MAUI soporta desde Windows 10 1809.
- Nacho desarrolla en una **Mac con Parallels** (Windows 11 ARM64) y VS Code. Si algo falla solo en ARM64, tenerlo en cuenta.
- Compilar y ejecutar:
  ```
  dotnet build -f net10.0-windows10.0.19041.0
  dotnet run -f net10.0-windows10.0.19041.0
  ```

## Convenciones

- Código, comentarios, nombres de clases y textos de interfaz **en español** (rioplatense en los textos: "Ver detalle", "Escribir descargo…").
- **Textos de interfaz en dos idiomas** (español e inglés) en `Helpers/Textos.cs`: nunca escribir un texto fijo en una pantalla. En XAML `{h:T Clave}` (con `xmlns:h="clr-namespace:WidgetMonitor.Helpers"`); en código `Textos.T("Clave")` / `Textos.T("Clave", valor)`, y refrescar con `Textos.IdiomaCambiado` (las páginas que se cierran se desuscriben al desaparecer: una ventana cerrada no se puede medir y la app se caía). Lo que llega del servicio (estados, incidentes, sucursales) no se traduce. Importes y fechas mantienen el formato argentino en los dos idiomas.
- MVVM: un ViewModel por pantalla en `ViewModels/`, vistas en `Views/`, lógica de colores y formatos en `Helpers/`.
- Lo específico de Windows va en `Platforms/Windows/` (o con `#if WINDOWS`).
- `Services/MonitorServiceDemo` devuelve datos de ejemplo; la implementación real de `IMonitorService` está pendiente.

## Flujo de pantallas

1. **Ícono en la bandeja** (junto al reloj). Clic → semáforo. Al pasar el mouse muestra un resumen por estado.
2. **Notificación** al llegar un incidente. Clic → detalle del equipo.
3. **Semáforo con lista de equipos** (una sola ventana). Clic en una luz → la lista se despliega a la izquierda. Clic en un equipo → detalle.
4. **Detalle del equipo** (ventana aparte).
5. **Configuración** (engranaje del semáforo).

## Reglas de diseño (no cambiar sin consultar)

### Colores de estado
- Los grupos de estado operativo (No operativo, Parcialmente operativo, Operativo…) y **sus colores son configurables** en la herramienta principal y llegan del servicio como hexadecimal. **Nunca hardcodear rojo, amarillo o verde.**
- Todo se deriva del color recibido con `ColorHelper`: tono suave (`Tinte`), texto sobre el tono (`FrenteSobreTinte`) y **texto blanco u oscuro según luminosidad** (`TextoSobre`, luminancia WCAG, umbral 0,4). Aplica a notificación, números del semáforo, porcentajes, etc.
- Cada incidente trae el color de **su** estado operativo (punto de color y recuadro del incidente principal).

### Medidas de Windows 11 (Fluent)
- Fuente **Segoe UI Variable**.
- Radios: **8** en ventanas y paneles flotantes; **4** en tarjetas, botones e íconos.
- Texto: **12** secundario, **14** normal, **18–20** títulos, **28** importe destacado.
- Espaciado: **16** en bordes de ventana, **12** dentro de tarjetas y entre secciones, **8** entre controles.
- Fondo de ventanas con **Acrylic**; páginas transparentes y **tarjetas internas sólidas**. Se usa `AcrylicSiempreActivo` (no `DesktopAcrylicBackdrop`) para que se vea igual con o sin foco: el estándar se pone sólido y más claro cuando la ventana no está activa.
- Temas **claro y oscuro**; por defecto sigue a Windows en vivo.
- Los tamaños se definen una sola vez en `Resources/Styles/Styles.xaml`.

### Ícono de la bandeja (logo)
- Es el logo de la app (lupa con rayos y pulso), **no un cajero**: representa a la aplicación, no a un equipo.
- Toma el color del **peor estado** entre todos los equipos (prioridad del estado).
- Capas: **lupa negra** (aro y mango cónico, más ancho abajo); **rayos de largos distintos e interior de la lupa** con el color del estado; **pulso blanco**. Sin fondo ni contorno blanco en el mango.
- Se genera por código (`GeneradorIconoBandeja`), no hay una imagen por color. Liberar el ícono anterior al reemplazarlo.
- **Siempre visible junto al reloj** (no en la flechita "^"): `PromocionIconoBandeja` pone `IsPromoted=1` en `HKCU\Control Panel\NotifyIconSettings\<id>` (Windows 11, clave no documentada). Solo la primera vez por ruta del .exe, para respetar si el usuario después lo saca. Alternativa para los bancos: el mismo valor por GPO.

### Notificación
- Dos tipos, a elección del usuario en Configuración:
  - **"De Widget"** (por defecto): ventana propia en la esquina inferior derecha. **Toda la tarjeta con el color del estado.** Barra de tiempo restante **translúcida**. Se pausa con el mouse encima. Se ve aunque Windows esté en "No molestar".
  - **"De Windows"**: notificación nativa; queda en el centro de notificaciones.
- **No le quita el foco** a la app que el usuario está usando (`WS_EX_NOACTIVATE` + devolver el foco + al frente sin activar, en `GestorVentanas.AbrirNotificacion`), así tampoco cierra el semáforo.
- **Opción "Mantener en pantalla"** (Configuración): sin barra de tiempo; queda hasta que el usuario la abre o la cierra. El encabezado pasa de "Nuevo incidente · ahora" a "· hace 5 min".
- **Varias notificaciones se apilan** (la más nueva abajo, junto al reloj; 12 de separación); al cerrarse una, las de arriba bajan. Máximo 4: si llega otra, se cierra la más vieja (el incidente sigue en el semáforo y el ícono). `GestorVentanas.ReubicarNotificaciones`.
- Si el semáforo o la configuración están abiertos, la pila va **encima** del panel; si ahí no entra, a su **izquierda**, alineada abajo.
- Muestra equipo, sucursal e incidente con el ícono del TOM. **No** muestra imágenes por tipo de incidente: las fallas son dinámicas (se crean en la herramienta principal).

### Semáforo y lista
- **Dos paneles flotantes separados** (dos ventanas, cada una con su Acrylic y bordes redondeados): el semáforo anclado **abajo a la derecha** (junto al reloj) y la lista a su izquierda, con 12 de separación y **alineada abajo** con el semáforo. Comparten `SemaforoViewModel`; `GestorVentanas` los coordina.
- Se ocultan los dos al hacer clic afuera (pasar de un panel al otro no cuenta). El estado "abierto" lo lleva `GestorVentanas`, no Windows (la ventana arranca oculta pero Windows la da por visible y activa).
- Semáforo: luces con la cantidad de equipos por grupo; luz **apagada** (borde punteado) si hay 0. Carcasa gris de 64 de ancho.
- La **franja de selección nace en la mitad de la luz** y se extiende hacia la derecha (sin flechitas).
- Sin título arriba. **Pie**: "N equipos en total", "Última actualización" y engranaje de configuración.
- Lista: encabezado con el color del estado, cantidad y X para cerrar. Filas: ícono del TOM en el tono del estado, código, duración, sucursal, incidente. A la derecha un **ícono de ojo** (no flecha), porque el detalle se abre en otra ventana.

### Detalle del equipo
- **Una sola ventana por equipo**: si ese equipo ya está abierto (desde el semáforo, la lista o una notificación), se trae al frente donde y como estaba, sin abrir otra (`GestorVentanas.AbrirDetalle`). Equipos distintos sí pueden estar abiertos a la vez y se abren **en cascada**: si el lugar del centro ya lo ocupa otro detalle, el nuevo se corre 32 a la derecha y queda 32 más abajo que el borde de arriba de ese, así se ven los encabezados escalonados (`UbicacionVentana.Centrar` con las otras ventanas; compara solo la X porque, centradas, las de distinto alto quedan a distinta altura). Hasta 10 pasos o hasta el borde derecho.
- Se abre **centrado en la pantalla** y se puede **arrastrar desde el encabezado** (margen de arriba, código, sucursal, dirección); la X sigue siendo botón (`VentanaWidget.DefinirZonaArrastre`). El recuadro del TOM hace las dos cosas: clic alterna el modo compacto, apretar y mover arrastra (`VentanaWidget.ArrastrarTambienDesde`, arrastre propio porque una zona de arrastre de Windows se come el clic). Para probarlo con mouse sintético usar `mouse_event` con MOVE: `SetCursorPos` no genera eventos de movimiento y el arrastre no arranca. Al cambiar de alto (compacto, desplegables) queda donde el usuario lo dejó.
- La configuración se abre abajo a la derecha, junto al reloj.
- **Ninguna ventana es más alta que el área de trabajo** (pantalla sin barra de tareas, menos 12 arriba y abajo): `UbicacionVentana` limita el alto en `AnclarAbajoDerecha`, `Centrar` y `CambiarAlto`. Detalle, Configuración y lista tienen el encabezado fijo y el resto en un `ScrollView` (`Grid RowDefinitions="Auto,*"`). Si al crecer el detalle se pasa del borde de abajo, sube lo justo; si no, queda donde el usuario lo dejó.
- El borde de Windows le quita al contenido 13 de ancho y 6,5 de alto (a 100 %): los altos que se piden son del contenido y `UbicacionVentana` les suma el borde; el contenido se mide con `UbicacionVentana.AnchoContenido` (si no, los textos largos ocupan una línea más de lo calculado y el pie queda tapado). Configuración toma además el alto que pide el contenido nativo, porque los RadioButton de WinUI son más altos de lo que mide MAUI.
- Todas las ventanas nacen **fuera de la pantalla** (`X = Y = -32000`) y se ven recién cuando tienen su tamaño y lugar final: si no, Windows las muestra un instante en su posición por defecto.
- **Sin pantallazo al abrir**: las ventanas nacen "cubiertas" (cloak de DWM, `VentanaWidget.Cubrir`) y se descubren cuando ya dibujaron (`DescubrirCuandoDibuje`: al llegar a su lugar o en `UbicacionVentana.Mostrar`); `Ocultar` las vuelve a cubrir, y `GestorVentanas.Cerrar` las cubre antes de cerrarlas (si no, al cerrar se ve blanca y se desvanece). Toda ventana se cierra con `GestorVentanas.Cerrar`. Si no, Windows pinta la ventana de blanco ~50 ms antes del primer cuadro. El Acrylic toma el tema de la app (`Application.RequestedTheme`), no el de la ventana: recién creada es clara y el Acrylic se fundía de claro a oscuro.
- **Encabezado**: recuadro de 68 con el **ícono del TOM** (ícono grande, trazo fino) en el tono del estado; código, sucursal y dirección con íconos; solo **X** para cerrar (sin minimizar ni cambio de tema).
- **Modo compacto**: clic en el recuadro del TOM → queda solo el encabezado. Tooltip "Minimizar" / "Mostrar detalle completo". La ventana ajusta su alto. **No se recuerda**: cada detalle se abre completo (decisión de Nacho; antes se guardaba).
- **Franja de estado**: punto + nombre del grupo. Sin textos aclaratorios.
- **Incidentes**:
  - Con uno solo: sin rótulo y sin botón.
  - Con varios: rótulo "INCIDENTE PRINCIPAL" y botón "Ver N incidentes más" / "Ver 1 incidente más" / "Ocultar incidentes" ("más" porque se suman al principal, que ya se ve: "Ver 2 incidentes abiertos" se leía como 2 en total).
  - Inicio con fecha y hora + **duración** contra la hora actual ("2 d 5 h 18 min", "4 h 7 min", "35 min").
  - Sin etiqueta de prioridad: el primero es el principal.
  - **Nombres largos** (las fallas se crean en la herramienta principal): el principal va a 18 si entra en un renglón (hasta 22 letras) y a 15 si es más largo; principal y desplegados, **2 renglones como máximo** con "…" al final y el nombre completo al pasar el mouse (`IncidenteFila`). Así el recuadro del incidente no crece. La demo tiene uno largo en S1ABM002.
- **Descargo** (habilitable con `ConfiguracionGeneral.PermiteDescargo`, puede que el servicio aún no lo soporte):
  - Botón **oculto**: clic en la fila del incidente → la fila se corre 60 a la izquierda y entra desde la derecha un botón azul de 52 de ancho, **solo ícono** (globo con +), con el **alto completo de la fila**.
  - Clic en el botón → formulario debajo con placeholder "Escribir descargo…", **Cancelar** y **Enviar**.
  - Mientras el formulario está abierto, el clic en esa fila no vuelve a mostrar el botón.
  - **El texto enviado no se muestra después.**
- **Efectivo** (solo ATM/TAS y si el usuario tiene permiso; si no, no se muestra nada):
  - Columna izquierda: rótulo "EFECTIVO REMANENTE" (alineado con las letras A B C D), importe grande, "Dispensado $…" y "Total $…" **en importe, no en billetes**, y el botón "Ver detalle por hopper".
  - Columna derecha: barras verticales por hopper (24 × 64, letras **arriba**) y debajo la **barra del total** (22 de alto, % adentro, remanente sobre total cargado **en dinero**). Las bases del botón y de la barra del total quedan alineadas.
  - Por debajo del 25 % las barras se pintan en ámbar (umbral configurable).
  - Detalle por hopper desplegable: denominación, remanente de inicial (billetes), %, barra e importe remanente (negrita 16 en una columna de 108, a la derecha, **alineado abajo con la barra**); debajo, a lo ancho, "Inicial $…" y "Dispensado $…" en importe ("Inicial", como en la otra app de la empresa).
- Los dos botones desplegables (incidentes y hoppers) tienen **el mismo ancho fijo (196)**, texto a la izquierda y flecha a la derecha.

### Configuración (usuario)
- Sin botón Guardar: **cada cambio se aplica y guarda al instante**. Solo X para cerrar.
- Tipo de notificación: **"De Widget"** ("Propia del Widget. Se ve aunque Windows esté en 'No molestar'.") o **"De Windows"**.
- Tiempo en pantalla (5–60 s, solo para "De Widget") y opción **"Mantener en pantalla"** (indicador **redondo**, igual a los RadioButton de la pantalla: dibujado con dos `Ellipse` y el acento de Windows, porque la casilla nativa es cuadrada; se activa y desactiva con clic en toda la fila) ("La notificación permanece visible hasta que el usuario la abra o la descarte."); marcada, el tiempo dice "Sin límite" y la barra se deshabilita (no se oculta, para que la ventana no cambie de alto).
- Una sola ventana de Configuración: si ya está abierta, se trae al frente.
- **Abierta desde el semáforo, no lo cierra**: pasar a Configuración no cuenta como clic afuera (`EsPanelActivo`), y al cerrarla (`GestorVentanas.CerrarConfiguracion`) se vuelve al semáforo, que sigue abierto. El foco se le pasa al semáforo **antes** de cerrar Configuración: después Windows ya se lo dio a otra app y no deja recuperarlo, y el semáforo se ocultaba. Si la lista estaba abierta, se cierra al abrir Configuración (es más ancha que el semáforo y la taparía en parte).
- **Idioma**: Español (por defecto) o English, en la tarjeta Apariencia a la **derecha del tema** (dos columnas, para que la ventana no sea tan alta; por eso en inglés "Según Windows" es "System default", que entra en una línea); cada opción con su propio nombre. Cambia al instante en todas las ventanas abiertas.
- Tema: Claro / Oscuro / Según Windows, **una debajo de la otra** (en fila "Según Windows" no entra: WinUI les da 120 de ancho mínimo a los RadioButton).
- Versión de la app al pie (`AppInfo.VersionString`), pegada a la última tarjeta.

### Lo que NO es configuración del usuario
- **Sonido**: configuración general (administrador). Idealmente viaja con los colores desde la herramienta principal.
- **Inicio con Windows**: fijo, lo registra el instalador o la política de dominio. La app no se debe poder cerrar del todo (las X solo cierran ventanas; el ícono sigue en la bandeja).

## Íconos
- Los íconos de TOM y los genéricos son **provisorios** (trazos en `Helpers/IconosTom.cs`, `Helpers/Trazos.cs` y `Styles.xaml`).
- Reemplazar los de TOM por los gráficos de la app del celular, y los genéricos por **Fluent UI System Icons**.

## Pendientes
1. **Primera prueba en Windows**: ya compila y corre (ARM64). Resuelto: API de `H.NotifyIcon` 2.3.0; barra de título de MAUI y Acrylic (MAUI 10 dibuja su propia barra `AppTitleBarContainer`, deja margen 32 y fondo sólido en `ContentGrid`: `VentanaWidget.OcultarBarraMaui` lo corrige buscando por nombre en el árbol visual); zona de arrastre invisible en los 32 de arriba que se comía los clics (`QuitarZonaArrastre`: `TitleBarHeightOption.Collapsed`). También resuelto: la notificación "De Widget" ya no toma el foco, y al iniciar la ventana oculta del semáforo devuelve el foco a la app que lo tenía. Falta revisar: arrastre de ventanas sin barra de título y ajuste automático de alto. Ojo en pruebas automáticas (UI Automation + `SetCursorPos`): el tooltip del ícono de la bandeja es una ventana de Explorer (`PopupHost`) justo encima del ícono que tapa el pie del semáforo mientras el cursor está en el ícono y ~9 s después de que se va; los clics en el engranaje se pierden. Sacar el cursor y esperar, o confirmarlo con un mouse real. `MonitorServiceDemo` manda 3 incidentes (a los 15, 20 y 25 s) para ver la pila.
2. Implementación real de `IMonitorService` (incluye envío de descargos y eventos de incidente nuevo y cambio de estados).
3. Íconos definitivos.
4. Sonido de la notificación "De Widget" según la configuración general.
5. Instalador con inicio automático para todos los usuarios.
6. Menú de clic derecho en el ícono de la bandeja, si hace falta.
