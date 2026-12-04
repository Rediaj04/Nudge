# Nudge

Autoclicker de escritorio para Windows: ligero, portable y multi-idioma. Pensado para uso personal.

## Características

- Intervalo configurable en horas, minutos, segundos y milisegundos.
- Botón izquierdo, derecho o medio; clic simple o doble.
- Repeticiones ilimitadas o limitadas a un número de clics.
- Posición fija opcional, con captura del cursor en 3 segundos.
- Atajo global **F6** para iniciar/detener, incluso con la ventana minimizada.
- Se minimiza a la bandeja del sistema.
- Recuerda la configuración entre sesiones.
- Interfaz en 12 idiomas: español, inglés, chino, portugués (Brasil), francés, alemán, italiano, ruso, japonés, coreano, árabe e hindi.
- Un único `.exe` autocontenido: no requiere instalar .NET.

## Uso

1. Ajusta el intervalo y las opciones.
2. Pulsa **INICIAR (F6)** o la tecla **F6** desde cualquier ventana.
3. Pulsa **F6** de nuevo para detener.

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
| `Localization.cs` | Carga de traducciones embebidas |
| `Localization/*.json` | Cadenas por idioma |

## Alcance

Nudge automatiza clics localmente. No incluye persistencia, ocultamiento ante antivirus ni evasión de anti-cheat. Úsalo solo donde esté permitido; en juegos en línea suele violar los términos del servicio.

## Licencia

Uso personal.
