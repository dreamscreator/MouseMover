# MouseMover

[English](#english) | [Español](#español)

---

## English

**MouseMover** is a portable, lightweight, and minimalist desktop utility for **Windows 10 and Windows 11 (64-bit)** that automatically, smoothly, and randomly moves the mouse cursor across the visible surface of your monitors.

It is designed to be **safe and non-intrusive**: it only moves the pointer using native Windows APIs, without performing clicks, keystrokes, scroll wheel actions, or modifying system settings.

### What it does and what it does NOT do

| What it DOES | What it does NOT do |
| :--- | :--- |
| Moves the cursor smoothly and randomly | Does not click (left, right, or double-click) |
| Supports multiple monitors, resolutions, and DPIs | Does not press keys or scroll the mouse wheel |
| Pauses for 5 s if it detects manual mouse movement | Does not drag windows or files |
| Stops immediately with `STOP` or `Ctrl + Alt + S` | Does not block your mouse or keyboard (`BlockInput`) |
| Runs from a single portable `.exe` (`dist/MouseMover.exe`) | Does not require installation, .NET runtime, Internet, or admin rights |

### Interface and states

The application displays a small floating window (`240 × 130` px, DPI-scaled) that stays always on top of normal windows (`TopMost`), initially positioned in the bottom-right corner above the taskbar and draggable from its header.

- **Header**: Vector icon, `MouseMover` title, and **`X`** button to stop movement and exit the application completely.
- **`PLAY` button (green)**: Starts automatic movement. Remains disabled while movement is active or if the emergency hotkey could not be registered.
- **`STOP` button (red)**: Immediately stops movement. Remains disabled when the application is stopped.
- **Emergency hotkeys**:
  - **`Ctrl + Alt + S`**: Immediately stops cursor movement from any application.
  - **`Ctrl + Alt + Q`**: Stops movement and closes MouseMover completely.
- **Status indicator**:
  - ⚪ **Detenido (Stopped)**: Initial state on launch; the cursor does not move.
  - 🟢 **En ejecución (Running)**: The cursor moves automatically between random targets.
  - 🟡 **Pausado (Paused)**: Temporary 5-second suspension after detecting manual user input or a held mouse button.

### Build and usage

#### Run the compiled version

1. Download or copy [`dist/MouseMover.exe`](dist/MouseMover.exe) to any folder or USB drive.
2. Double-click to launch it (no installation or .NET runtime required).
3. Click **PLAY** to start, or **STOP** / **`Ctrl + Alt + S`** to stop it.

#### Build from source

Requirements: **.NET 8 SDK** on Windows.

```powershell
.\build.ps1
```

The script automatically runs the unit tests (`dotnet test`) and publishes a self-contained single-file `Release` executable (`win-x64`) into `dist/MouseMover.exe`.

---

## Español

**MouseMover** es una utilidad de escritorio portable, ligera y minimalista para **Windows 10 y Windows 11 (64 bits)** que mueve el cursor del ratón de forma automática, suave y aleatoria por toda la superficie visible de tus monitores.

Está diseñada para ser **segura y no intrusiva**: únicamente desplaza el puntero mediante las API nativas de Windows, sin realizar clics, pulsaciones de teclado, desplazamientos de rueda ni modificar la configuración del sistema.

### ¿Qué hace y qué NO hace?

| Sí hace | No hace |
| :--- | :--- |
| Mueve el cursor de forma suave y aleatoria | No hace clics (izquierdo, derecho ni doble clic) |
| Respeta múltiples monitores, resoluciones y DPI | No pulsa teclas ni mueve la rueda del ratón |
| Se pausa 5 s si detecta que mueves el ratón | No arrastra ventanas ni archivos |
| Se detiene al instante con `STOP` o `Ctrl + Alt + S` | No bloquea tu ratón ni teclado (`BlockInput`) |
| Funciona desde un único `.exe` portable (`dist/MouseMover.exe`) | No requiere instalación, .NET previo, Internet ni permisos de administrador |

### Interfaz y estados

La aplicación muestra una pequeña ventana flotante (`240 × 130` px escalable según el DPI) siempre visible sobre las ventanas normales (`TopMost`), posicionada inicialmente en la esquina inferior derecha respetando la barra de tareas y arrastrable desde su cabecera.

- **Cabecera**: Icono vectorial, título `MouseMover` y botón **`X`** para detener el movimiento y cerrar completamente la aplicación.
- **Botón `PLAY` (verde)**: Inicia el movimiento automático. Permanece deshabilitado mientras el movimiento está activo o si el atajo de emergencia no pudo registrarse.
- **Botón `STOP` (rojo)**: Detiene el movimiento de forma inmediata. Permanece deshabilitado cuando la aplicación está detenida.
- **Atajos de emergencia**:
  - **`Ctrl + Alt + S`**: Detiene el movimiento inmediatamente desde cualquier aplicación.
  - **`Ctrl + Alt + Q`**: Detiene el movimiento y cierra MouseMover por completo.
- **Indicador de estado**:
  - ⚪ **Detenido**: Estado inicial al abrir la aplicación; el cursor no se mueve.
  - 🟢 **En ejecución**: El cursor se desplaza automáticamente entre puntos aleatorios.
  - 🟡 **Pausado**: Suspensión temporal de 5 segundos tras detectar intervención manual del usuario o un botón del ratón pulsado.

### Compilación y uso

#### Ejecutar la versión compilada

1. Descarga o copia [`dist/MouseMover.exe`](dist/MouseMover.exe) a cualquier carpeta o memoria USB.
2. Haz doble clic para abrirlo (no requiere instalación ni runtime de .NET).
3. Pulsa **PLAY** para comenzar o **STOP** / **`Ctrl + Alt + S`** para detenerlo.

#### Compilar desde el código fuente

Requisitos: **.NET 8 SDK** en Windows.

```powershell
.\build.ps1
```

El script ejecuta automáticamente las pruebas unitarias (`dotnet test`) y publica el ejecutable autocontenido en un único archivo `Release` (`win-x64`) dentro de `dist/MouseMover.exe`.
