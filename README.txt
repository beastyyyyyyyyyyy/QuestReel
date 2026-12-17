QUEST REEL 1.2  |  Windows x64  |  Video quests only

Before starting
Discord discourages account automation and can restrict quest eligibility
or remove rewards. This is an unofficial app. Read Discord's rules before use.
https://discord.com/safety/platform-manipulation-policy-explainer
https://support.discord.com/hc/en-us/articles/18210965981847-Discord-Warning-System

1. Open the Discord desktop app in English. Maximize it on one monitor,
   select Quests > All Quests, and wait for the cards to load.
2. Run QuestReel.exe. No setup or administrator access is required.
3. Try Scan only. It scrolls to the top, then checks the full list
   without opening any quests. It can use the arrows on a featured row.
   Found counts unique video buttons. Select Featured to see the cards
   at the top of the page, including their type and current progress.
   Select Activity to return. Hover any shortened entry for details.
4. In Videos, search by title, reward, duration or the word Featured.
   Press Play beside a result for that video alone. Check several rows
   to build a queue. Select visible adds all matching videos. Your
   checked rows stay selected across searches. Clear resets both the
   search and the checked rows. The main button shows the scope and
   number of videos before you start.
   - Play selected includes all checked rows, even hidden ones.
   - With no checkmarks, Play matches uses the current search.
   - Play all includes all remaining videos in the scan.
   - Start queue before scanning checks the full live list.
   The app rechecks titles and rewards and plays in Discord page order.
   It skips missing matches. When playback stops, select Videos to
   return to the results. Finished videos and mobile redirects are
   disabled. Scan only replaces the list. Closing the app clears it.
5. Starting a queue minimizes Quest Reel. Keep Discord in front and watch
   there. Leave the mouse free while the app uses it. It returns to
   the top and scrolls down in overlapping steps. It waits and retries
   near the bottom so delayed rows have time to appear.
6. Press F8 to stop the queue. This leaves any current video open.
   Switching windows also stops the queue. Claim rewards yourself.

All signed-in accounts (optional)
Leave this box off for one account. Check it to use every signed-in
profile in Discord's desktop account switcher. Start from All Quests
with the Home sidebar visible and the profile menu closed.

- Check profiles counts signed-in profiles without switching accounts.
  Try it first. Finish voice calls before running a multi-account scan
  or queue. Call detection can miss an indicator.
- Scan accounts visits each profile and reports detected videos in
  Activity. It does not open videos.
- Play across accounts runs the full video queue for each profile.
  It starts with the active account. After checking the list it moves
  to the next account, including when no playable cards were found.
  This mode clears single-account results and ignores their filters.
- Account numbers in Activity refer to visit order. The app checks
  the active marker each time. Normal completion returns to the starting
  account. F8, focus loss, a login prompt or an unreadable menu stops
  further input, so the last profile may remain active.
- Only use accounts you own or are authorized to manage. Make sure
  the sidebar is visible in each profile. The app never adds accounts
  or enters passwords. It does not solve CAPTCHAs.

What it does
- Reads featured cards using their titles, progress, reward labels and
  icons. The banner artwork and promoted titles can change. Finished
  videos, mobile prompts, games and sponsored links stay out of playback.
- Discord currently links featured tiles to the regular quest grid.
  Quest Reel matches the reward there and uses the timed Watch button.
  Featured cards are not added a second time. Check in Activity means
  a featured video could not be paired with a Watch button. A changed
  layout, clipped text or missing sponsor can prevent a match.
- Reads the visible Discord window locally with Windows OCR. It does not
  save screenshots, send them anywhere, or ask for credentials.
- Looks for the English timed Watch button on Discord's blue background.
  Timed Resume also requires a video description. Other game buttons,
  purchases, claims and mobile-only cards are excluded.
- Dismisses a recognized Continue on your phone prompt with Escape.
  It does not decode QR codes. If it detects a verification prompt,
  it stops. It cannot handle CAPTCHAs.
- Watches for the player clock to reach the end. A Claim Reward label
  alone is insufficient. It exits with Escape and checks for the list
  again. Finished counts observed video endings, not Discord credit.
- Does not alter playback speed, spoof focus, simulate game activity,
  change Discord, or report progress to Discord.

Troubleshooting
Use Discord's standard dark theme, default zoom and English text.
Keep the window unobstructed. Wait for the page to load before starting.
Moving the mouse during a scroll can stop the run. Start again when
you can leave the pointer free.
If the player is paused, use Discord's own play control. If the app
cannot confirm the clock or player, use F8 and finish manually. Discord
may change layouts, and text recognition can miss or misread controls.
If cards are missed, check your zoom and try Scan only again.
Requires Windows 10/11 x64, .NET Framework 4.8 and Windows English OCR.
The local build is unsigned.

Testing
Live desktop testing covered the featured carousel, full-list scrolling,
a mobile skip and one selected video in the previous release. The
reward remained unclaimed. Multiple selections, video transitions and
phone prompts were checked with screenshots and simulated views.
Check profiles was tested in Discord with three signed-in profiles
and an active voice call. Account changes were simulated. A full live
run across profiles has not been verified.
Discord layout and language changes may affect recognition.

Building the source archive
The included build.ps1 uses the 64-bit .NET Framework compiler and the
latest installed Windows 10 or 11 SDK metadata. Extract the ZIP first. Running the
script builds QuestReel.exe beside the source files.
