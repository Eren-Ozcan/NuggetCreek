# Store listing and Play Console answers

Draft for the Play Console app (`com.yilkgames.nuggetcreek`). Graphics (icon, feature
graphic, screenshots) are not in this repo: `docs/store-assets-originals/` locally and the
private pictures repo.

Status (2026-11-22): the Play Console app exists (app id 4975582971534434156, developer
"Yilk Games"; created as Game, free, en-US, package `com.yilkgames.nuggetcreek` bound at
creation). Saved: privacy policy, app access, ads, target audience (13-15, 16-17, 18+), government,
financial, health, advertising ID (analytics, advertising, fraud prevention), Data safety as drafted
below, trader status (yes, Terms URL `https://yilkgames.com/privacy-policy/#terms`), main store
listing text and icon (draft), store settings (Game > Simulation; tags Incremental, Casual,
Business & Tycoons; contact email and website). Content rating submitted 2026-11-22 (owner accepted the IARC terms and the loot-box ratings):
ESRB Everyone, PEGI 3, IARC 3+, but USK 12, Australia Adult and Brazil 18+ because of paid random
items. Feature graphic and five captioned phone screenshots saved to the draft listing 2026-11-23. Saved changes wait on the Publishing overview;
nothing was sent for review.

## Main store listing (en-US, default language)

The game is English only, so the listing is English only.

**App name** (30 max, 28 used)

    Nugget Creek: Idle Gold Rush

**Short description** (80 max)

    Pan for gold, hire a crew and strike it rich along 20 frontier creeks.

**Full description** (4000 max)

    Grab your pan and head for the creek. Gold is shining in the water, and it is all yours.

    Nugget Creek is a relaxed idle game set in the old gold rush. Swipe the water to scoop up
    gold dust and Nuggets, sell your haul, and turn a muddy riverbank into a booming claim.
    Hire a crew that keeps panning while you are away, then come back to a pile of Dollars.

    SWIPE, COLLECT, GROW
    • One-handed play: swipe across the creek to collect everything you touch
    • Rare Nuggets sparkle, pulse and have their own shape, so you can spot them without
      relying on colour
    • Upgrade your shovel, pan and sluice to raise every catch

    HIRE A CREW
    • 16 prospectors, each with a skill of their own
    • Candidates wait ten minutes for your answer. No rushing, no reflexes needed
    • Level them up and watch the claim run itself

    TRAVEL 20 CREEKS
    • From quiet Willow Bend to the frozen Glacier Run and the rich Last Chance Lode
    • Every new creek brings richer gold and a new look
    • Start over with a rebirth for permanent bonuses and go further every time

    SOMETHING NEW EVERY DAY
    • The Mother Lode: a burst of gold that rewards quick hands
    • Daily jobs, a daily streak and the Daily Wash, with every reward and its odds listed
    • The Prospectors' Guild: level it up by playing
    • Gear chests with their contents shown up front

    PLAYS WHILE YOU ARE AWAY
    • Your crew keeps working after you close the game
    • Come back to your haul, or double it

    PLAY YOUR WAY
    • Vibration settings, a high contrast mode, and text that follows your phone's font size
    • Nothing important is told by sound alone
    • Your progress can be backed up to your Google Play Games account

    Nugget Creek is free to play. It offers optional in-app purchases, including items with
    random contents, and shows ads; a one-time purchase removes the ads.
    There are no real money prizes. All gold and Gems exist only in the game.

    Questions or ideas? Write to yilkgamesstudio@gmail.com
    Privacy Policy: https://yilkgames.com/privacy-policy/

Before publishing, check the full description against the build: every feature above must be
in the game that reviewers install.

**Rules the text keeps** (design doc 2, 14.2): no "gambling", "casino", "slot" or "spin"; the
no-real-money line stays; nothing addressed to children ("kids", "for children", cartoon-age
wording), so the game stays outside the Families programme; no other game or company names.

**Category and tags:** Games > Simulation (idle games sit there). Tags: the Turkish console offers no
Idle/Tycoon/Offline tags; saved: Incremental (Artımlı), Casual (Gündelik), Business & Tycoons.

**Contact details:** email `yilkgamesstudio@gmail.com`, website `https://yilkgames.com`.
**Privacy Policy URL:** `https://yilkgames.com/privacy-policy/`.

## App content answers

| Section | Answer |
|---|---|
| Privacy policy | `https://yilkgames.com/privacy-policy/` |
| App access | All functionality is available without special access (no login; Play Games sign-in is optional) |
| Ads | Yes, the app contains ads |
| Content rating | IARC questionnaire below |
| Target audience | 13-15, 16-17, 18 and over. Not 12 and under |
| Appeals to children | No. The store listing and art are not aimed at children |
| News app | No |
| Government app | No |
| Financial features | None |
| Health | No |
| Data safety | Draft below |
| Account deletion | The app creates no account. Data deletion URL: `https://yilkgames.com/account-deletion/#data-only` |
| Advertising ID | Yes, used for advertising and analytics (AdMob, Firebase). The `com.google.android.gms.permission.AD_ID` permission comes merged in from the ads SDK (present in the 0.1.0 dev APK) |

The game asks for an age range at first launch. Under 13 turns analytics and crash reports off
and marks every ad request as child-directed (`Core/Compliance.cs`). That is a safety net and does
not make the game child-directed.

## Content rating (IARC questionnaire)

Category: **Game**.

| Question | Answer | Why |
|---|---|---|
| Violence (any kind, including cartoon or fantasy) | No | Panning, hiring, upgrading. The Mother Lode is a gold rush event, not a fight |
| Fear / horror | No | |
| Sexuality, nudity | No | |
| Language (profanity, crude humour) | No | Old Pete's lines are friendly |
| Controlled substances (drugs, alcohol, tobacco) | No | No saloon drinking or tobacco shown. Recheck if art adds any |
| Gambling: real money | No | |
| Simulated gambling (casino games, betting) | No | The Daily Wash is a daily reward with listed odds, not a casino game. No slots, cards or roulette (design doc 2) |
| Users interact or exchange content | No | No chat, no sharing, no user-generated content |
| Shares the user's location with other users | No | |
| Digital purchases | Yes | Gems, offers, Remove Ads |
| Purchases include random items | **Yes** | Offers grant random crew members and gear cards; gear chests have random contents |
| Unrestricted internet access (web browser) | No | Only links to our privacy pages |

Expected result: ESRB Everyone, PEGI 3 (actual 2026-11-22: also USK 12, Australia Adult, Brazil 18+,
all from the random-items answer; removing paid random items and re-rating would lower them), with the notice **"In-Game Purchases (Includes
Random Items)"**. If a rating comes back higher, check the answer that caused it before accepting.

## Data safety (draft)

Base: the SDKs in the build (Firebase Analytics, Crashlytics and Remote Config; Google Mobile
Ads with UMP; RevenueCat; Play Games Saved Games; Unity) and the privacy policy on
yilkgames.com. Check the current Data Safety guidance of each SDK when filling in the form, as
SDK versions change what they collect.

**Overview**

| Question | Answer |
|---|---|
| Collects or shares any of the required user data types? | Yes |
| All user data encrypted in transit? | Yes. Every SDK and the time check use HTTPS |
| Can users request that data be deleted? | Yes: in-game Settings > Delete my data, and the deletion URL above |
| Independent security review | No |

**Data types**

| Type | Collected | Shared | Purpose | Optional? | Source |
|---|---|---|---|---|---|
| Location > Approximate location | Yes | Yes | Advertising or marketing, Fraud prevention | Required | AdMob (from IP address) |
| App activity > App interactions | Yes | Yes (AdMob) | Analytics, Advertising | Required | Firebase Analytics events, AdMob |
| App activity > Other actions (game progress) | Yes | No | App functionality | Optional (only when signed in to Play Games) | Play Games Saved Games |
| App info and performance > Crash logs | Yes | No | Analytics | Required | Crashlytics |
| App info and performance > Diagnostics | Yes | Yes (AdMob) | Analytics, Advertising | Required | Crashlytics, Firebase, AdMob |
| Device or other IDs | Yes | Yes | Analytics, Advertising, Fraud prevention | Required | Advertising ID (AdMob), Firebase app instance and installation IDs, RevenueCat anonymous app user ID |
| Financial info > Purchase history | Yes | No | App functionality, Analytics | Required | RevenueCat, `iap_*` events |

Not collected: name, email, contacts, precise location, photos, files, messages, audio,
health, web history, calendar. Personal info > User IDs is not collected: no accounts. The
Play Games player ID stays inside Google Play services and never reaches us.

Notes for the form:

- "Shared" follows Google's definition: data sent to a third party that is not a service
  provider acting for us. Firebase and RevenueCat act as processors (collected, not shared);
  AdMob uses data for its own advertising, so its types are shared.
- "Processed ephemerally": No.
- Under-13 players send no analytics or crash data, but the form describes the app as a
  whole, so the rows above stay "Required".
- Game progress in Play Games lives in the player's Google account. Declare it as
  collected once cloud save is live (`docs/CLOUD_SAVE.md`), and remove the row if the game
  ships without it.

## Before Faz 5 (closed test)

- [x] Play Console app created (2026-11-21), package `com.yilkgames.nuggetcreek`, "Game", free
- [x] "Ads: yes" declaration
- [x] Main store listing pasted from above, graphics uploaded from the pictures repo
      (512 icon, 1024x500 feature graphic, at least 4 phone screenshots with the final art)
- [ ] App content: every row of the table above, content rating certificate received
- [x] Data safety saved (2026-11-22; goes to review with the first release)
- [ ] AdMob app linked to the store listing (removes "Review required")
- [x] Play products (2026-11-23): all 15 `ShopCatalog` ids created and active as one-time
      products, each with one purchase option `buy` (backwards compatible), USD base price
      from `PriceCents`, auto-converted to every country (for example $0.99 = TRY 59.99).
- [x] RevenueCat (2026-11-23): project "Nugget Creek" (`d337c677`), Play app `appface3bb3e3`,
      public key in `RevenueCatKeys.Google`. All 15 products in the catalog (13 consumable;
      `nc.offer.gear_slot` and `nc.offer.remove_ads` non-consumable so Restore finds them).
      Service account `revenuecat-play-billing@nugget-creek` shows "Valid credentials".
      Real-time notifications: topic `projects/nugget-creek/topics/Play-Store-Notifications`
      (Google Play's notification account added as publisher by hand), set in Play Console
      Monetization setup for all one-time products; the test notification arrived.
- [x] IAP test with a licence tester on a phone (2026-11-24, internal test link
      `https://play.google.com/apps/internaltest/4700893021871782939`). Licence testers: the
      "Kapalı test testers" list (19 accounts, includes both test phones). Dev build of 0.1.2
      with the store fix: Remove Ads bought, a gem pack bought twice (consumed), and a
      reinstall restored Remove Ads. 0.1.3 from Play starts, loads the 15 products and
      restores Remove Ads.
- [x] Play Games project and cloud save test (`docs/CLOUD_SAVE.md`). Project, OAuth, credentials
      and Unity setup done 2026-12-01; device test passed and the Play Games project was
      published the same day (Console check 2026-12-23: "Yayınlandı", Saved games on, three
      Android credentials published). The two-phone conflict check is still open.
- [x] Firebase Android API key (2026-12-01): the Play app signing SHA-1 was missing from its
      allowed apps, so Firebase calls from Play installs were refused. It now allows the debug,
      upload and Play app signing SHA-1s.
- [x] First upload to internal testing (2026-11-23): 0.1.1 (101), released to the
      "Test devices" list (the two test phones). Built without a RevenueCat key, so its shop
      still uses the fake store. 0.1.2 (102) with the RevenueCat key replaced it the same day.
      0.1.2 hung on a blank screen at every start (the store configured RevenueCat before the
      SDK's Start had run); 0.1.3 (103, 2026-11-24) fixes it and replaced 0.1.2.
- [ ] Closed testing with 12 testers for 14 days, from the first build with the RevenueCat
      key (the "Kapalı test testers" list has 19 accounts). Sent to review 2026-11-24:
      track "Alpha", 0.1.3 (103) at full rollout, 177 countries plus the rest of the world,
      tester list "Kapalı test testers". The same submission finalised the store listing
      (no asset declared as AI-generated) and carried the queued App content forms and the
      category (Simulation). Google Play Games on PC was turned off in Advanced settings;
      Android XR stays on (default). The 14 days count from approval and tester opt-in.
      0.1.4 (104) replaced 0.1.3 on "Alpha" on 2026-12-22 (full rollout, sent to review through
      the API; Play Games cloud save, background upload fix, portrait feature fix, Pete's name
      plate at large font scales). The internal track stays on 0.1.3 (103).
- [x] Before applying for production: the pre-review check flagged
      `android.hardware.screen.portrait` as a required feature (Unity adds it to
      portrait-only builds, so some devices cannot install). Marked `required="false"` from
      0.1.4 (104) on.
