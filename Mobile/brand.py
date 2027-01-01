"""Apply the game icon, landscape orientation and version to Capacitor projects."""
import json
import plistlib
from pathlib import Path

from PIL import Image

version = json.loads(Path("package.json").read_text())["version"]
crest = Image.open("../Assets/Resources/Crest.png").convert("RGBA")
navy = "#071d34"


def update(path, before, after):
    path.write_text(path.read_text().replace(before, after))


def icon(path, ratio, transparent=False):
    with Image.open(path) as template:
        size = template.size
    side = int(min(size) * ratio)
    logo = crest.resize((side, side), Image.Resampling.LANCZOS)
    image = Image.new("RGBA" if transparent else "RGB", size, None if transparent else navy)
    image.paste(logo, ((size[0]-side)//2, (size[1]-side)//2), logo)
    image.save(path)


android = Path("android/app/src/main")
if android.exists():
    manifest = android / "AndroidManifest.xml"
    if "screenOrientation" not in manifest.read_text():
        update(manifest, 'android:name=".MainActivity"',
               'android:name=".MainActivity" android:screenOrientation="sensorLandscape"')
    update(Path("android/app/build.gradle"), 'versionName "1.0"', f'versionName "{version}"')
    res = android / "res"
    update(res / "values/ic_launcher_background.xml", "#FFFFFF", navy)
    for path in res.glob("mipmap-*/ic_launcher*.png"):
        foreground = "foreground" in path.name
        icon(path, .64 if foreground else 1, True)
    for path in res.glob("drawable*/splash.png"):
        icon(path, .28)

ios = Path("ios/App/App")
if ios.exists():
    info = ios / "Info.plist"
    settings = plistlib.loads(info.read_bytes())
    for key in ("UISupportedInterfaceOrientations", "UISupportedInterfaceOrientations~ipad"):
        settings[key] = ["UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight"]
    settings["UIRequiresFullScreen"] = True
    settings["UIStatusBarHidden"] = True
    settings["UIViewControllerBasedStatusBarAppearance"] = False
    info.write_bytes(plistlib.dumps(settings))
    update(Path("ios/App/App.xcodeproj/project.pbxproj"), "MARKETING_VERSION = 1.0;",
           f"MARKETING_VERSION = {version};")
    for path in (ios / "Assets.xcassets").rglob("*.png"):
        icon(path, .88 if "AppIcon" in path.name else .14)
