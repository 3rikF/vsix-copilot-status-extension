# CoPilot Status

> [!IMPORTANT]
> **Copyright Notice**: 
> "GitHub Copilot", the Copilot logo, the Copilot Octocat icon and related trademarks are the property of **GitHub, Inc.**
> This extension is an independent, community-developed project and is **not affiliated with, endorsed by, or sponsored by GitHub, Inc. or Microsoft Corporation**.
> The use of the name "Copilot" and related terms is solely for the purpose of describing the functionality of this extension (i.e., displaying status information from the GitHub Copilot API) and does not imply any official association.

## Overview

**CoPilot Status** is a Visual Studio extension (VSIX) that displays your **GitHub Copilot quota status** directly in the Visual Studio status bar — always visible, always up to date.

At a glance you can see:

- Your GitHub **username**
- The **percentage of your main quota used**: AI credits when available, otherwise Chat by default
- A **progress bar** in the status bar that fills as your quota is consumed
- A **time marker** on the progress bar showing how much of the current monthly quota period has elapsed

Clicking the status bar item opens a **detail popup** with a full breakdown of all quota categories.


## Screenshots

### 1 · Status Bar Item

![Status Bar Item Light](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/status_bar_item_light.png) ![Status Bar Item Light Dark](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/status_bar_item_light_dark.png)

### 2 · Time Marker

![Status bar with elapsed-period marker](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/time_marker_dark.png)

### 3 · Detail Popup

![Popup Light](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/popup_light.png) ![Popup Dark](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/popup_dark.png)

### 3 · Output Tool Window Category

Since v1.3.0, the extension also adds a **Copilot Status Extension** category to the Visual Studio **Output** tool window,
which currently logs the startup sequence.

![Output](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/docs/screenshots/output.png)

## Features

| Feature | Description |
|---|---|
| 🟢 **Status bar integration** | Lightweight item in the VS status bar — no tool window needed |
| 📊 **Usage progress bar** | Thin bar below the status text fills proportionally to quota consumed |
| ⏱️ **Time marker** | Vertical marker shows elapsed time in the current quota period, making usage pace easy to compare at a glance |
| 💬 **Detail popup** | Click to expand a full quota breakdown per category |
| 🎨 **Theme-aware** | Adapts automatically to the active Visual Studio color theme (Light / Dark / High Contrast) |
| 🔄 **Auto-refresh** | Periodically polls the GitHub Copilot API for up-to-date quota data |
| 🔒 **Secure token handling** | Uses the GitHub Personal Access Token stored in Visual Studio's credential store |

## Requirements

| Requirement | Version |
|---|---|
| Visual Studio | 2026 (18.5) or later — Community, Professional, or Enterprise |
| .NET Framework | 4.5 or later (included with Visual Studio) |
| GitHub Account | With access to GitHub Copilot (Free or paid) |

## Installation

### Via Visual Studio Marketplace *(recommended)*

1. Open Visual Studio.
2. Navigate to **Extensions → Manage Extensions**.
3. Search for **"CoPilot Status"**.
4. Click **Download** and restart Visual Studio.

### Via VSIX file

1. Download the latest `.vsix` from the [Releases](https://github.com/3rikF/vsix-copilot-status-extension/releases) page.
2. Double-click the `.vsix` file.
3. Follow the installation wizard and restart Visual Studio.

## Configuration

No configuration is needed. The extension uses the access token from the currently signed-in GitHub user in Visual Studio.

To prefer **Completions** instead of **Chat** when no AI-credit allowance is available, set the `COPILOT_STATUS_FREE_QUOTA` user environment variable to `Completions` and restart Visual Studio. Set it to `Chat` or remove it to restore the default. If the preferred quota is unavailable, the extension uses the other quota when available.

## How It Works

The extension calls the **GitHub Copilot REST API** on your behalf:

```
GET https://api.github.com/copilot_internal/user
```

The responses are deserialized into strongly-typed models (`CopilotQuotaResponse`, `QuotaSnapshots`, …) and bound to the WPF status bar control via a standard `INotifyPropertyChanged` ViewModel.

## Project Structure

```
CoPilotStatusExtension/
├── GitHubApiModels/        # JSON-deserialization models for the GitHub API
├── Models/                 # Token management & API service (HttpClient)
├── ViewModels/             # MVVM ViewModel (GitHubStatusBarViewModel)
└── Views/
    ├── GitHubStatusBarControl.xaml     # Status bar item (icon + text + progress bar)
    ├── StatusInfoPopupControl.xaml     # Detail popup
    ├── Converters/                     # WPF value converters
    ├── ThemeManagers/                  # Visual Studio theme integration
    └── Resources/                      # Styles, margins, converter resources
```

## Building from Source

```powershell
git clone https://github.com/3rikF/vsix-copilot-status-extension.git
cd vsix-copilot-status-extension\CoPilotStatusExtension
# Open CoPilotStatusExtension.sln in Visual Studio 2022+
# Build → Build Solution  (or press Ctrl+Shift+B)
```

The build produces a `.vsix` file in the `bin\` output directory.

## Contributors

- [3rikF](https://github.com/3rikF) / [ErikForwerk](https://github.com/ErikForwerk)
- [alexandrelugand](https://github.com/alexandrelugand)
- [hybrid2102](https://github.com/hybrid2102)

Contributions are welcome! Please open an issue first to discuss what you would like to change.

## License

This project is licensed under the **MIT License** — see [LICENSE](https://raw.githubusercontent.com/3rikF/vsix-copilot-status-extension/master/LICENSE) for details.
