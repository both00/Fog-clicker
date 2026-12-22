FOG CLICKER 1.0.0 — WINDOWS DESKTOP APP
=======================================

Yes: Fog Clicker is a native Windows desktop application (not a website).

FEATURES
- Adjustable click interval: hours, minutes, seconds, milliseconds
- Optional random interval offset
- Left, right, middle mouse buttons
- Single, double, triple click
- Fixed repeat count or repeat until stopped
- Current cursor position or fixed X/Y coordinates
- Global start/stop hotkey: choose a key or Ctrl/Shift/Alt + key
- Record and replay mouse click sequences
- Monochrome dark interface

CUSTOM HOTKEY
1. Click SET HOTKEY in the bottom Hotkey Setting area.
2. Press the key or combination you want, e.g. F8, F6, Ctrl+F8 or Alt+Q.
3. The chosen hotkey starts and stops clicking.
4. Press Escape while choosing to cancel.
Some keys are reserved by Windows or other apps and may not be available globally.

BUILD THE APP AND INSTALLER (WINDOWS 10/11 x64)
1. Install .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
2. Install Inno Setup 6: https://jrsoftware.org/isinfo.php
3. Extract this ZIP.
4. Open PowerShell in the extracted FogClicker folder.
5. Run:
   powershell -ExecutionPolicy Bypass -File .\build-release.ps1

The script publishes a self-contained Windows app and creates:
   installer-output\Fog-Clicker-Setup-1.0.0.exe

The installer supports Start Menu shortcuts, optional desktop shortcut, uninstall,
and launching the app after installation.

To run without installing:
   dotnet run --project .\FogClicker\FogClicker.csproj

IMPORTANT
- This is a source-and-installer-build package. It does not contain a compiled EXE or
  signed installer; those are generated on a Windows PC by build-release.ps1.
- The application uses standard Windows mouse input. Some games and protected apps
  may ignore synthetic input. Follow each game's/service's automation rules.
- Recording stores up to 5,000 click events in memory for the current session; it does
  not save recordings to disk.
