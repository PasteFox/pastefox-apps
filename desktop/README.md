# PasteFox Desktop

Native Windows client for PasteFox — built with C# WPF (.NET 10).

## Features

- Dashboard with platform stats and recent pastes
- Create pastes with drag & drop file upload, language auto-detection
- Browse and manage your pastes
- Explore public pastes
- Browser-based OAuth login flow (no API key needed)
- Anonymous paste creation with local history
- System tray integration
- Auto-update notifications
- Dark theme

## Build

```bash
cd apps/desktop
dotnet build
dotnet run
```

## Publish

```bash
dotnet publish -c Release -r win-x64 --self-contained
```

Output in `bin/Release/net10.0-windows/win-x64/publish/`.

## Requirements

- .NET 10 SDK
- Windows 10/11
