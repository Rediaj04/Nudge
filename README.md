# Nudge

**Español** · [English](README.en.md)

[![build](https://github.com/Rediaj04/Nudge/actions/workflows/build.yml/badge.svg)](https://github.com/Rediaj04/Nudge/actions/workflows/build.yml)
[![release](https://img.shields.io/github/v/release/Rediaj04/Nudge?label=release)](https://github.com/Rediaj04/Nudge/releases/latest)
[![downloads](https://img.shields.io/github/downloads/Rediaj04/Nudge/total)](https://github.com/Rediaj04/Nudge/releases)
[![license](https://img.shields.io/github/license/Rediaj04/Nudge)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)](#)

<img src="docs/logo.png" width="96" alt="Nudge" />

Automatizador de escritorio para Windows: ligero, portable y multi-idioma. Código abierto bajo licencia MIT.

Tiene cuatro páginas: **Clic**, **Macros**, **Color** y **Perfiles**.

## Características

- Intervalo configurable en horas, minutos, segundos y milisegundos.
- Botón izquierdo, derecho o medio; clic simple, doble, triple o **mantener pulsado**.
- Repeticiones ilimitadas o limitadas a un número de clics.
- **Múltiples puntos de clic**: añade los que quieras y se recorren en orden. Sin puntos, hace clic donde esté el cursor.
- **Grabador de macros**: graba movimientos, clics y teclado; los reproduce con velocidad, repeticiones o **bucle infinito**. Incluye **cuenta atrás de 3 s**, **exportar/importar** (`.nudge` o JSON), **progreso en vivo** y **parada de emergencia** con Pausa o ScrollLock.
- **Clic por color continuo**: elige una zona, un color y una tolerancia; escanea y hace clic cada vez que aparece (o se detiene al encontrar).
- **Perfiles**: guarda y carga configuraciones completas (clic, macro, color y puntos).
- **Modos simultáneos**: clic, macros y color pueden ejecutarse a la vez.
- **Segundo plano**: minimizar es normal; la **X** oculta a la bandeja con un aviso.
- **Atajo global configurable** (por defecto **F6**) para iniciar/detener, incluso minimizado.
- **Tema claro, oscuro o automático** (sigue el tema de Windows en vivo).
- **Barra de título personalizada** con logo, versión y controles propios (minimizar/cerrar), arrastrable.
- **Interfaz redimensionable** arrastrando el vértice inferior derecho (tamaño mínimo 920×676).
- **Perfil automático**: carga el último perfil usado al abrir y lo mantiene sincronizado al cerrar.
- **Icono de bandeja adaptado**: N a 16–24 px y logo completo a 32+ px.
- **Clic izquierdo en la bandeja** abre la ventana; clic derecho muestra el menú.
- **Aviso flotante** al ocultar, con el logo grande y acceso directo para abrir.
- **Recuerda el tamaño y la posición** de la ventana y la configuración entre sesiones.
- **Instancia única**: abrir de nuevo Nudge restaura la ventana que ya está en la bandeja.
- **Mantenimiento desde la bandeja**: abrir la carpeta de datos y restablecer ajustes con confirmación.
- **Registro de errores** en `%APPDATA%\Nudge\logs` para diagnosticar fallos.
- Interfaz multi-idioma: español, inglés, chino, portugués, francés, alemán, italiano, ruso, japonés, coreano, árabe e hindi.
- Un único `.exe` autocontenido: no requiere instalar .NET.

## Capturas

| Clic | Macros |
| --- | --- |
| ![Página de clic](docs/click.png) | ![Página de macros](docs/macros.png) |

| Color | Perfiles |
| --- | --- |
| ![Página de color](docs/color.png) | ![Página de perfiles](docs/profiles.png) |

| Acerca de |
| --- |
| ![Página de créditos](docs/about.png) |

## Uso

### Clic
1. Ajusta el intervalo, el botón y el tipo (simple, doble, triple o mantener).
2. Para varios puntos: usa **Añadir con clic** y haz clic en el lugar, o **Añadir (3 s)** y espera la cuenta atrás. Se harán clic en orden.
3. Cambia el atajo pulsando el botón del atajo y luego la combinación.
4. Pulsa **INICIAR** o el atajo global para empezar o detener.

### Macros
1. Pulsa **Grabar** para empezar al instante o **Grabar (3 s)** para tener tiempo de cambiar a la ventana objetivo.
2. Pulsa **Detener** para terminar. Los clics sobre la ventana de Nudge se ignoran.
3. Ajusta repeticiones (o marca **∞**), velocidad y pulsa **Reproducir**. Verás una insignia con la vuelta actual y el progreso.
4. Usa **Exportar** e **Importar** para guardar la macro en `.nudge` o JSON y compartirla.
5. **Pausa** o **ScrollLock** detienen todo al instante, incluso durante una grabación o reproducción.

### Color
1. Elige la zona con **Seleccionar zona** (arrastra en pantalla) o **Pantalla completa**.
2. Pulsa **Elegir color** para un cuentagotas por clic, o **Elegir color (3 s)** para tomarlo con cuenta atrás.
3. Ajusta la tolerancia y el intervalo de escaneo.
4. Pulsa **INICIAR**. Con **Detener al encontrar** desmarcado, seguirá escaneando y hará clic cada vez que el color aparezca.

### Perfiles
1. Configura lo que quieras guardar.
2. Pulsa **Guardar actual** y ponle un nombre.
3. Para recuperarlo, selecciónalo y pulsa **Cargar**.

> Minimizar deja la ventana en la barra de tareas. La **X** la oculta en la bandeja y muestra un aviso; para cerrarla del todo usa **Salir** en el icono de la bandeja.

## Descarga

La última versión está en [Releases](https://github.com/Rediaj04/Nudge/releases/latest). Descarga `Nudge.exe` y ejecútalo: no requiere instalación ni .NET.

> Al ser un ejecutable sin firma digital, Windows puede mostrar el aviso de SmartScreen. Usa **Más información → Ejecutar de todas formas**.

## Compilar

Requiere el SDK de .NET 10.

```powershell
./build.ps1
```

El ejecutable portable queda en `dist/Nudge.exe`.

## Tests

```powershell
dotnet test tests/Nudge.Tests/Nudge.Tests.csproj
```

Cubren la integridad de las 12 traducciones, comparación de color, tiempos de macros, colocación de la ventana en pantalla, migración del tema y serialización de ajustes. La CI ejecuta **Build + Test** en cada push y pull request.

## Contribuir

Abre un [issue](https://github.com/Rediaj04/Nudge/issues) o un pull request. Si envías código, ejecuta antes los tests y mantén el estilo del proyecto.

## Estructura

| Archivo | Contenido |
| --- | --- |
| `MainForm.cs` | Shell, barra lateral, ajustes e i18n |
| `MainForm.Macros.cs` | Página de macros |
| `MainForm.Color.cs` | Página de clic por color |
| `MainForm.Profiles.cs` | Página de perfiles |
| `MainForm.About.cs` | Página de créditos y contribución |
| `ClickerEngine.cs` | Motor de clics (simple/doble/triple/hold y puntos) |
| `MacroEngine.cs` | Hooks globales y reproducción de macros |
| `MacroFile.cs` | Exportar/importar macros (`.nudge` o JSON) |
| `MacroTimeline.cs` | Duración estimada y progreso de macros |
| `MacroActivityBadge.cs` | Indicador animado de grabación/reproducción |
| `ColorEngine.cs` | Captura y búsqueda de color en pantalla |
| `ColorPickerForm.cs` | Cuentagotas a pantalla completa |
| `PointPickerForm.cs` | Selector de punto a pantalla completa |
| `RegionSelectorForm.cs` | Selector de zona a pantalla completa |
| `Models.cs` | Ajustes, perfiles y diálogo de nombre |
| `Native.cs` | `SendInput`, teclado, cursor y atajo global |
| `Theme.cs` | Paletas del modo claro y oscuro |
| `ThemeModeResolver.cs` | Claro/oscuro/automático y migración del tema |
| `WindowPlacement.cs` | Mantiene la ventana visible dentro de la pantalla |
| `ColorMatch.cs` | Comparación de color con tolerancia |
| `MacroTiming.cs` | Retardos de macros según la velocidad |
| `Log.cs` | Registro de errores en AppData |
| `SelectorButton.cs` | Selectores desplegables temáticos |
| `Localization.cs` | Carga de traducciones embebidas |
| `Localization/*.json` | Cadenas por idioma |
| `tests/Nudge.Tests` | Pruebas automáticas (xUnit) |

## Alcance

Nudge automatiza acciones localmente. No incluye ocultamiento ante antivirus ni evasión de anti-cheat. Úsalo solo donde esté permitido; en juegos en línea suele violar los términos del servicio.

## Licencia

MIT © 2026 Rediaj04. Puedes usar, modificar y compartir el proyecto libremente, siempre que mantengas el aviso de copyright y la licencia. Si te sirve, menciona el proyecto con un enlace al repo. ¡Gracias!
