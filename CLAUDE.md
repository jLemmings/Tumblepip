# Tumblepip

A 3D dice puzzle in Unity for Android, for one to four players on the same Wi-Fi. Repository setup is in `docs/setup.md`.

**Never commit or push.** Leave changes uncommitted for review.

**Keep this file current.** Update it in the same change when commands, structure or rules here stop being true.

## Commands

`Unity` is the editor from `ProjectSettings/ProjectVersion.txt`. Only one instance can have the project open; use a copy of the folder to run things side by side.

```sh
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/edit.xml -logFile Logs/edit.log
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/play.xml -logFile Logs/play.log
Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Tumblepip.Editor.Build.Android -output build/tumblepip.apk -logFile Logs/build.log
Unity -batchmode -quit -projectPath . -executeMethod Tumblepip.Editor.ProjectSetup.Run -logFile Logs/setup.log
python tool/ci/check_meta.py && python tool/ci/check_listing.py
```

Before finishing a change, both test suites must pass. Try changes to the view, input or build on a device or emulator too: builds leave out unused engine parts, which tests don't notice.

## Structure

All under `Assets/Tumblepip/`, one assembly per folder:

- `Domain/`: the rules. No Unity, no clock, no `System.Random`.
- `Net/`: sockets and finding games. No Unity. Sockets run on background threads; everything public is for the main thread.
- `Session/`: `MatchSession` is a game as the screens see it. `LocalSession` is solo, `HostSession` runs a game for others, `GuestSession` shows the host's.
- `Game/`: the app. `App.cs` connects everything, `View/` draws the board, `UI/` has the screens (UI Toolkit, styled in `Resources/Style.uss`), `Device/` has sound, saved data and Android features.
- `Editor/ProjectSetup.cs`: creates the scene, materials, icon and player settings. Change them there and run it, not by hand in the editor.
- `Tests/`: EditMode for rules, network and sessions. PlayMode uses the whole app through its buttons.

## Rules that are easy to break

- **The game must stay deterministic:** the same start and inputs give the same result. Use `SeededRandom` and count in ticks (30 per second).
- **The view only reads the state.** It works out every animation from `TicksLeft` and `Heading`, so guests see the same as the host.
- **Raise `Lan.Version`** when messages, snapshots or rules change. Otherwise phones with different versions join each other and break.
- **Data from the network is never trusted.** Damaged messages disconnect the sender; names go through `PlayerName.Clean`.
- **Stay on target SDK 36** until the app asks for `ACCESS_LOCAL_NETWORK`. From 37 on, Android blocks other phones on the Wi-Fi without it.
- **Don't use `GameObject.CreatePrimitive`.** It needs physics, which builds leave out. Use `Paint.Primitive`.
- **Load materials from `Resources`,** not with `Shader.Find`: builds drop shaders that no asset uses.
- **The name "Devil Dice", its characters, art and music belong to others.** Never use them, in the store texts either.

## CI and releases

- `ci.yml` runs on every push: tests, script checks, then the build. Every branch except Renovate's and release-please's also publishes a pre-release tagged `dev-<branch>`.
- `build.yml` is shared by `ci.yml` and `release-please.yml`. It builds with GameCI's Unity images and signs in a separate job. `tool/ci/sign.sh` fails if the certificate isn't the expected one.
- **The released app is never published on GitHub**, only on Google Play. `publish_play.sh` uploads to the track in the variable `PLAY_TRACK` (default `internal`). Google trusts the workflow on `master` directly, so there is no key.
- The version is in `version.txt` and only release-please changes it. The version code is worked out from it: 1.2.3 is 1002003.
- The Play listing is in `docs/store/listing/`. Keep it, `docs/store/README.md` and `PRIVACY.md` true when features, permissions or stored data change.
- CI fails below 90% line coverage of `Domain`, `Net` and `Session`.
- Before merging a Unity update from Renovate, check that GameCI has an image for it: `unityci/editor:ubuntu-<version>-android-4`.
- To build and publish an existing release, run `release-please.yml` by hand with its tag.
- Call scripts in workflows as `bash tool/ci/x.sh`. Files committed from Windows aren't executable.
- Check workflow changes with [actionlint](https://github.com/rhysd/actionlint).

Commit messages follow Conventional Commits (`feat:`, `fix:`, `chore:`, ...), because release-please derives versions and the changelog from them. Don't edit `CHANGELOG.md` or `version.txt` by hand.
