# Visual Mount Parking

Accurately park a remote astronomical mount using nothing more than a security camera and a couple of printed markers.

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE.txt)

## Why

Remote observatories with a sliding or clamshell roof need the telescope to be in a known, safe position before the roof closes for the night. High-end mounts have absolute position encoders that make this trivial. Many popular mounts don't: they rely on relative step counting and can lose their reference position whenever something goes wrong — a stall, a power cycle, an emergency stop in the middle of the night.

Visual Mount Parking solves this with a camera instead of better (and more expensive) hardware. It looks at the mount through a security camera already pointed at it, compares what it sees against a saved reference image, and nudges the mount axis by axis until the telescope is back in the exact same spot — then it's safe to park and close the roof.

## How it works

1. Two [ArUco](https://docs.opencv.org/4.x/d5/dae/tutorial_aruco_detection.html) markers are attached to the mount (or to a fixed point that moves rigidly with it) — one used for the Right Ascension/Azimuth axis, one for Declination/Altitude.
2. With the mount in the desired "parked" position, you capture a **reference image** from the camera and record the marker positions found in it.
3. At any later time, the app grabs a new image, detects the same markers, and measures how far each one has drifted from its reference position.
4. It then commands the mount, one axis at a time, to move toward the reference position using plain `MoveAxis` commands (the same as a hand controller) at the speed chosen in the settings, so it does not depend on where the mount *thinks* it is pointing. Since a single move rarely lands exactly on target, it waits for the mount to settle, re-measures, and computes the next move from the displacement actually observed, converging onto the reference position over a few iterations. If a marker is not recognized in a frame (low light, slightly out-of-focus camera), the measurement is retried a configurable number of times while the mount stands still; the live view keeps updating throughout, so you can press **STOP** at any time.
5. Safety checks stop the procedure (and the mount) if it does not converge, if the marker stops moving or moves away from the target, or if the total move time exceeds a limit.
6. Once both markers are within the configured tolerance, the mount is considered "in position" (green border around the image) and can be parked.

The whole process only needs a camera that already has a usable view of the mount — no extra sensors, no hardware modifications to the mount itself.

## Features

- ArUco marker detection and tracking via [Emgu.CV](https://www.emgu.com/) (OpenCV for .NET)
- Iterative, self-correcting positioning algorithm — no camera/mount calibration required — with safety limits (maximum moves, total move time, divergence and stall detection) and retries on frames where the markers are not recognized
- Mount control through the [ASCOM](https://ascom-standards.org/) platform, compatible with virtually any ASCOM-capable mount driver
- Multiple image sources: HTTP(S) camera snapshot URL, RTSP stream, local/network file (e.g. an FTP-synced snapshot), or a local webcam
- Two selectable reference images
- Optional IR-light on/off control for cameras that expose it through a WebAPI/HTTP command (tested with Reolink cameras)
- Manual jog controls alongside the automatic "Slave to Reference" positioning: the single arrows move the mount while held down (stopping on release, when the pointer leaves the button, when the window loses focus, and in any case after 10 seconds), the double arrows move it for a configurable time; a **Fast** toggle chooses between the two configured speeds
- **Mount Position** panel showing RA/Dec, Alt/Az and side of pier as reported by the mount:
  - RA/Dec turn red when they are not consistent with the reported Alt/Az, the configured site and the PC clock (the mount's time, sidereal time and site are checked too; details in the tooltip);
  - Alt/Az turn green when they match the configured park position.
- Adjustable position tolerance, move rates and timings, all persisted in a per-user configuration file
- Log window during automatic positioning, plus a daily log file with every automation step and any unexpected error

## Requirements

- Windows with [.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)
- [ASCOM Platform](https://ascom-standards.org/Downloads/Index.htm) 6.x or later and an ASCOM driver for your mount (the ASCOM simulators, e.g. OmniSim, are handy for testing)
- A camera that can provide a snapshot as a static image, either:
  - over HTTP/HTTPS (e.g. a network/security camera's snapshot URL), or
  - as an RTSP stream (smoother live view, but slower to connect and heavier on the CPU than snapshots), or
  - as an image file kept up to date on disk/network share, or
  - a locally attached webcam
- Two printed ArUco markers, mounted so they stay rigidly attached to the moving parts of the mount that need to be tracked

The build targets `x64` (required by the native OpenCV binaries pulled in by Emgu.CV).

## Getting started

1. Clone the repository and open `VisualMountParking.sln` in Visual Studio.
2. Restore NuGet packages and build the `x64` configuration.
3. Install the ASCOM driver for your mount and make sure it connects correctly with a tool like the ASCOM Device Hub before using it here.
4. Print two distinct ArUco markers and attach them to the mount so that both stay visible to the camera and move rigidly with the axis they represent.
5. Launch the app and open **Settings**:
   - point it at your ASCOM telescope driver;
   - configure the camera source (URL, RTSP, file path, or webcam) in the **Image** tab;
   - set the marker ID used for each axis, the position tolerance and the number of marker recognition attempts in the **Markers** tab (raise it if the markers are often missed, e.g. with very little light at night);
   - in the **Telescope** tab set the Slow and Fast speeds (°/s, used with `MoveAxis`) and, for mounts that take the speed from an internal preset and use only the direction of `MoveAxis`, an optional command sent with `CommandBlind` before each move at that speed (the **Test** button sends it without moving the mount). The command is sent before every move, so the speed is always the selected one even if another client changed the mount's preset in the meantime. In the same tab choose the speed and the first-move times used by **Slave to Reference**;
   - optionally, in the **Park check** tab, enter the observatory site and the park position (Alt/Az) to enable the checks of the **Mount Position** panel. "Read from mount" copies the mount's *current* values: use it only when the mount is physically at park and its time and site are known to be correct.
6. With the mount manually positioned exactly where you want it to park, capture the reference image in the **Image** tab and save.
7. Back on the main window, connect to the mount and use **Slave to Reference** to let the app find and correct the position automatically. The manual jog buttons are always available if you'd rather move the mount by hand, and **STOP** halts any movement.
8. Once the image border turns green the mount is in position: park it and close the roof.

### Advanced settings

A few values have no field in the Settings dialog yet and can be changed in `Config.json` (in `%AppData%\VisualMountParking`, with the application closed):

| Key | Default | Meaning |
| --- | --- | --- |
| `SettleSeconds` | `0.5` | Wait after each automatic move before taking the next image, so the mount has really stopped |
| `MaxAutoParkMoveSeconds` | `0` (automatic) | Maximum total move time of one automatic positioning; `0` = 5 × (RA + Dec fast move times) |

### Logs

The application writes a daily log file in `%AppData%\VisualMountParking\Logs` (files older than 30 days are deleted). It contains every step of the automatic positioning and the details of any unexpected error, which is useful to understand what happened during an unattended night.

## Project structure

| Folder / file | Purpose |
| --- | --- |
| `Camera/` | Image source abstraction (`ICamera`) and its implementations: URL, RTSP, file, webcam, and a no-op dummy camera |
| `Markers/` | ArUco marker detection (`ArucoDetector`) and the matching engine that compares a live frame against the reference image (`MarkerMatchEngine`) |
| `AutoPark.cs` | Orchestrates the positioning logic: reads the camera, checks marker drift, drives the mount toward the reference position |
| `MyTelescope.cs` | Thin wrapper around the ASCOM `Telescope` driver |
| `ParkCheck.cs` | Consistency checks of the coordinates reported by the mount (site, time, park position) |
| `AppLog.cs` | Daily log file |
| `MainForm.cs` / `SettingsForm.cs` | The application UI |
| `Config.cs` | User configuration, persisted as JSON under `%AppData%\VisualMountParking` |

## Contributing

Issues and pull requests are welcome — this started as a personal tool for a single remote observatory setup, so feedback from other setups (different mounts, cameras, roof controllers) is particularly useful.

## Disclaimer

This tool commands your mount to move automatically. Always test the automatic positioning with the mount in a safe range of motion and keep an eye (and a hand near an emergency stop) on it until you're confident it behaves correctly with your specific hardware and configuration. The authors take no responsibility for any damage to your equipment.

## License

Released under the [MIT License](LICENSE.txt).
