# Birdcage

A menu bar / Windows system tray app that cages distracting websites and desktop applications with one click, hijacks sneaky browser tabs, arrests forbidden `.exe` apps in 4K, and forces you through an unskippable, humiliating 5-stage Walk of Shame to unblock — **plus an instant Master Off Switch** for when you genuinely need out with zero steps.

## Origin

Originally built for macOS from this prompt with [Amp](https://ampcode.com) using Gemini 4 Neon:

> dude, I need a fucking tool that stops me from opening twitter/x.com when I have it activated. I need a button in the menu bar that lets me block it. and then when I unblock it, it needs to make fun of me and it needs to be a fucking unskippable hassle. Like, I dont' want to block it for all eternity, but I need to stop cmd-tabbing to it. I need to focus on what my goals are for the day and get to those and not cmd-tab to twitter everytime I wait for an agent.

Extended for **Windows 10/11** with multi-browser tab hijacking, dynamic custom website & desktop app caging, real-time App Arrest Smackdowns, and an emergency Master Switch.

## What it does (Windows + macOS)

### Windows Edition (`windows/`)
- **Multi-Browser Tab Watchdog:** Uses Windows UI Automation to monitor open browser tabs across **Chrome, Microsoft Edge, Brave, Firefox, Opera / Opera GX, Vivaldi, Arc, Zen, LibreWolf, Waterfox, Floorp, Thorium**, and more (plus chromeless PWAs), immediately redirecting any caged URL to your local Focus Page (`http://127.0.0.1:48912/blocked`).
- **Dynamic Website Caging:** Input any domain (`reddit.com`, `youtube.com`, `instagram.com`, `twitch.tv`) or even path-specific rules (`youtube.com/shorts`, `reddit.com/r/all`), or tap 1-click Quick Presets. Adding new sites works dynamically **even while already caged**.
- **Dynamic Application Caging & App Arrests:** Input any `.exe` or app name (`discord`, `steam`, `spotify`, `valorant`, `telegram`), pick from currently running desktop apps, browse for an executable, or match window titles (`title:YouTube Music`). Trying to launch a caged app terminates it immediately and pops up a hilarious **App Arrested in 4K** Smackdown overlay staring at your unfinished goals.
- **Windows `hosts` File Blocking + 1-Click Admin Mode:** Locks domain rules in `C:\Windows\System32\drivers\etc\hosts` (1 host per line for Windows DNS Client reliability) and runs `ipconfig /flushdns`. Includes an optional 1-Click Admin scheduled task so locking never bugs you with UAC prompts again.
- **⚡ Master Switch (Turn Off Completely):** Right in the tray panel and tray right-click menu — immediately disarms everything and restores `hosts` with **zero humiliating steps**, logging a `Coward Pull` on your scoreboard.
- **Zero External SDKs Required:** Compiles directly using the `.NET Framework 4.x` (`csc.exe`) already built into Windows 10/11.

### macOS Edition (`Sources/`)
- **1-click blocking from the menu bar:** Blocks `x.com`, `twitter.com`, and their subdomains (`www`, `mobile`, `api`, `pro`, `tweetdeck`, `syndication`, `abs.twimg.com`, `pbs.twimg.com`) in `/etc/hosts` (IPv4 + IPv6) and flushes the macOS DNS cache.
- **Active browser tab watchdog:** Watches running browsers (Chrome, Brave, Arc, Safari) and immediately redirects any open or newly opened X/Twitter tab to a local focus page (`http://127.0.0.1:48912/blocked`) displaying your goals for the day (with working checkboxes) and a roast.
- **No sneaky exit:** While caged, `Quit` and `⌘Q` are disabled. Even if you force-kill the app, `/etc/hosts` stays blocked and Birdcage resumes in caged mode on relaunch.
- **Optional 1-click root helper:** Installs a tiny hardcoded root script at `/usr/local/libexec/birdcage-hosts` with a narrow `/etc/sudoers.d/birdcage` rule (`block`, `unblock`, `status` only) so locking never asks for your password again.
- **Daily goals & scoreboard:** Track today's goals right in the menu bar popover. They stare back at you on the blocked browser page and inside the unblock gauntlet.

<p align="center">
  <img src="screenshots/popover-open.png" alt="Birdcage menu bar popover unlocked" width="320" />
  <img src="screenshots/popover-caged.png" alt="Birdcage menu bar popover caged" width="320" />
</p>

![Blocked browser tab focus page](screenshots/blocked-page.png)

## The 5-Stage Walk of Shame

Every step has a big, inviting green **Never Mind — Back To Work** escape hatch. To actually unblock X, you have to survive all five stages:

### Step 1: Confront Your Goals
Shows how long you lasted, how many times you were caught peeking, your unfinished goals for the day, a roast, 4 pathetic excuses to pick from, and a 10-second mandatory timer that pauses if you switch away from the window.

![Step 1 — Confront Your Goals](screenshots/gauntlet-stage1.png)

### Step 2: Type Your Confession
Character-for-character humiliating confession. `⌘V`, Edit → Paste, right-click Paste, and drag-and-drop are all blocked and roast you if you try.

![Step 2 — Type Your Confession](screenshots/gauntlet-stage2.png)

### Step 3: Chase Your Dignity
Catch a tiny red target button 5 times inside a box while it dodges your cursor.

![Step 3 — Chase Your Dignity](screenshots/gauntlet-stage3.png)

### Step 4: Wake Up Your Prefrontal Cortex
Solve 3 two-step mental arithmetic problems in a row. Wrong answers roast you and replace the problem with a fresh one.

![Step 4 — Wake Up Your Prefrontal Cortex](screenshots/gauntlet-stage4.png)

### Step 5: The 15-Second Hold of Shame
Press and hold for 15 unbroken seconds while staring at your unfinished goals and live roasts. Letting go or switching windows resets the bar to `0.0s`. Surviving unlocks either a **15-Minute Pass (auto-relocks)** with a live menu bar countdown or a **Full Unblock**.

![Step 5 — The 15-Second Hold of Shame](screenshots/gauntlet-stage5.png)

## Build & Install

### Windows 10 / 11

No extra SDKs or Python packages required — uses Windows' built-in `.NET Framework 4.x` C# compiler (`csc.exe`):

```powershell
# Build Birdcage.exe and run all unit & live process-watchdog tests
.\windows\build.bat test

# Build and launch Birdcage in the Windows system tray
.\windows\build.bat run
```

The compiled binary is written to `windows\build\Birdcage.exe`. State persists in `%LOCALAPPDATA%\Birdcage\state.json`.

### macOS 14+

Requires macOS 14+ and Swift (Command Line Tools are enough — no full Xcode required).

```sh
# Run unit tests
make test

# Build, ad-hoc sign, install to /Applications/Birdcage.app, and launch
make install
```

To remove the app:

```sh
make uninstall
```

If you installed the 1-click helper and want to remove it too:

```sh
sudo /usr/local/libexec/birdcage-hosts unblock
sudo rm -f /usr/local/libexec/birdcage-hosts /etc/sudoers.d/birdcage
```
