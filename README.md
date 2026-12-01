# MouseMover

**MouseMover** es una utilidad de escritorio portable, ligera y minimalista para **Windows 10 y Windows 11 (64 bits)** que mueve el cursor del ratón de forma automática, suave y aleatoria por toda la superficie visible de tus monitores.

Está diseñada para ser **segura y no intrusiva**: únicamente desplaza el puntero mediante las API nativas de Windows, sin realizar clics, pulsaciones de teclado, desplazamientos de rueda ni modificar la configuración del sistema.

---

## ¿Qué hace y qué NO hace?

| Sí hace | No hace |
| :--- | :--- |
| Mueve el cursor de forma suave y aleatoria | No hace clics (izquierdo, derecho ni doble clic) |
| Respeta múltiples monitores, resoluciones y DPI | No pulsa teclas ni mueve la rueda del ratón |
| Se pausa 5 s si detecta que mueves el ratón | No arrastra ventanas ni archivos |
| Se detiene al instante con `STOP` o `Ctrl + Alt + S` | No bloquea tu ratón ni teclado (`BlockInput`) |
| Funciona desde un único `.exe` portable (`dist/MouseMover.exe`) | No requiere instalación, .NET previo, Internet ni permisos de administrador |

---

## Interfaz y estados

La aplicación muestra una pequeña ventana flotante (`240 × 130` px escalable según el DPI) siempre visible sobre las ventanas normales (`TopMost`), posicionada inicialmente en la esquina inferior derecha respetando la barra de tareas y arrastrable desde su cabecera.

- **Cabecera**: Icono vectorial, título `MouseMover` y botón **`X`** para detener el movimiento y cerrar completamente la aplicación.
- **Botón `PLAY` (verde)**: Inicia el movimiento automático. Permanece deshabilitado mientras el movimiento está activo o si el atajo de emergencia no pudo registrarse.
- **Botón `STOP` (rojo)**: Detiene el movimiento de forma inmediata. Permanece deshabilitado cuando la aplicación está detenida.
- **Indicador de estado**:
  - ⚪ **Detenido** (`Stopped`): Estado inicial al abrir la aplicación; el cursor no se mueve.
  - 🟢 **En ejecución** (`Running`): El cursor se desplaza automáticamente entre puntos aleatorios.
  - 🟡 **Pausado** (`Paused`): Suspensión temporal de 5 segundos tras detectar intervención manual del usuario.

---

## ¿Cómo funciona por dentro?

### 1. Movimiento suave y aleatorio (`CursorMoverEngine` + `MotionMath`)

En lugar de teletransportar el cursor de un punto a otro, el motor realiza trayectorias progresivas y naturales:

1. Lee la posición actual del cursor con la API nativa `GetCursorPos`.
2. Elige un nuevo destino aleatorio dentro de los monitores conectados, asegurándose de que esté a una distancia mínima (`80 px`) para evitar repetir la misma zona.
3. Calcula una duración aleatoria entre **500 y 2500 ms**.
4. Cada **~18 ms** actualiza la posición con `SetCursorPos` aplicando una curva de interpolación cúbica (`EaseInOutCubic`), de modo que el cursor acelera suavemente al inicio y frena al llegar al destino.
5. Al llegar, espera una pausa aleatoria entre **500 y 3000 ms** antes de iniciar el siguiente desplazamiento.

### 2. Seguridad, control manual y parada de emergencia

El usuario siempre mantiene el control total del equipo:

- **Detección de movimiento manual**: Tras cada actualización, el motor compara la posición real del cursor (`GetCursorPos`) con la última posición enviada por la aplicación. Si difieren más de `4 px`, interpreta que el usuario movió el ratón físicamente.
- **Protección contra arrastres**: Antes de cada paso comprueba `GetAsyncKeyState` para los botones del ratón (`VK_LBUTTON`, `VK_RBUTTON`, `VK_MBUTTON`, `VK_XBUTTON1`, `VK_XBUTTON2`). Si mantienes algún botón pulsado, el movimiento se suspende al instante.
- **Suspensión temporal de 5 segundos**: Ante cualquier intervención manual, la aplicación pasa a estado **Pausado** durante 5 segundos sin mover el cursor (reiniciando la cuenta si sigues moviendo el ratón o pulsando un botón). Esto también permite pulsar el botón **STOP** cómodamente.
- **Atajos globales de teclado** (`RegisterHotKey`):
  - **`Ctrl + Alt + S`**: Detiene el movimiento inmediatamente desde cualquier aplicación.
  - **`Ctrl + Alt + Q`**: Detiene el movimiento y cierra MouseMover por completo.
  - Si Windows no permite registrar `Ctrl + Alt + S` (por ejemplo, si otro programa lo ocupa), la aplicación avisa al usuario y bloquea el botón **PLAY** para garantizar que siempre exista una parada de emergencia fiable.

### 3. Soporte multimonitor y DPI (`MonitorService` + `TargetSelector`)

En sistemas con varias pantallas de distintos tamaños, orientaciones o posiciones (incluyendo monitores a la izquierda o arriba con **coordenadas negativas**), el rectángulo envolvente total puede contener zonas vacías donde no hay ningún monitor.

- `MonitorService` consulta los rectángulos reales de cada pantalla mediante `EnumDisplayMonitors` y `GetMonitorInfo`.
- `TargetSelector` selecciona primero un monitor de forma proporcional a su área y luego elige una coordenada dentro de sus límites (respetando un margen de `12 px` respecto a los bordes). Así se garantiza que ningún destino caiga en espacios muertos entre pantallas.
- Si cambia la configuración de monitores (`DisplaySettingsChanged`), la ventana se reubica automáticamente si queda fuera de los límites visibles.

---

## Arquitectura del proyecto

```mermaid
flowchart TD
    UI["UI (MainForm, ActionButton, IconRenderer)"] -->|Start / Stop| Engine["Engine (CursorMoverEngine)"]
    Hotkeys["Hotkeys (GlobalHotkeyService)"] -->|Ctrl+Alt+S / Q| UI
    Engine -->|Actualiza estado| State["State (StateManager)"]
    State -->|Notifica cambios| UI
    Engine -->|Pide destino| Monitors["Monitors (MonitorService, TargetSelector)"]
    Engine -->|Lee/Mueve cursor| Interop["Interop (NativeMethods P/Invoke)"]
    Monitors -->|EnumDisplayMonitors| Interop
    Hotkeys -->|RegisterHotKey| Interop
    Config["Config (MotionConfig)"] -.-> Engine
    Config -.-> Monitors
    Config -.-> UI
```

### Estructura de carpetas

```text
MouseMover/
├── src/MouseMover/
│   ├── Assets/MouseMover.ico          # Icono integrado en el ejecutable
│   ├── Config/MotionConfig.cs         # Constantes de tiempos, tolerancias y UI
│   ├── Engine/
│   │   ├── ICursorController.cs       # Abstracción del cursor para pruebas
│   │   ├── Win32CursorController.cs   # Implementación con API nativa
│   │   ├── MotionMath.cs              # Interpolación cúbica EaseInOutCubic
│   │   └── CursorMoverEngine.cs       # Bucle asíncrono con CancellationToken
│   ├── Hotkeys/GlobalHotkeyService.cs # Atajos globales Ctrl+Alt+S / Ctrl+Alt+Q
│   ├── Interop/NativeMethods.cs       # Declaraciones P/Invoke (user32, dwmapi)
│   ├── Monitors/
│   │   ├── IMonitorProvider.cs        # Abstracción de monitores para pruebas
│   │   ├── MonitorService.cs          # Enumeración real de monitores y límites
│   │   └── TargetSelector.cs          # Selección aleatoria en superficies válidas
│   ├── State/
│   │   ├── AppState.cs                # Stopped, Running, Paused
│   │   └── StateManager.cs            # Gestor de estado thread-safe
│   ├── UI/
│   │   ├── IconRenderer.cs            # Iconos vectoriales GDI+ sin dependencias
│   │   ├── ActionButton.cs            # Botones redondeados PLAY / STOP
│   │   └── MainForm.cs                # Ventana flotante TopMost sin bordes
│   ├── MouseMover.csproj              # Configuración .NET 8 WinForms (x64)
│   └── Program.cs                     # Punto de entrada e inyección de dependencias
├── tests/MouseMover.Tests/            # Pruebas unitarias automatizadas (xUnit)
├── dist/MouseMover.exe                # Ejecutable final portable y autocontenido
├── build.ps1                          # Script de pruebas y publicación Release
└── README.md
```

---

## Configuración interna

Todos los parámetros principales están centralizados en [`src/MouseMover/Config/MotionConfig.cs`](src/MouseMover/Config/MotionConfig.cs) para facilitar su ajuste antes de compilar:

| Constante | Valor por defecto | Descripción |
| :--- | :---: | :--- |
| `MinMoveDurationMs` / `MaxMoveDurationMs` | `500` / `2500` ms | Duración aleatoria de cada desplazamiento |
| `MinPauseDurationMs` / `MaxPauseDurationMs` | `500` / `3000` ms | Pausa aleatoria entre desplazamientos |
| `UpdateIntervalMs` | `18` ms | Frecuencia de actualización del cursor (~55 Hz) |
| `ManualPauseDurationMs` | `5000` ms | Tiempo de suspensión tras intervención manual |
| `CursorDeviationTolerancePx` | `4` px | Desviación para detectar movimiento del usuario |
| `MinTargetDistancePx` | `80` px | Distancia mínima entre destinos consecutivos |

---

## Compilación y uso

### Ejecutar la versión compilada

1. Descarga o copia [`dist/MouseMover.exe`](dist/MouseMover.exe) a cualquier carpeta o memoria USB.
2. Haz doble clic para abrirlo (no requiere instalación ni runtime de .NET).
3. Pulsa **PLAY** para comenzar o **STOP** / **`Ctrl + Alt + S`** para detenerlo.

### Compilar desde el código fuente

Requisitos: **.NET 8 SDK** en Windows.

```powershell
.\build.ps1
```

El script ejecuta automáticamente:
1. Las pruebas unitarias en `tests/MouseMover.Tests/` (`dotnet test`).
2. La publicación en modo `Release` (`win-x64`, `PublishSingleFile`, `SelfContained`, compresión activada y sin símbolos de depuración), dejando únicamente `dist/MouseMover.exe`.
