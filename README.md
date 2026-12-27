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
- **Claude, DeepSeek, Qwen or Codex.** Pick **Run with: Claude** for your own Claude plan, **DeepSeek** to run the same Claude Code on [DeepSeek](https://platform.deepseek.com)'s cheaper API (billed to your DeepSeek key), **Qwen** to run it on Qwen4 35B Uncensored (billed to a prepaid [OpenUncensored](https://openuncensored.com) key, balance in the status line), or **Codex** for OpenAI's [Codex CLI](https://github.com/openai/codex) on your ChatGPT or OpenAI login. **Ctrl+D** switches. Your choice is remembered.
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
| Switch between Claude, DeepSeek, Qwen and Codex | **Ctrl+D**, or click **Claude** / **DeepSeek** / **Qwen** / **Codex** |
| Change the DeepSeek or OpenUncensored key | Right-click **DeepSeek** or **Qwen**, or **Settings** (⚙) |
| Automatic updates, check for updates, version | **Settings** (⚙) |
| Clear the search | **Esc** |
| Show in Explorer or remove from list | Right-click a project |

Click **×** to remove any folder from the list, including folders under `Desktop\projects`. Files stay on disk. Use **Add folder** to restore it.

When Claude exits, the tab stays open as a PowerShell prompt in that project folder.

Your pins, added folders, usage counts, Run with choice and update setting are stored in `%APPDATA%\ClaudeLauncher\state.json`.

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

## Qwen mode

Qwen mode starts the normal Claude Code on **Qwen4 35B A3B Uncensored**, an open-weight Qwen 4 model with its refusals removed, through [OpenUncensored](https://openuncensored.com)'s Anthropic-compatible API. It is pay per token ($0.12 in / $0.60 out per 1M tokens), billed to a prepaid key, never to your Claude plan.

1. Buy credits at [openuncensored.com/credits](https://openuncensored.com/credits) (no account; the `ou-` key is shown once).
2. Click **Qwen** in the launcher and paste the key. The launcher checks it with OpenUncensored, then saves it on this PC only, in `%APPDATA%\ClaudeLauncher\openuncensored-key.txt`.
3. Open a project. The tab title ends in **· Qwen**, and Claude Code's status line ends with your balance, e.g. **OpenUncensored $4.99 left** (green, yellow under $1, red under $0.25).

Inside Claude Code, `/model` lists:

| Menu entry | Model | Use it for |
| --- | --- | --- |
| Default / Qwen4 35B Uncensored | `qwen4-35b-a3b-uncensored` | Everyday work, answers right away |
| Qwen4 35B Uncensored · Thinking | `qwen4-35b-a3b-uncensored-thinking` | Harder tasks: thinks first, uses more tokens |

The status line keeps your own status line (the `statusLine` in `~/.claude/settings.json`) and adds the balance after it. It asks OpenUncensored at most every 15 seconds; when it cannot, it shows the last known balance marked **(offline)**. Claude Code's own `$` cost figure is wrong in this mode (it uses Anthropic prices); the balance is the real number.

The same safeguards as DeepSeek mode apply: the endpoint and models come from `claude-qwen.settings.json` passed with `--settings`, the mode refuses to start if the PC's settings set another key or provider, and your `/model` default is put back when Claude exits.

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Velopack](https://velopack.io) (`dotnet tool install -g vpk`).

```powershell
git clone https://github.com/dahbimoad/ClaudeLauncher.git
cd ClaudeLauncher
dotnet run                 # run it
.\build-installer.ps1      # build Releases\ClaudeLauncher-win-Setup.exe
```

The PowerShell scripts in `Assets\` (`claude-deepseek.ps1`, `claude-qwen.ps1`, their shared `claude-api-session.ps1`, and `qwen-statusline.ps1`) ship next to the exe. Two things keep them working on every PC:

- Keep them saved as **UTF-8 with BOM**. Windows PowerShell 5.1 (used when `pwsh` is missing) reads a BOM-less file as ANSI and garbles the `·` in the model names.
- Don't add `[Parameter()]` or `[CmdletBinding()]` to the launch scripts' `param()` blocks.
- `qwen-statusline.ps1` sets `[Console]::InputEncoding` to BOM-less UTF-8 before it starts the user's own status line. On Windows PowerShell 5.1 the child's stdin otherwise begins with a BOM, its JSON fails to parse, and the user's part of the line silently disappears (only the balance shows). Test status line changes under both `pwsh` and `powershell.exe`. That makes it an advanced script, and PowerShell then takes Claude flags like `-p` as its own instead of passing them to `claude`.

## License

[MIT](LICENSE) © Moad Dahbi

Built and published by [iSoutien](https://isoutien.com).
