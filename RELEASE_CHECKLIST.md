# Tetriblox — Release Checklist

Sprint 16 "Release Candidate" status. Current version: **1.0.0** (Unity 6000.0.0f1).

## Done this sprint

- **Admin/cheat code gated out of release builds.** `GameController.HandleAdminCheats()` and the WorldMap "ADMIN" button now only exist when `Debug.isDebugBuild` is true (Editor/Development builds) — neither ships in a real release build.
- **Debug logging cleaned up.** Per-frame `[3D_ALIGN]` log spam removed; remaining raw `Debug.*` calls routed through `ITetribloxLogger` (two intentional exceptions kept raw and commented: `Bootstrapper`/`GameController`'s pre-logger bootstrap failure paths, where the logger itself isn't available yet).
- **Three built-but-unwired screens connected:**
  - `InventoryPresenter` (booster inventory) — now opens from the WorldMap bottom nav's renamed "Inventory" tab (previously an unused "Themes" placeholder).
  - `BossHealthBarPresenter` — self-wiring boss HP bar now actually instantiated in `GameController`, so boss fights show a health bar instead of just particle effects.
  - Chest-opening loop — `ChestManager.OpenChest()` was never called from anywhere despite chests being granted via `RewardService`; WorldMap's header now has a working "Open Chest" button.
- **Dead code removed:** `ThemeManager.cs` (zero references, superseded by `ThemeData`/`AssetManager`), a few genuinely-unused local variables/fields (`TouchButtonJuice._isHovered`, stray corner-radius/spacing locals).
- **All compiler warnings fixed** (was silently ~90 due to an incremental-compile false negative masking the real count; now 0, verified on a fresh full recompile).
- **Versioning set:** Company `SMSPuzzle Studios`, bundle ID `com.mahmoodsameer.tetriblox` (Android/iOS/Standalone), version `1.0.0`. Stale "SPRINT 3" splash label replaced with a live `Application.version` read.
- **Procedural app icon** generated and assigned to every required Android/iOS/Standalone icon size (`Assets/_Project/Art/Icons/AppIcon_*.png`), matching the project's established "no art tool" convention.
- **Privacy Policy / Terms of Service placeholder screens** added (`LegalPresenter`, reachable from Settings), sourcing their URL from `RemoteConfigManager`/`remote_config.json` — swap the URL there, no code change needed.
- **Cloud Save verification tests added** (`Sprint13OnlineServicesTests`) covering `LocalCloudSaveService` SyncUp/SyncDown round-trip and the `ForceOffline` simulated-failure path.
- **RC smoke test** (`PlayModeVerifier.RunSprint16ReleaseCandidateSmokeTest`) boots the real Boot→WorldMap→Gameplay chain, exercises the new Inventory/chest wiring, and soaks Gameplay for several seconds while sampling `PerformanceMonitor` — passes clean.
- **Android**: `minSdkVersion` 23, `targetSdkVersion` pinned to 34 (was "Automatic", non-deterministic across build machines), ARM64-only.
- **iOS**: target OS version set to 15.0 (was a stale 13.0 default).
- 74/74 EditMode tests passing throughout.

## Intentionally deferred (not silently dropped)

- **Ads / IAP / Leaderboards / Cloud Save / Live Events remain local stubs.** No third-party SDK (AdMob, Unity IAP, PlayFab/Firebase/GPGS) is installed — this was an explicit decision this sprint, not an oversight. Each stub is documented in its own interface/implementation as intentionally honest (e.g. `LocalLeaderboardService` only ever shows the local player, `PurchaseServiceStub` auto-approves every purchase). Before a real monetized release, these need real backend/SDK integration with actual store credentials.
- **Android release keystore was explicitly NOT generated this sprint**, per your instruction. Signing is fully unconfigured. **Before publishing:** generate a release keystore yourself (`keytool -genkey -v -keystore release.keystore -alias tetriblox -keyalg RSA -keysize 2048 -validity 10000`), and **back it up somewhere safe outside this repo** — losing it means you can never publish an update to the same Play Store listing again. Do not commit the keystore file or its passwords to git.
- **iOS signing is unconfigured** (`appleDeveloperTeamID` blank, no provisioning profile). Needs your Apple Developer Program membership and Xcode.
- **Real Privacy Policy / Terms of Service URLs.** Currently placeholder URLs (`https://PLACEHOLDER-REPLACE-BEFORE-RELEASE.example.com/...`) in `Assets/Resources/RemoteConfig/remote_config.json` under keys `legal_privacy_policy_url` / `legal_terms_of_service_url`. Replace before submitting to any store — both Apple and Google require real, working links.
- **No real audio or art assets exist in the project at all** (`Assets/_Project/Audio`, `Assets/_Project/Art` are otherwise empty — everything visual is procedurally drawn in code). `AudioManager` is a logging-only stub with no actual sound playback. This is a content-creation gap, not a code bug — needs real sound design/audio assets before release.
- **Full localization retrofit** was already scoped out in Sprint 15 and remains so: only screens touched in Sprints 15-16 go through the real `JsonLocalizationService`; ~15 pre-existing screens still have hardcoded English strings.

## Cannot be completed in this environment

- **Android and iOS Build Support modules are not installed** in this Unity Hub installation (confirmed via `modules.json` — both show `installed: None`). No signed (or even unsigned) `.apk`/`.aab`/Xcode project could be produced here. **You'll need to install both modules via Unity Hub** (Preferences → Installs → Tetriblox's 6000.0.0f1 row → gear icon → Add Modules) before either platform build is possible at all.
- **Real on-device performance profiling** (Xcode Instruments, Android GPU Inspector) — the RC smoke test's frame-time/memory sampling runs unthrottled in batch mode and isn't representative of real device performance.
- **Physical device testing** — everything this sprint was verified via Editor batch-mode automation (compile, EditMode tests, PlayMode smoke tests). Nothing has been tested on a real phone/tablet.

## Manual steps before publishing

1. Install Android + iOS Build Support modules in Unity Hub.
2. Generate and securely back up a real Android release keystore; configure it in Player Settings → Publishing Settings.
3. Set up iOS signing in Xcode with your Apple Developer Team ID.
4. Replace the placeholder Privacy Policy / Terms of Service URLs in `remote_config.json` with real, published documents.
5. Decide on and integrate real Ads/IAP/Leaderboard/Cloud Save backends if monetization/social features are wanted at launch (currently fully deferred).
6. Produce or commission real audio (SFX/music) and any real art assets you want beyond the current procedural visuals.
7. Build and test on real Android and iOS devices — screen sizes, notches/safe areas, performance on lower-end hardware.
8. Prepare store listings: screenshots, store description, content rating questionnaire, app icon (already generated, at `Assets/_Project/Art/Icons/`), privacy policy/terms links (see #4).
9. Run `Tetriblox/Validate Release Readiness` (`ReleaseValidator`) and `Tetriblox/Generate App Icon` (`AppIconGenerator`) menu items one more time right before cutting the actual release build.
10. Final full playthrough on a real device, start to finish, before submitting to either store.
