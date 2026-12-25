# Tumblepip

A 3D dice puzzle for Android. Pip runs on top of the dice, and the die underfoot rolls along. Put as many dice next to each other as the number they show, and they sink. For one player, or up to four on the same Wi-Fi.

Made with Unity 6000.7 LTS.

## Install a test build

Every branch, `master` included, has its own pre-release on the Releases page, named `Dev · <branch> · <newest version>`. Each push adds an APK to it, and earlier versions stay there. Open the page on your phone and tap the APK. It installs as Tumblepip Dev, next to the released app. A branch's pre-release is deleted with the branch.

## Publish on Google Play

Changes on `master` update a release pull request. Merging it builds the app and uploads it to Google Play, to internal testing unless the repository variable `PLAY_TRACK` says otherwise. The store listing is updated whenever [docs/store/listing](docs/store/listing) changes on `master`.

Both have to be [set up once](docs/setup.md).

## Develop

Open the folder in Unity Hub with the version in `ProjectSettings/ProjectVersion.txt`, then open `Assets/Tumblepip/Main.unity` and press Play. Move with the arrow keys or WASD.

[CLAUDE.md](CLAUDE.md) explains the structure, the tests and the conventions.
