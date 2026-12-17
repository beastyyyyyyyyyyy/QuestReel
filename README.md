# Quest Reel

Quest Reel is an unofficial Windows desktop app that finds Discord video quests, organizes them into a queue, and uses the visible player while you watch. Reward claims stay manual.

> **Account risk** —
> Discord warns against account automation. It can restrict access to Quests or remove rewards. Read [Discord's platform manipulation policy](https://discord.com/safety/platform-manipulation-policy-explainer) and [warning system](https://support.discord.com/hc/en-us/articles/18210965981847-Discord-Warning-System) before using this app.

## Start here

[Download Quest Reel for Windows x64](https://github.com/beastyyyyyyyyyyy/QuestReel/releases/latest/download/QuestReel.exe) · [Release notes and checksum](https://github.com/beastyyyyyyyyyyy/QuestReel/releases/latest)

1. Use Windows 10 or 11 x64 with .NET Framework 4.8 and English OCR installed. Open the Discord desktop app in English with the default dark theme and zoom.
2. Maximize Discord on one monitor and open **Home → Quests → All Quests**. Close any pop-ups.
3. Run **QuestReel.exe** and choose **Scan only**. Leave the mouse free and keep Discord in front. Press **F8** to stop.
4. Search the results, pick videos with the checkboxes, or use **Play** beside one video. **Featured** shows the carousel and **Activity** records outcomes for the current run.

The standalone Windows build is unsigned. No administrator rights are needed. See [the user guide](README.txt) for troubleshooting.

## Multiple accounts

**All signed-in accounts** is off by default. Use it only with profiles you have permission to operate. It uses Discord's visible [account switcher](https://support.discord.com/hc/en-us/articles/4412732047127-Discord-Account-Switcher-FAQ). Keep the Home sidebar visible on each profile.

| Control | What happens |
| --- | --- |
| Check profiles | Reads the account menu and counts profiles without selecting one or playing videos. |
| Scan accounts | Checks each profile and reports the number of eligible video cards. No videos are opened. |
| Play across accounts | Starts with the active profile, runs its full queue, and advances through the other profiles. Each gets its own list of previously seen cards. |
| F8 | Stops further input. The current profile or video can remain open. |

A successful run returns to the original account. Finish voice calls first. The app stops switching when it detects a call, but OCR can miss call indicators. Switching depends on readable menu entries, a visible active checkmark, and an unchanged set of profiles. If a switch cannot be confirmed, inspect Discord manually.

**Test coverage** — Check profiles recognized three profiles and an active call on a live desktop. Account changes and multi-profile playback were tested in simulation. A complete live run across accounts remains unverified.

## Privacy and limits

- The app processes visible window pixels with Windows OCR locally. It holds menu labels in memory during a run and displays account numbers in the log. It has no analytics, remote service, or screenshot archive.
- It uses mouse and keyboard input. It does not request login credentials, access Discord tokens, inject code into Discord, spoof progress, or claim rewards.
- It ignores game quests, skips mobile-only cards and dismisses recognized phone prompts. It cannot handle a login or CAPTCHA.
- Window overlap, inaccessible menus, changed layouts and OCR mistakes can cause missed cards or incorrect clicks. Stay present and use **F8** if the page looks wrong. A video ending in the log does not guarantee Discord credit.

## Build and test

Install a Windows 10 or 11 SDK with the unified Windows metadata and .NET Framework 4.8. Open PowerShell in the extracted source folder.

~~~powershell
.\build.ps1
.\build.ps1 -Test
~~~

The build uses the system C# compiler and WPF. The test command runs simulated account transitions without opening Discord. There are no package downloads in the build script.

## Contributions

Include your Windows version, Discord language and zoom, app version, and reproduction steps in bug reports. Remove usernames, direct messages, QR codes and any account identifiers before sharing images. Never include passwords or tokens.

Released under the [MIT license](LICENSE). This project is independent of Discord.
