# Testing

Four layers, from fastest to slowest. Run the first two before every commit; the device pass
before every Play upload.

| Layer | Where | Count | Time | Run |
|---|---|---:|---:|---|
| Core unit tests | `tests/NuggetCreek.Core.Tests` | 490 | < 1 s | `dotnet test tests/NuggetCreek.Core.Tests` |
| PlayMode tests | `Assets/Tests/PlayMode` | 40 | ~3 min | `Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults <file>` (editor closed) |
| Balance bot | `tests/NuggetCreek.Balance` | 5 runs x 35 game days | ~25 s | `dotnet run --project tests/NuggetCreek.Balance` |
| Device pass | `scripts/android-device-tests.sh` | 8 steps | ~8 min | build a dev or measure APK, connect a phone, run the script |

`scripts/android-measure.sh` stays the performance check (APK size, PSS and FPS after two
minutes of taps).

`scripts/android-events.sh` records a human playtest: a development build prints every
analytics event to the device log (`[NC-Event] name key=value ...`), the script saves them
to `Builds/playtest-<time>.log` until Ctrl+C and prints the count per event, the time spent on
each screen and the progress timeline. It also turns on Firebase DebugView for the game while
it runs. `--summary <log>` prints the summary of an older log again.

## Core unit tests

Every rule in `NuggetCreek.Core` without Unity: economy formulas (parity with the reference
implementation in the design doc tools), offline earnings and the trusted clock, saves and
migrations, the cloud backup rules, shop, IAP grants, ads pacing, notifications, daily systems, prestige, compliance.
`NormalizeTests` covers saves that are signed but out of range: negative amounts, more creeks,
tiers or Amos levels than this build or its Remote Config has, unknown daily job kinds.

## PlayMode tests

`GreyboxSmokeTests` press the real buttons of the code-built UI through each feature: the
age screen, onboarding locks, Amos, tiers, crew, Mother Lode, chests, better gear swapping in,
rebirth through its claim card, daily, shop, offline return, interstitial timing, settings and
data deletion, save reload. On the
main screen: gold enters at the top and drifts down only in the water lanes beside the
dredge, never on a bank or under the hull; every dredge tier shows (one screenshot each),
a tier bought behind the Upgrades panel waits for it to close, then arrives with its flash
and caption, and a rebirth swaps back without them; with the local art, the bucket chain
slides and the clamshell bucket dips; a catch flies to the chest and is gone once it lands;
a new creek starts the journey with the creek's name. Screenshots switch the resolution
right before they render, so short-lived effects (smoke, sparkles) can sit off place in them.

`TutorialTests` start from a fresh save and play each of Old Pete's lessons: the first
lesson talks and then waits for gold, the shovel lesson leads through the Upgrades panel, the
Amos lesson hires him, and the chest stays on the water until it is caught. The free hire
points at the offer, the first boss opens the Collection, and the claim lesson stakes a new
claim. Each step is pressed through the veil, and only the cued control may take the tap.

`RobustnessTests` look for what a feature test does not:

- **Save round trip.** Every public field of `PlayerProgress` is moved off its default,
  saved through `SaveStore` and loaded back. A new field that `SaveStore` forgets fails here.
- **Damaged saves.** Foreign text (bad signature) and signed but broken JSON start a fresh
  game; a signed save full of out-of-range values loads and survives 400 random presses.
- **Random presses.** A seeded monkey presses any reachable button and swipes the creek:
  2500 steps with the debug column and everything unlocked, and 3000 steps from a fresh
  start at 30x speed with only what a new player can reach. Any logged error or exception
  fails the test, and the invariants (no negative or non-finite Dollars, Gems, levels;
  region in range) are checked every 50 steps.
- **Layout.** The age screen, the HUD and every panel at 16:9, 19.5:9, 20:9 (720p and
  1440p) and a 4:3 tablet: no control may leave the screen, and on the 1080 x 2340 and
  1080 x 2400 phones no control may be under 48 dp, Android's minimum touch target
  (`Ui.TapHeight`, 120 reference units). List items count for size, not position.
  The dredge and its chest stay inside the creek at all 10 tiers on every screen shape,
  the water lanes beside the hull stay at least 150 px wide, and no HUD control covers the
  chest.

## Device pass

`scripts/android-device-tests.sh [apk] [monkey-events]` backs up the phone's save, installs
the APK and runs: cold start (with `load_ms`), warm start, process killed in the background,
no network (Wi-Fi and data off), system font scale 1.3, a forced rotation, Android's monkey
(taps, drags and pinches only), and two memory checks: the game alone after the cold start
(< 300 MB) and after the monkey with ads shown (< 450 MB). Each step scans logcat for fatal
exceptions, ANRs and Unity exceptions and leaves a log and a screenshot in
`Builds/Android/device-tests/`. The save, font scale, rotation and network are restored at
the end even if a step fails.

Use a development APK for crashes (it logs more) and a measure APK for the memory number:
a development build adds about 50 MB of code.

## Results, 2026-09-28 (POT-LX1, Android 10, 2.7 GB RAM)

- No crash or Unity exception in any step, on either build.
- One ANR (input dispatch timeout) in the first monkey run on the measure APK, while the phone
  was under heavy load (load average 46, kswapd busy, the game at 4% CPU). It did not come
  back in two targeted repeats or a full 5000-event rerun. Watch for it in Play vitals.
- Cold start to `game_loaded`: about 3.4 s.
- PSS on the measure APK: 265-300 MB while playing; each rewarded ad adds 30-80 MB for a
  while (307, 319, 371, 332 MB after four ads in a row), so it moves around but does not
  climb. After 5000 monkey events it was 408 MB. The design doc budget is therefore split:
  the game < 300 MB, < 450 MB with an ad shown.

## Found and fixed by these tests

- A signed save with more creeks than the catalog crashed every frame in `RegionName`;
  `PlayerProgress.Normalize` and `GameSession` now cap creeks, tiers, Amos, Guild, crew and
  daily jobs, and clear negative amounts and levels.
- Signed but broken JSON threw out of `SaveStore.Load`; it now starts a fresh game and
  reports `save_error` (`load`, `parse`).
- Tap targets under 48 dp: Settings (was 67x21 dp), the goal bar (24), Daily and Guild (29),
  Nuggets (42), shop tabs (46), daily job Claim and Reset perks (46), and the 100-unit chips
  and modal buttons. The top bar now has three rows (buttons and Dollars, Gems and status,
  the goal bar) and is 30 units taller.
- The tutorial veil drew nothing and took no taps: a `Graphic` added in code got no
  `CanvasRenderer`. The overlay now creates its objects with one.
- The claim bar was under 48 dp. It is now a gauge only, and taps on it reach the Guild
  badge above it.
- The balance bot failed its gate because one run of five ends a day before Echo Gorge
  (target day 28.3 of 30). A creek due in the run's last tenth may now miss in one run.
- The bot never spent spare Gems, so the shop's Extra Shift (2 h of income for 5 Gems) went
  unmeasured. Spending them opened creeks up to 47% early. Extra Shift is now capped per game
  day, the target player spends spare Gems on it, and the costs were recalibrated. The bot runs
  35 days so Echo Gorge is measured, not cut off. The opening session's creeks are judged on
  the player who watches no ads, the player they are solved for.

## Known gaps

- **Screens the layout test does not open**: the offline modal, crew candidates, chests and
  the Mother Lode were sized by hand; add them to `EveryPanelFitsCommonScreens` when their
  art lands.
- **Real purchases and real ads.** Store purchases run on the test sheet until the Play
  Console app and RevenueCat key exist; ads use Google's test units in development builds.
- **Play Games cloud backup**: the rules (which save wins, what a restore resets) are unit
  tested; the Play Games calls themselves wait for the Play Console app and its Play Games
  project. Until then every build runs without a cloud slot. Checklist in `docs/CLOUD_SAVE.md`.
- **Clock tampering on a device** needs a rooted phone; covered by the core tests only.
- **Low-end GPU and 30 FPS floor**: measured only on POT-LX1 (about 55 FPS).
- **Swipe input device path**: the tests call `CreekView.Sweep` directly; the touch-to-sweep
  wiring is checked by hand and by the device monkey.
