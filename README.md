# Monitor de equipos – Widget de escritorio (.NET MAUI)

Rediseño del widget de monitoreo. Incluye todas las pantallas funcionando con datos de ejemplo:

1. **Ícono en la bandeja** (junto al reloj) con el logo coloreado según el peor estado.
2. **Notificación** de incidente nuevo: "De Widget" (propia) o "De Windows" (nativa).
3. **Semáforo con lista de equipos** (se abre con clic en el ícono de la bandeja).
4. **Detalle del equipo** (desde la lista o la notificación).
5. **Configuración** (desde el engranaje del semáforo).

## Requisitos
- Windows 10 (1809 o superior) o Windows 11.
- Visual Studio 2022 actualizado o Visual Studio 2026, con la carga de trabajo **Desarrollo de interfaz de usuario de aplicaciones multiplataforma .NET (.NET MAUI)**.
- SDK de **.NET 10**.

## Cómo probarlo
1. Abrir `WidgetMonitor.csproj` en Visual Studio.
2. Elegir **Windows Machine** como destino y ejecutar (F5).
3. No se abre ninguna ventana: aparece el **ícono en la bandeja** (junto al reloj, puede estar dentro de la flechita "^"). Con los datos de ejemplo se ve en rojo porque hay equipos no operativos.
4. Clic en el ícono → **semáforo**. Clic en una luz → lista de equipos a la izquierda. Clic en un equipo → **detalle**.
5. A los 15 segundos de iniciar llega un **incidente de ejemplo** y aparece la notificación en la esquina.
6. Engranaje del semáforo → **configuración** (probar el tipo de notificación y el tema).

## Estructura
| Carpeta | Contenido |
|---|---|
| `Models/` | Equipo, Incidente, Hopper, EstadoOperativo, TipoObjeto (TOM) |
| `Services/` | `IMonitorService` (contrato) y `MonitorServiceDemo` (datos de ejemplo), `GestorVentanas`, notificadores, preferencias del usuario |
| `ViewModels/` | Lógica de pantalla (CommunityToolkit.Mvvm) |
| `Views/` | `SemaforoPage`, `DetalleEquipoPage`, `IncidenteFila`, `NotificacionPage`, `ConfiguracionPage` |
| `Helpers/` | Colores derivados del estado, formatos (moneda, duración), trazos de íconos |
| `Converters/` | Texto según luminosidad, trazo → Geometry, porcentaje → tamaño |
| `Resources/Styles/` | Colores de los temas claro y oscuro y medidas de Windows 11 |
| `Platforms/Windows/` | Ventana sin barra de título, Acrylic y siempre visible; ubicación junto al reloj; ícono de la bandeja y su generador |

## Decisiones de diseño ya tomadas
- **Colores de estado configurables:** llegan como hexadecimal desde el servicio. El tono suave, el color del texto y el contraste se calculan con `ColorHelper`; no hay rojos o verdes fijos.
- **Texto sobre color:** blanco u oscuro según la luminosidad del color (`ColorATextoConverter`).
- **Medidas de Windows 11:** radios 8 (ventanas) y 4 (tarjetas y botones); textos 12/14/18/20/28; fuente Segoe UI Variable.
- **Acrylic:** la página es transparente y la ventana usa `DesktopAcrylicBackdrop`. Si el equipo no lo soporta, se ve un fondo sólido.
- **Efectivo:** solo para ATM y TAS y si el usuario tiene permiso (`ConfiguracionGeneral.PermisoEfectivo`).
- **Descargo:** clic en el incidente → entra el botón desde la derecha → formulario con Cancelar/Enviar. El texto no se muestra después de enviarlo. Se habilita con `ConfiguracionGeneral.PermiteDescargo`.
- **Modo compacto:** clic en el ícono del TOM. La ventana ajusta su alto y recuerda el último modo.

## Decisiones de las pantallas nuevas
- **Ícono de la bandeja:** `GeneradorIconoBandeja` dibuja el logo por código. La lupa queda negra; los rayos y el interior toman el color del peor estado, y el pulso va en blanco. No hay una imagen por color, y el ícono anterior se libera al reemplazarlo. La primera vez la app lo deja fijo junto al reloj (`PromocionIconoBandeja`, Windows 11); si el usuario después lo pasa a la flechita "^", se respeta. En Windows 10, o si una actualización cambia la clave del registro, queda en "^" y se puede fijar a mano o por política de dominio (GPO).
- **Semáforo y lista:** son dos paneles flotantes separados. El semáforo queda anclado abajo a la derecha y la lista se abre en su propio panel, a la izquierda, alineada abajo. Los dos se ocultan al hacer clic afuera, como los menús flotantes de Windows.
- **Notificación:** la implementación se elige en cada aviso según la preferencia, así el cambio aplica al instante. La "De Widget" se pausa con el mouse encima.
- **Configuración:** cada cambio se guarda y aplica al instante, sin botón Guardar. El sonido y el inicio con Windows son generales, del administrador y el instalador, no del usuario.

## Para revisar en la primera prueba
- **H.NotifyIcon:** revisar que la versión del paquete y los métodos usados (`ForceCreate`, `UpdateIcon`, `LeftClickCommand`) coincidan con la versión instalada; cambian entre versiones.
- **Notificaciones de Windows:** `AppNotificationManager.Register()` en una app sin empaquetar requiere Windows App SDK 1.3 o superior; MAUI con .NET 10 ya lo trae.
- Que el fondo Acrylic se vea detrás de las páginas transparentes. Si se ve sólido, revisar que el contenedor raíz de MAUI no esté pintando un fondo.
- Que las ventanas se puedan arrastrar sin barra de título. Puede hacer falta definir una zona de arrastre con `SetTitleBar`.
- El ajuste automático del alto de las ventanas al desplegar o compactar.

## Pendientes
1. Implementación real de `IMonitorService` (servicio de NetController), incluido el envío de descargos y los eventos de incidente nuevo y cambio de estados.
2. Reemplazar los íconos provisorios por los de la app del celular (TOM) y Fluent UI System Icons (genéricos).
3. Sonido de la notificación "De Widget", según la configuración general.
4. Instalador: registro del inicio automático con Windows para todos los usuarios del equipo.
5. Menú del clic derecho en el ícono de la bandeja, si hace falta.
