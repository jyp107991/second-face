# The store: what the release needs, and what it says

Spoiler-free. The app is `com.secondface.game`, "The Second Face". Google's rules below were read on 2026-12-22 (links at the end).

## 1. Where it stands
| Needed | State |
|---|---|
| A store bundle (AAB), the parts over the base's limit beside it, installed with it | `android.yml`, `package: store` |
| Target Android 16 (API 36): new apps and updates since 2026-08-31 | the build takes the newest SDK installed; its step "What it asks the phone for" prints the number |
| 64-bit, IL2CPP | `ProjectSetup.EnsurePlayerSettings` |
| No network permission | `Editor/Build/OfflineApp.cs`; the build fails if one comes back |
| Icon, 512 px and Android's two layers | `UI/AppIcon`, drawn by `tools/unity/icon` |
| Feature graphic, 1024 x 500 | `docs/store/feature.png`, drawn by `tools/unity/icon/feature.cjs` |
| Phone pictures, two at least | after the motion gate is green (the lock: people are in them) |
| The owner's signing key | the owner (§5) |

## 2. The listing
**Name** (30 at most): The Second Face

**Short** (80 at most): A turn-based RPG on a lawless frontier, ninety years after the Burn. Offline.

**Long**:

Ninety years ago the Burn ended one world. What grew over it is lawless, inventive and still arguing about who owns the water.

A stranger dies in front of you. In their coat is a photograph: a ruined city, a date forty-one years gone, and a face. It is yours, older.

THE SECOND FACE is a single-player, turn-based RPG with an overhead camera. Create a character, build a party, and follow the photograph across deserts, drowned towns, salvage camps and one enormous surviving city.

- One open world with no loading screens between locations.
- Turn-based tactical combat: cover, flanking, high ground, Overwatch, throwables, status effects and explosive objects, against enemies who use them too. Hit chance is shown with every modifier before you act.
- Quests with multiple solutions: talk, sneak, hack, craft, pay or fight.
- Local reputation. Every town and faction judges you by what you did there.
- Companions with their own quests, who can disagree with you, leave, or fall in love.
- Attributes, skills, perks and traits; crafting, repair and barter.
- Rare implants with powerful abilities and a cost to your mind.
- A full character creator, down to the shape of your face.
- No time limits. No quest fails because you took your time.

Plays offline. No advertisements, no purchases inside the game, no account, nothing collected.

For adults: violence, strong language, drugs and sexual themes.

*(Before publishing, check every line above against the build that goes up. The length of the game is left out until it has been played through by a person.)*

## 3. Privacy
**Policy text** (the store wants it on a web page; the page is the owner's to publish):

> The Second Face runs on your phone alone. It does not connect to the internet and does not ask for permission to. It collects nothing about you and sends nothing to anyone. Your saved games, your settings and a short record of errors stay in the game's own folder on your phone, and go when you remove the game, unless your phone's own backup keeps a copy. The game shows you the record of errors if you ask for it; it leaves your phone only if you send it yourself.

**Data safety form**: no data collected, no data shared. True as long as the app has no network permission (the build checks) and no package that reports anything: the one that could, Unity's Cloud Diagnostics, never used, was taken out on 2026-12-22.

## 4. Rating questionnaire (IARC)
Violence: yes, realistic, against people, with blood. Strong language: yes. Drugs: used, with their harm shown. Sexual content: themes and romance between adults, nothing shown. Gambling: card and dice games for the game's own money; no real money anywhere. Players do not meet or talk to each other. No location. Audience: 18 and over.

*(Whoever fills it in checks each answer against the content; a wrong one can take the app down.)*

## 5. What only the owner can do
1. **An account** on Play Console. A personal account made after 13 November 2023 must first run a closed test: at least 12 people, in it for 14 days without a break. Counting Google's own review, allow about three weeks. An organisation's account is reported to be exempt, but needs a D-U-N-S number.
2. **The signing key**: made once and kept for good; an app signed with another key does not update it. Into the repository's secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`. Never into chat or a file in the repository.
3. **The privacy page**, from §3.
4. **Without the store**: the APK installs directly. Since 30 September 2026 phones in Brazil, Indonesia, Singapore and Thailand refuse an app whose maker Google has not verified, unless it is installed by `adb` or through Google's longer route for advanced users; Google plans the same everywhere in 2027.

## 6. Sources
- Target API: https://support.google.com/googleplay/android-developer/answer/11926878
- Closed test: https://support.google.com/googleplay/android-developer/answer/14151465
- Developer verification: https://support.google.com/android-developer-console/answer/16561738 and https://developer.android.com/developer-verification
