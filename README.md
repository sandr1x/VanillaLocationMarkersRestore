# Vanilla Location Markers Restore

Standalone Windows GUI save-game cleaner (C# / .NET Framework 4.8 / WPF) for **S.T.A.L.K.E.R. 2: Heart of Chornobyl**.
<img width="1280" height="720" alt="maxresdefault (1)" src="https://github.com/user-attachments/assets/504d5716-98f9-4222-a40f-accd40f4395f" />
Reverts artificially revealed location question marks (`?`, `EMarkerState::Discovered`) left behind by map-reveal mods (such as *All Locations*) back to their vanilla hidden state (`EMarkerState::Default`), while preserving:
- 100% of genuinely `Explored` locations
- Discovered stashes and other non-location map markers (smart location-only filter enabled by default)
- Valid Oodle compression (verified byte-for-byte before writing) and IEEE 802.3 CRC32 checksum
- Automatic `.bak_YYYYMMDD_HHMMSS` backup before every modification

## Repository Structure
- `src/` — Complete C# / WPF source code (no external NuGet packages)
- `pak_source/` — Plain-text `{bpatch}` `.cfg` files used for the optional protective `zzz_VanillaLocationMarkersRestore_P.pak` (locks `MarkerRevealDistance` to vanilla `10000.0` / `12000.0`)

## Oodle Dependency Notice
This repository and its release binary **do not bundle** `oo2core_7_win64.dll` / `oo2core_9_win64.dll`.  
At runtime, the tool dynamically locates the user's existing local copy in Steam libraries (or allows manual selection via `Select oo2core…`) using Win32 `LoadLibrary`.

## Build Instructions (Windows)
No third-party dependencies or NuGet packages are required. Build with the built-in .NET Framework 4.8 MSBuild:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "src\VanillaLocationMarkersRestore.csproj" /p:Configuration=Release /p:Platform=x64 /p:FrameworkPathOverride="C:\Windows\Microsoft.NET\Framework64\v4.0.30319" /t:Rebuild
```
Output binary: `src\bin\x64\Release\VanillaLocationMarkersRestore.exe`
