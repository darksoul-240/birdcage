# Birdcage 🐦

A **menu bar / Windows system tray app** that cages distracting websites and desktop applications with one click — hijacks sneaky browser tabs in real time, arrests forbidden apps in 4K, forces you through an unskippable, humiliating **5-stage Walk of Shame** to unblock, and roasts you with absolutely zero mercy.

There is an emergency off switch. You'll know where it is when you need it.

---

## Origin

Originally built for macOS from this prompt with [Amp](https://ampcode.com) using Gemini 4 Neon:

> dude, I need a fucking tool that stops me from opening twitter/x.com when I have it activated. I need a button in the menu bar that lets me block it. and then when I unblock it, it needs to make fun of me and it needs to be a fucking unskippable hassle. Like, I dont' want to block it for all eternity, but I need to stop cmd-tabbing to it. I need to focus on what my goals are for the day and get to those and not cmd-tab to twitter everytime I wait for an agent.

Extended for **Windows 10/11** with multi-browser tab hijacking, dynamic website & desktop app caging, real-time App Arrest Smackdowns, go-all-out roasts, and a subtle emergency Master Switch.

---

## What it does

### 🪟 Windows Edition (`windows/`)

> **Zero external dependencies.** Compiles using `.NET Framework 4.x` (`csc.exe`) already built into every Windows 10/11 machine. No Visual Studio, no NuGet, no Python.

#### Browser Tab Watchdog
Uses **Windows UI Automation** to watch the omnibox of every open browser in real time — Chrome, Microsoft Edge, Brave, Firefox, Opera, Opera GX, Vivaldi, Arc, Zen, LibreWolf, Waterfox, Floorp, Thorium, and chromeless PWAs. The moment you navigate to a caged URL, the tab is **immediately redirected** to your local Focus Page at `http://127.0.0.1:48912/blocked`.

#### Dynamic Website Caging
Add any domain or path-specific rule at any time:
- Bare domains: `reddit.com`, `twitter.com`, `instagram.com`
- Path rules: `youtube.com/shorts`, `reddit.com/r/all` (watchdog-only — doesn't nuke all of YouTube)
- Quick Presets: X/Twitter, Reddit, YouTube Shorts, Instagram, TikTok, Twitch, Discord, Hacker News
- `x.com` and `twitter.com` automatically alias each other in `hosts` entries

You can add new sites **even while already caged** — it syncs the block live.

#### Desktop App Caging & Smackdowns
Cage any Windows app by `.exe` name, process name, or window title prefix (`title:YouTube Music`):
- **Pick Running App:** context menu shows every running user process — click to cage it
- **Browse .exe:** file picker to cage an installed app before you even launch it
- Alias matching covers Discord, Discord PTB/Canary, Valorant, Steam, Epic Games Launcher, League of Legends, WhatsApp Desktop, etc.
- When a caged app is detected, it's **terminated instantly** and a floating **"APP ARRESTED IN 4K"** Smackdown overlay pops up for 6 seconds staring at your unfinished goals and roasting you on the specific app

#### `hosts` File Blocking + 1-Click Admin Mode
Locks domains into `C:\Windows\System32\drivers\etc\hosts` (one host per line for Windows DNS Client reliability) and runs `ipconfig /flushdns`. Optionally registers a scheduled task (`Enable Admin Mode` in the tray popover) so locking and unlocking never bugs you with UAC prompts again.

#### OS-Level Hosts + Browser UIA = Double Layer
Websites with a full domain rule get blocked at the OS level (all browsers, all apps, incognito too) **and** at the browser tab level for instant visual feedback. Path-specific rules (e.g. `youtube.com/shorts`) are enforced only by the watchdog since you can't hosts-block a path.

#### Scoreboard & Stats
Four live stat tiles track your session:
- **Focused** — how long you've been in cage mode
- **Caught** — total browser peeks blocked + apps arrested
- **Urges Resisted** — Walk of Shame attempts you abandoned (back to work, good dog)
- **Coward Pulls** — times you hit the Master Switch (tracked forever, can't delete them)

---

### 🍎 macOS Edition (`Sources/`)

- **1-click blocking from the menu bar:** Blocks `x.com`, `twitter.com`, and their subdomains in `/etc/hosts` (IPv4 + IPv6) and flushes the DNS cache.
- **Active browser tab watchdog:** Watches Chrome, Brave, Arc, Safari — immediately redirects any X/Twitter tab to the local focus page showing your goals and a roast.
- **No sneaky exit:** While caged, `Quit` and `⌘Q` are disabled. Force-kill it and `/etc/hosts` stays blocked; it resumes caged on relaunch.
- **Optional 1-click root helper:** Installs a tiny hardcoded root script with a narrow `sudoers.d` rule so locking never asks for your password again.
- **Daily goals & scoreboard:** Track today's goals in the menu bar popover. They stare back at you on the blocked page and inside the unblock gauntlet.

---

## The 5-Stage Walk of Shame

Every stage has a big green **Never Mind — Back To Work** escape hatch. To actually unblock, you survive all five. Abandoning mid-gauntlet logs an *Urge Resisted* on the scoreboard.

### Stage 1 — Confront Your Goals
Your unfinished goals, a roast custom to whatever site or app you tried to access, your session time, your peek count, and 4 pathetic excuse options. A **10-second mandatory timer** that pauses if you switch away from the window.

### Stage 2 — Type Your Confession
Character-for-character. No paste. The app detects `Ctrl+V`, Edit → Paste, right-click → Paste, and drag-and-drop, and roasts you if you try any of them.

### Stage 3 — Chase Your Dignity
Catch a tiny red target button 5 times inside a box while it spring-animates out from under your cursor like a cockroach.

### Stage 4 — Wake Up Your Prefrontal Cortex
Solve 3 two-step mental arithmetic problems in a row. Wrong answers replace the problem with a fresh one and roast you.

### Stage 5 — The 15-Second Hold of Shame
Press and hold the button for 15 unbroken seconds while staring at your unfinished goals. Releasing or switching windows **resets the bar to 0.0s**. Surviving gives you a choice:
- **15-Minute Pass** — auto-relocks after 15 minutes with a live countdown in the tray icon
- **Full Unblock** — cage is off until you lock it again

---

## Roasts

The roast system knows what you're trying to open and tailors accordingly. No limits. Some examples by target:

| Target | Flavour |
|---|---|
| X / Twitter | Existential doom-scrolling intervention |
| Reddit | Thread-surfing productivity eulogy |
| YouTube Shorts | "60 seconds at a time" addiction audit |
| TikTok | Full-blown brain-cell crisis response |
| Instagram | Envy-scroll shame spiral |
| Twitch | Watching someone else live their life |
| Discord | "Important community" self-delusion |
| Steam / Epic / Riot Games | Skipping life's sidequests for in-game ones |
| Spotify | "Background music" excuse debunking |
| Netflix / streaming | Autoplayed your soul away |
| LinkedIn | Doom-scrolling with a business casual filter |
| Hacker News | Productivity research as procrastination |
| WhatsApp / Telegram / Slack | "Quick check" that takes 45 minutes |
| Any desktop app | App-specific arrest warrant with tailored charges |
| Generic | 60+ scorched-earth lines on themes: imposter syndrome, the heat death of your ambitions, your future self writing a strongly worded letter, etc. |

---

## Screenshots

<p align="center">
  <img src="screenshots/popover-open.png" alt="Birdcage tray popover — unlocked" width="320" />
  <img src="screenshots/popover-caged.png" alt="Birdcage tray popover — caged" width="320" />
</p>

![Blocked browser tab focus page](screenshots/blocked-page.png)

---

## Build & Run

### Windows 10 / 11

```powershell
# 1. Clone
git clone https://github.com/darksoul-240/birdcage.git
cd birdcage

# 2. Build & test (uses csc.exe already on your machine — no installs needed)
.\windows\build.bat test

# 3. Launch to system tray
.\windows\build.bat run
```

The binary lands at `windows\build\Birdcage.exe`. State persists in `%LOCALAPPDATA%\Birdcage\state.json`.

#### First-launch tips
1. **Tray icon:** Birdcage sits in the system tray (bottom-right). Click the bird icon to open the popover.
2. **Add sites:** Type a domain into the Website box and hit **Add**, or tap a Quick Preset pill.
3. **Add apps:** Click **Pick Running App** to select from open processes, or **Browse .exe** to find an installed app.
4. **Enable Admin Mode (recommended):** Click the link in the tray popover footer to register a scheduled task — after this, `hosts` locking never shows a UAC prompt.
5. **Lock Everything:** Big green button. That's it.
6. **Walk of Shame:** Click the red button in the tray to start the gauntlet. Or don't. That's why the cage is there.
7. **Emergency exit:** It's in the footer of the tray popover. Small. Muted. Right where you need it in a genuine emergency. It logs a Coward Pull. You'll see it.

#### File layout

```
windows/
├── build.bat               # batch wrapper — usage: build.bat [test|run]
├── build.ps1               # PowerShell build script (csc.exe, .NET 4.x)
└── src/
    ├── Core/
    │   ├── Models.cs           # CageTarget, DailyGoal, DailyStats, StateSnapshot
    │   ├── URLMatcher.cs       # URL normalisation + path-specific rule matching
    │   ├── Roasts.cs           # Roast engine — site-specific + 60+ generic lines
    │   ├── MathChallenge.cs    # Stage 4 two-step arithmetic generator
    │   ├── StateStore.cs       # JSON persistence, AddWebsite/AddApplication, MasterSwitchOff
    │   ├── HostsBlocker.cs     # hosts file editing, ipconfig /flushdns, UAC self-elevation
    │   ├── BrowserWatchdog.cs  # UI Automation browser tab monitor (STA thread)
    │   └── AppWatchdog.cs      # Process scanning, alias matching, termination
    ├── App/
    │   ├── Program.cs              # [STAThread] entry, single-instance mutex, tray setup
    │   ├── AppController.cs        # Dispatcher-based WPF controller
    │   ├── TrayPopoverWindow.cs    # Main WPF popover UI
    │   ├── UnblockGauntletWindow.cs# All 5 gauntlet stages
    │   ├── SmackdownWindow.cs      # "APP ARRESTED IN 4K" floating overlay
    │   ├── TrayIconFactory.cs      # GDI+ dynamic tray icons
    │   ├── UiHelpers.cs            # Dark theme + shared WPF helpers
    │   └── app.manifest            # DPI-aware per-monitor V2
    └── Tests/
        └── Program.cs          # 176 unit + integration tests
```

---

### macOS 14+

Requires macOS 14+ and Swift (Command Line Tools — no full Xcode needed).

```sh
# Run unit tests
make test

# Build, ad-hoc sign, install to /Applications/Birdcage.app, and launch
make install

# Remove the app
make uninstall
```

If you installed the 1-click password-free helper and want to remove it:

```sh
sudo /usr/local/libexec/birdcage-hosts unblock
sudo rm -f /usr/local/libexec/birdcage-hosts /etc/sudoers.d/birdcage
```

---

## Technical notes (Windows)

- **UI Automation apartment:** Browser watchdog runs on a dedicated **STA thread** — required for `AutomationElement` APIs.
- **Redirect without clipboard:** Browser tab redirect uses **Unicode SendInput** (synthesised keystrokes), never touches the clipboard.
- **BFS depth cap:** UI Automation tree walk is capped at 9 levels and skips `ControlType.Document` and `Chrome_RenderWidgetHostHWND` to avoid descending into the entire page DOM.
- **Hosts file format:** One entry per line (`0.0.0.0 hostname`) for Windows DNS Client / WinSock compatibility. Multi-host-per-line formats cause silent resolution failures on Windows.
- **Protected processes:** `explorer`, `taskmgr`, `birdcage`, `svchost`, `winlogon`, `csrss`, `lsass`, `services`, `dwm`, `audiodg`, `cmd`, `powershell` can never be caged.
- **Self-elevation:** `hosts` writes that need admin re-launch the same binary with `--hosts-action block|unblock` and `Verb = "runas"`, passing the host list via a temp file.
- **Coward Pulls are permanent:** `MasterSwitchOff()` logs to `CowardPulls` in `state.json`. There is no delete.
