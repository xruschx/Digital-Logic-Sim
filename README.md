# Digital-Logic-Sim
A minimalistic digital logic simulator, which I created as part of my video series: [Exploring How Computers Work](https://www.youtube.com/playlist?list=PLFt_AvWsXl0dPhqVsKt1Ni_46ARyiCGSq).
<br>You can find the latest builds over [here](https://sebastian.itch.io/digital-logic-sim).<br>

Note: Pull requests are welcome, but please be aware that I'm far more likely to merge performance/ux improvements and bug fixes than new built-in chips or features. I do hope to provide some form of mod support in the future, but don't have any concrete plans for it right now. If you'd like to ask or discuss anything relating to development with me/others, check out [Discussions/Dev](https://github.com/SebLague/Digital-Logic-Sim/discussions/categories/dev).

## Building
The project is built with [MonoGame](https://monogame.net) (DesktopGL) and .NET 11. The only thing that needs to be installed is the [.NET 11 SDK](https://dotnet.microsoft.com/download); everything else is downloaded automatically as NuGet packages.

Run from source:
```bash
dotnet run --project src -c Release
```

Create a standalone build, which doesn't require .NET to be installed (other platforms: `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-x64`):
```bash
dotnet publish src -c Release -r osx-arm64 --self-contained -o publish/osx-arm64
```

By default, projects are stored in the same location as in the Unity version of the app. A different folder can be used instead, for example to open the included test project:
```bash
dotnet run --project src -- --data-path TestData --project MainTest --chip demo
```

### Code overview
| Folder | Contents |
| --- | --- |
| `src/Simulation` | The simulation itself |
| `src/DigitalLogicSim` | Main loop, projects, chip editing |
| `src/Graphics` | Drawing of menus and the chip editor |
| `src/Description`, `src/SaveSystem` | Saving and loading |
| `src/Seb` | General purpose 2D drawing, text rendering, and UI library |
| `src/Engine` | Small set of basic types: vectors, colours, time, camera, etc. |
| `src/Platform` | Entry point, input, and window handling |
| `src/Assets` | Fonts, icon, and shaders (plain GLSL, compiled at startup, so no shader build step is needed) |

[![IMAGE ALT TEXT HERE](https://raw.githubusercontent.com/SebLague/Images/master/Exploring%20how%20computers%20work.jpg)](http://www.youtube.com/watch?v=QZwneRb-zqA)
