<p align="center"><img src="Assets/icon-256.png" width="96" alt="Claude Launcher icon"></p>

# Claude Launcher

Open [Claude Code](https://claude.com/claude-code) in any project folder in one keystroke. No more `cd Desktop`, `cd projects`, `cd my-app`, `claude`.

Type a few letters of the project name, press **Enter**, and Claude starts in that folder in a new Windows Terminal tab. The tab opens in the Windows Terminal window you already have open, unless you ask for a new window.

![platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue) ![dotnet](https://img.shields.io/badge/.NET-10-purple) ![license](https://img.shields.io/badge/license-MIT-lightgrey)

## Features

- **Most used on top.** Projects are sorted by how often you open them, then by how recently. The list re-sorts as soon as you open one.
- **Pin favorites.** Pinned projects stay at the very top no matter what.
- **Your terminal window.** Each launch adds a tab to the Windows Terminal window you used last (a new window only if none is open). **Ctrl+Enter** or **New window** opens a separate one when you want it.
- **Any folder.** Every folder inside `Desktop\projects` is listed automatically, and **Add folder** adds any other folder on your PC.
- **Claude, DeepSeek or Codex.** Pick **Run with: Claude** for your own Claude plan, **DeepSeek** to run the same Claude Code on [DeepSeek](https://platform.deepseek.com)'s cheaper API (billed to your DeepSeek key), or **Codex** for OpenAI's [Codex CLI](https://github.com/openai/codex) on your ChatGPT or OpenAI login. **Ctrl+D** switches. Your choice is remembered.
- **Keyboard first.** Type to search, arrows to move, Enter to launch. The mouse works too.
- **Automatic updates.** New releases download in the background and install by themselves as soon as you are not using the launcher (minimized or behind another window). It restarts minimized, so nothing pops up. It checks when it opens and every 6 hours. Turn this off in **Settings** (⚙) to install only when you click **Restart now** or close the app.
- **One copy, always.** Opening it again brings the running window back instead of starting a second copy.

## Install

Download `ClaudeLauncher-win-Setup.exe` from the [latest release](https://github.com/dahbimoad/ClaudeLauncher/releases/latest) and run it. It installs for your user only (no admin prompt) and adds a Desktop and Start Menu shortcut. Uninstall any time from *Settings > Apps*.

The installer is not code signed, so Windows SmartScreen may warn once: **More info > Run anyway**.

**Requirements:** Windows 10 or 11, [Windows Terminal](https://aka.ms/terminal), PowerShell (uses [PowerShell 7](https://aka.ms/powershell) `pwsh` when installed, otherwise the built-in Windows PowerShell) and [Claude Code](https://claude.com/claude-code) (`claude` on your PATH). The .NET runtime is bundled inside the app, so the installer does not install anything else.

**Troubleshooting:** every launch is logged to `%APPDATA%\ClaudeLauncher\launcher.log` (shell used, exact `wt.exe` command, any error).

## Usage

| Action | Keys / mouse |
| --- | --- |
| Open Claude in a new tab | **Enter**, double-click, or **Open Claude** |
| Open Claude in a new terminal window | **Ctrl+Enter** or **New window** |
| Pin or unpin a project | **Ctrl+P**, or click the pin on the row |
| Switch between Claude, DeepSeek and Codex | **Ctrl+D**, or click **Claude** / **DeepSeek** / **Codex** |
| Change the DeepSeek key | Right-click **DeepSeek**, or **Settings** (⚙) |
| Automatic updates, check for updates, version | **Settings** (⚙) |
| Clear the search | **Esc** |
| Show in Explorer, remove an added folder | Right-click a project |

When Claude exits, the tab stays open as a PowerShell prompt in that project folder.

Your pins, added folders, usage counts, Claude/DeepSeek choice and update setting are stored in `%APPDATA%\ClaudeLauncher\state.json`.

## DeepSeek mode

DeepSeek mode starts the normal Claude Code with its requests sent to DeepSeek's [Anthropic-compatible API](https://api-docs.deepseek.com/quick_start/agent_integrations/claude_code). It uses your DeepSeek balance only, never your Claude plan, and Claude Code shows **API Usage Billing** in its header.

1. Create an API key at [platform.deepseek.com/api_keys](https://platform.deepseek.com/api_keys) and add some balance.
2. Click **DeepSeek** in the launcher and paste the key. The launcher checks it with DeepSeek, then saves it on this PC only, in `%APPDATA%\ClaudeLauncher\deepseek-key.txt`.
3. Open a project. The tab title ends in **· DeepSeek**.

Inside Claude Code, `/model` lists:

| Menu entry | Model | Use it for |
| --- | --- | --- |
| Default / DeepSeek V4.1 Flash | `deepseek-flash` | Everyday work, the cheapest |
| DeepSeek V4 Pro | `deepseek-v4-pro` | Hard tasks Flash gets stuck on |
| DeepSeek V4.1 Flash (short memory) | `deepseek-flash` | Background steps |

The endpoint and this model list come from `claude-deepseek.settings.json` next to the app, passed with `--settings`, so they win over any model or `env` setting on the PC. If the PC's own settings (`~/.claude/settings.json`, `settings.local.json`, or the project's `.claude/`) set an API key, a provider (Bedrock, Vertex, Foundry) or `apiKeyHelper`, DeepSeek mode refuses to start rather than bill that account.

Claude Code always shows a Fable row; in DeepSeek mode it also points to DeepSeek V4 Pro, because DeepSeek cannot run Claude models. When you pick a model with **Enter** (saved as default), Claude Code writes it to `~/.claude/settings.json`; DeepSeek mode puts your previous setting back when Claude exits, so Claude mode keeps working. When Claude exits, typing `claude` again in the same tab is the normal Claude.

DeepSeek charges half price off-peak (outside 01:00-04:00 and 06:00-10:00 UTC on weekdays).

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Velopack](https://velopack.io) (`dotnet tool install -g vpk`).

```powershell
git clone https://github.com/dahbimoad/ClaudeLauncher.git
cd ClaudeLauncher
dotnet run                 # run it
.\build-installer.ps1      # build Releases\ClaudeLauncher-win-Setup.exe
```

`Assets\claude-deepseek.ps1` ships next to the exe. Two things keep it working on every PC:

- Keep it saved as **UTF-8 with BOM**. Windows PowerShell 5.1 (used when `pwsh` is missing) reads a BOM-less file as ANSI and garbles the `·` in the model names.
- Don't add `[Parameter()]` or `[CmdletBinding()]` to its `param()` block. That makes it an advanced script, and PowerShell then takes Claude flags like `-p` as its own instead of passing them to `claude`.

## License

[MIT](LICENSE) © Moad Dahbi

Built and published by [iSoutien](https://isoutien.com).
