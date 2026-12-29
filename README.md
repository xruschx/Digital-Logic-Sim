# Digital-Logic-Sim-Evo-Mod
A minimalistic digital logic simulator, which I created as part of my video series: [Exploring How Computers Work](https://www.youtube.com/playlist?list=PLFt_AvWsXl0dPhqVsKt1Ni_46ARyiCGSq).
<br>You can find the latest builds over [here](https://sebastian.itch.io/digital-logic-sim).<br>

Note: Pull requests are welcome, but please be aware that I'm far more likely to merge performance/ux improvements and bug fixes than new built-in chips or features. I do hope to provide some form of mod support in the future, but don't have any concrete plans for it right now. If you'd like to ask or discuss anything relating to development with me/others, check out [Discussions/Dev](https://github.com/SebLague/Digital-Logic-Sim/discussions/categories/dev).

## Building
The project is built with [MonoGame](https://monogame.net) (DesktopGL) and .NET 11. The only thing that needs to be installed is the [.NET 11 SDK](https://dotnet.microsoft.com/download); everything else is downloaded automatically as NuGet packages.

Run from source:
```bash
dotnet run --project src -c Release
```

Create a standalone build, which doesn't require .NET to be installed (other platforms: `win-arm64`, `linux-x64`, `linux-arm64`):
```bash
dotnet publish src -c Release -r win-x64 --self-contained -o publish/win-x64
```

#### macOS
Create `Digital-Logic-Sim-Evo-Mod.app` for Macs with Apple Silicon (or use `osx-x64` for Intel). This works on Windows and Linux too:
```bash
dotnet publish src -c Release -r osx-arm64 -o publish/osx-arm64
```
If not building on a Mac, copy the `.tar.gz` file to it rather than the `.app` folder, since the permission to run the app would be lost otherwise. Double-click the archive to unpack it, and move the app to the Applications folder. macOS 14 or later is required.

The app isn't notarized by Apple, so macOS will refuse to open it if it was downloaded or received via AirDrop. To allow it, run this once:
```bash
xattr -dr com.apple.quarantine /Applications/Digital-Logic-Sim-Evo-Mod.app
```

By default, projects are stored next to the app in `projects/save` (on macOS: in `~/Library/Application Support/SebastianLague/Digital-Logic-Sim-Evo-Mod`). Projects and settings from before the app was renamed are still found. A different folder can be used instead, for example to open the included test project:
```bash
dotnet run --project src -- --data-path TestData --project MainTest --chip demo
```

### Code overview
| Folder | Contents |
| --- | --- |
| `src/Simulation` | The simulation itself |
| `src/App` | Main loop |
| `src/Projects`, `src/Elements`, `src/Interaction` | Projects, chip editing |
| `src/Graphics` | Drawing of menus and the chip editor |
| `src/Description`, `src/SaveSystem` | Saving and loading |
| `src/Seb` | General purpose 2D drawing, text rendering, and UI library |
| `src/Engine` | Small set of basic types: vectors, colours, time, camera, etc. |
| `src/Platform` | Entry point, input, and window handling |
| `packaging/macos` | Files for creating the macOS app bundle |
| `src/Assets` | Fonts, icon, and shaders (plain GLSL, compiled at startup, so no shader build step is needed) |

[![IMAGE ALT TEXT HERE](https://raw.githubusercontent.com/SebLague/Images/master/Exploring%20how%20computers%20work.jpg)](http://www.youtube.com/watch?v=QZwneRb-zqA)
