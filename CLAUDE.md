# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Civil3dFeatureTest** is an AutoCAD Civil 3D 2025 plugin (add-in) written in C# (.NET 8.0-windows). It provides civil engineering tools for Korean construction projects, including geometric processing, surface elevation extraction, and Excel-based data export.

## Build Commands

Build via Visual Studio 2022 or MSBuild. There is no CLI test runner — the plugin must be loaded into AutoCAD to test.

```bash
# Build the project (creates .bundle and deploys to AppData)
dotnet build Civil3dFeatureTest.csproj

# Build release
dotnet build Civil3dFeatureTest.csproj -c Release
```

After build, the MSBuild `CreateBundle` target automatically:
1. Creates `bin/Debug/net8.0-windows/Civil3dFeatureTest.bundle/` structure
2. Copies DLLs and LISP files into the bundle
3. Deploys the bundle to `%APPDATA%\Autodesk\ApplicationPlugins\Civil3dFeatureTest.bundle\`

AutoCAD 2025 is launched for debugging via `Properties/launchSettings.json` with the Civil 3D metric profile.

## Architecture

### Plugin Entry Point

`Initializer.cs` implements `IExtensionApplication`. On AutoCAD's first `Idle` event, it calls `RibbonInitializer.InitializeMenu()` to build the ribbon UI.

### Ribbon System (Ribbon/)

The ribbon is built dynamically via **reflection**:
- `RibbonInitializer.cs` discovers all classes with `[RibbonMenuItem(index)]` attribute
- Each panel corresponds to a construction type (bridge, culvert, retaining wall, etc.)
- `MenuButton.cs` is the abstract base; concrete classes in `Menu/` implement submenus
- Commands execute via `doc.SendStringToExecute()` through `RibbonCommandExecutor`

The ribbon tab is named **"KGStructure"** and only initializes once per session.

### Menu Buttons (Menu/)

Each `MenuButton*.cs` file corresponds to one ribbon panel, identified by `[RibbonMenuItem(index)]`:

| Index | File | Korean Name | Construction Type |
|-------|------|-------------|-------------------|
| 0 | `MenuButtonBridge.cs` | 교량공 | Bridge |
| 1 | `MenuButtonCulvert.cs` | 암거공 | Culvert |
| 2 | `MenuButtonUnCulvert.cs` | 지하차도공 | Underpass |
| 4 | `MenuButtonEarthCW.cs` | 절토부옹벽 | Cut earth retaining wall |
| 5 | `MenuButtonEarthRW.cs` | 보강토옹벽 | Reinforced earth retaining wall |
| 6 | `MenuButtonRCRW.cs` | RC옹벽공 | RC retaining wall |
| 7 | `MenuButtonTempSt.cs` | 가시설공 | Temporary structures (piles, walers, rock bolts) |
| 8 | `MenuButtonUtility.cs` | 유틸리티 | Utility |

### Core Features (Add/)

- **`ExportSurfaceElevationByBlock.cs`** — Iterates Civil 3D surfaces, finds block references, samples surface elevation at each block insertion point, exports results to Excel via ClosedXML.
- **`SolidSplit.cs`** — Splits 3D solid objects and saves each as a separate DWG file.
- **`StepCommand.cs`** (1451 lines) — The most complex feature: processes BRICK polylines, detects free spaces, extends blocks and grids, exports step/region data to Excel.
- **`StepDTO.cs`** (2116 lines) — All data models and geometric helper classes for `StepCommand`.

### LISP Scripts (LISP/)

AutoLISP files are loaded via `LISPTestCommand.cs` using `(load "...")`. They automate:
- `MDXY.LSP` / `PILEZ.LSP` / `PILECSV.lsp` / `PZNUMX.LSP` — Pile calculations (coordinates, elevation, rock line)
- `WALER_CSV.lsp` — Waler elevation and length calculations
- `EXPROCKBOLT.lsp` — Rock bolt expansion calculations
- `3d2d.lsp` — 3D to 2D geometry conversion

### Key Dependencies

- **ClosedXML** — Excel file generation (all data exports)
- **AutoCAD/Civil 3D managed APIs** — Referenced as local DLLs (not NuGet), not deployed in bundle
- **WPF** — Used for ribbon UI image handling (`BitmapImageHelper.cs`)

## Civil 3D API Patterns

Commands are registered with `[CommandMethod("COMMAND_NAME")]`. The document/database/editor pattern:
```csharp
var doc = Application.DocumentManager.MdiActiveDocument;
var db = doc.Database;
var ed = doc.Editor;
```

Civil 3D surfaces are accessed through `CivilApplication` and `CivilDocument` from `Autodesk.Civil.ApplicationServices`.

## Deployment

The bundle deploys automatically on build to:
- **User plugins:** `%APPDATA%\Autodesk\ApplicationPlugins\Civil3dFeatureTest.bundle\`
- **System plugins (optional, requires elevation):** `%PROGRAMDATA%\Autodesk\ApplicationPlugins\`

`PackageContents.xml` declares the plugin for AutoCAD R25.0 (2025), loads `Civil3dFeatureTest.dll` on startup with `PerDocument` loading behavior.
