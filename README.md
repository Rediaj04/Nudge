# Nudge

Autoclicker de escritorio para Windows: ligero, portable y multi-idioma. Pensado para uso personal.

## Características

- Intervalo configurable en horas, minutos, segundos y milisegundos.
- Botón izquierdo, derecho o medio; clic simple, doble o triple.
- Repeticiones ilimitadas o limitadas a un número de clics.
- **Múltiples puntos de clic**: añade los que quieras y se recorren en orden. Sin puntos, hace clic donde esté el cursor.
- **Atajo global configurable** (por defecto **F6**) para iniciar/detener, incluso con la ventana minimizada.
- **Tema claro u oscuro**, con detección automática del tema de Windows.
- Se minimiza a la bandeja del sistema.
- Recuerda la configuración entre sesiones.
- Interfaz en 12 idiomas: español, inglés, chino, portugués (Brasil), francés, alemán, italiano, ruso, japonés, coreano, árabe e hindi.
- Un único `.exe` autocontenido: no requiere instalar .NET.

## Capturas

| Modo claro | Modo oscuro |
| --- | --- |
| ![Nudge en modo claro](docs/light.png) | ![Nudge en modo oscuro](docs/dark.png) |

## Uso

1. Ajusta el intervalo y las opciones.
2. Para usar varios puntos: pulsa **Añadir (3 s)**, mueve el cursor al lugar deseado y espera la cuenta atrás. Repite para cada punto; se harán clic en orden.
3. Cambia el atajo pulsando el botón del atajo y luego la combinación de teclas.
4. Pulsa **INICIAR (F6)** o tu atajo desde cualquier ventana.
5. Pulsa el atajo de nuevo para detener.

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
| `MainForm.cs` | Interfaz y lógica de la ventana |
| `ClickerEngine.cs` | Hilo de clics con temporización estable |
| `Native.cs` | `SendInput`, `RegisterHotKey` y cursor |
| `Theme.cs` | Paletas del modo claro y oscuro |
| `SelectorButton.cs` | Selectores desplegables temáticos |
| `Localization.cs` | Carga de traducciones embebidas |
| `Localization/*.json` | Cadenas por idioma |

## Alcance

Nudge automatiza clics localmente. No incluye persistencia, ocultamiento ante antivirus ni evasión de anti-cheat. Úsalo solo donde esté permitido; en juegos en línea suele violar los términos del servicio.

## Licencia

Uso personal.
