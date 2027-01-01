# Tideglass

[Play in the browser](https://nearbycoder.github.io/Tideglass/play/) · [Watch the trailer](https://nearbycoder.github.io/Tideglass/media/trailer.mp4) · [Download the game](https://github.com/nearbycoder/Tideglass/releases/latest)

Restore nine underwater reefs in 27 dives. Bank 23,250 pearls across the expedition and swim through three gates per dive. The first gate starts a clock. Beat it to win a gold medal, or finish at your own pace. Each gate also resets your dash and pulse, doubles the value of your catch and speeds up your extractor.

Bank your haul to buy upgrades. Puffer drones deposit their finds directly. Swap between jet fins, quick pulse, wide intake and overdrive at the station for free. Chain eight pearls to trigger Surge. Golden stars take one slot and usually pay four times the local price. Check the pause chart for each dive's special condition.

There is a treasure chest on the outer edge of each reef. Fire a pulse close to it to claim a relic. Each relic adds one pearl to every future pulse. From Orchid Narrows onward, clear the pearls inside a ring of bubbles to free a young turtle, recharge your pulse and trigger 12 seconds of Surge.

## Controls

- WASD moves. Aim with the mouse and hold the left button to extract pearls.
- Space fires a tidal pulse at the pearls in reach. The ring turns mint when the extractor has a target.
- Shift dashes in your direction of travel. Without movement input it dashes forward.
- E returns to the station, sells your haul and opens upgrades. Press E again to return to the same spot.
- P pauses. M toggles sound. Enter continues from the title, pause, station or completion screen.
- The browser version also supports aiming with the arrow keys or dragging if mouse capture is unavailable.
- On touch screens turn to landscape. Drag on the left to swim and hold on the right to aim and extract. Tap the tank to bank, or use the dash and pulse buttons on the right.

The game saves on the current device. Resuming starts at the reef entrance with your haul, cleared gates and upgrades. Earn medals in a single continuous swim. Choosing Play again after the final reef starts a fresh campaign.

## Unity

Open the Tideglass project folder in Unity Hub with Unity 6000.0.58f1. Open Assets/Scenes/Tideglass.unity and press Play. The scene builds at runtime. Use the desktop build profile to produce a standalone game. The native Linux build can be launched by running ./Tideglass.x86_64 from its extracted directory.

To build from the command line, install the required platform module and use the editor from the project root. Substitute StandaloneWindows64 or StandaloneOSX for the other desktop targets. Output goes to Builds.

    Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget StandaloneLinux64 -executeMethod Tideglass.Editor.Release.Build

## Artwork

The layered pearl crest is an editable Bloodshot project. To render it with Bloodshot 0.1.2 from the project root, run

    bloodshot project still ArtSource/Tideglass.json --at 0 --transparent --replace -o Assets/Resources/Crest.png

The original models are triangle meshes with per-face colors in Assets/Resources. The Unity renderer loads them into instanced batches. The Barlow Bold font uses the SIL Open Font License in Barlow-License.txt.

## Browser

Serve the extracted browser build directory over HTTP. For example, run python3 -m http.server 8080 there and open http://localhost:8080 in a WebGL-capable desktop browser.

The browser build uses the same C# simulation and interface as Unity, with a Three.js renderer and .NET WebAssembly. The Three.js license ships alongside the renderer. With .NET 8 and the wasm-tools workload installed, run these commands from the project root.

    dotnet publish Preview/Tideglass.csproj -c Release -o Builds/Web
    mkdir -p Site/play
    cp -R Builds/Web/wwwroot/. Site/play/
    python3 -m http.server 8080 --directory Site

GitHub Pages serves the contents of Site from the gh-pages branch. Include an empty .nojekyll file at the branch root so the browser can load play/_framework. Download buttons use the latest GitHub release.

## Mobile

The Android and iOS packages bundle the browser game locally using Capacitor 7. Generate a fresh shell with Node 22 and Python 3 with Pillow after building the browser game. The Android build uses JDK 21 and Android SDK 35. Xcode on macOS builds the iOS app with Swift Package Manager.

    cd Mobile
    npm ci
    mkdir -p www
    cp -R ../Builds/Web/wwwroot/. www/
    find www -type f \( -name '*.br' -o -name '*.gz' \) -delete
    npx cap add android
    npx cap add ios --packagemanager SPM
    npx cap sync ios
    python3 brand.py
    ./android/gradlew -p android :app:assembleDebug
    zip -qr Tideglass-iOS.zip ios/App ios/debug.xcconfig

For subsequent builds, replace the contents of www, remove the precompressed copies again, run npx cap sync and rerun the branding and packaging steps. Publish the Xcode ZIP with the release to trigger the unsigned IPA build. Sign the app with your team in Xcode before installing on iOS.
