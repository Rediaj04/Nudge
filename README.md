# Nudge

Automatizador de escritorio para Windows: ligero, portable y multi-idioma. Pensado para uso personal.

Tiene cuatro páginas: **Clic**, **Macros**, **Color** y **Perfiles**.

## Características

- Intervalo configurable en horas, minutos, segundos y milisegundos.
- Botón izquierdo, derecho o medio; clic simple, doble, triple o **mantener pulsado**.
- Repeticiones ilimitadas o limitadas a un número de clics.
- **Múltiples puntos de clic**: añade los que quieras y se recorren en orden. Sin puntos, hace clic donde esté el cursor.
- **Grabador de macros**: graba ratón y teclado con hooks globales y las reproduce con velocidad y repeticiones.
- **Clic por color**: elige una zona, un color y una tolerancia; hace clic cuando el color aparece.
- **Perfiles**: guarda y carga configuraciones completas (clic, macro, color y puntos).
- **Atajo global configurable** (por defecto **F6**) para iniciar/detener, incluso minimizado.
- **Tema claro u oscuro**, con detección automática del tema de Windows.
- Se minimiza a la bandeja del sistema.
- Recuerda la configuración entre sesiones.
- Interfaz multi-idioma (español, inglés, chino, portugués, francés, alemán, italiano, ruso, japonés, coreano, árabe e hindi).
- Un único `.exe` autocontenido: no requiere instalar .NET.

## Capturas

| Clic | Macros |
| --- | --- |
| ![Página de clic](docs/click.png) | ![Página de macros](docs/macros.png) |

| Color | Perfiles |
| --- | --- |
| ![Página de color](docs/color.png) | ![Página de perfiles](docs/profiles.png) |

## Uso

### Clic
1. Ajusta el intervalo, el botón y el tipo (simple, doble, triple o mantener).
2. Para varios puntos: usa **Añadir con clic** y haz clic en el lugar, o **Añadir (3 s)** y espera la cuenta atrás. Se harán clic en orden.
3. Cambia el atajo pulsando el botón del atajo y luego la combinación.
4. Pulsa **INICIAR** o el atajo global para empezar o detener.

### Macros
1. Pulsa **Grabar** y haz las acciones que quieras registrar.
2. Pulsa **Detener** para terminar la grabación.
3. Ajusta repeticiones y velocidad y pulsa **Reproducir**.

### Color
1. Elige la zona con **Seleccionar zona** (arrastra en pantalla) o **Pantalla completa**.
2. Pulsa **Elegir color**, haz clic sobre el color que quieras tomar (Esc cancela).
3. Ajusta la tolerancia y el intervalo de escaneo.
4. Pulsa **INICIAR**; hará clic en la primera coincidencia.

### Perfiles
1. Configura lo que quieras guardar.
2. Pulsa **Guardar actual** y ponle un nombre.
3. Para recuperarlo, selecciónalo y pulsa **Cargar**.

## Descarga

La última versión está en [Releases](https://github.com/Rediaj04/Nudge/releases/latest). Descarga `Nudge.exe` y ejecútalo: no requiere instalación ni .NET.

> Al ser un ejecutable sin firma digital, Windows puede mostrar el aviso de SmartScreen. Usa **Más información → Ejecutar de todas formas**.

## Compilar

Requiere el SDK de .NET 10.

```powershell
./build.ps1
```

El ejecutable portable queda en `dist/Nudge.exe`.

## Estructura

| Archivo | Contenido |
| --- | --- |
| `MainForm.cs` | Shell, barra lateral, ajustes e i18n |
| `MainForm.Macros.cs` | Página de macros |
| `MainForm.Color.cs` | Página de clic por color |
| `MainForm.Profiles.cs` | Página de perfiles |
| `ClickerEngine.cs` | Motor de clics (simple/doble/triple/hold y puntos) |
| `MacroEngine.cs` | Hooks globales y reproducción de macros |
| `ColorEngine.cs` | Captura y búsqueda de color en pantalla |
| `RegionSelectorForm.cs` | Selector de zona a pantalla completa |
| `Models.cs` | Ajustes, perfiles y diálogo de nombre |
| `Native.cs` | `SendInput`, teclado, cursor y atajo global |
| `Theme.cs` | Paletas del modo claro y oscuro |
| `SelectorButton.cs` | Selectores desplegables temáticos |
| `Localization.cs` | Carga de traducciones embebidas |
| `Localization/*.json` | Cadenas por idioma |

## Alcance

Nudge automatiza acciones localmente. No incluye ocultamiento ante antivirus ni evasión de anti-cheat. Úsalo solo donde esté permitido; en juegos en línea suele violar los términos del servicio.

## Licencia

Uso personal.
