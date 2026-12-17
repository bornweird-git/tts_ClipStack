#!/usr/bin/env bash
# Builds dist/ClipStack.app and dist/ClipStack-<version>-<arch>.dmg for macOS.  Usage: ./publish-mac.sh [arm64|x64]   (default: this Mac)
set -euo pipefail
cd "$(dirname "$0")"

ARCH="${1:-$(uname -m | sed 's/x86_64/x64/')}"
RID="osx-$ARCH"
VERSION=$(dotnet msbuild src/ClipStack -getProperty:Version -nologo | tr -d '[:space:]')
BUILD="dist/build-$RID"
APP="dist/ClipStack.app"

dotnet publish src/ClipStack -c Release -r "$RID" --self-contained true -o "$BUILD"

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$BUILD/." "$APP/Contents/MacOS/"

# App icon from the 1024px source
ICONSET="dist/ClipStack.iconset"
rm -rf "$ICONSET"; mkdir -p "$ICONSET"
for s in 16 32 128 256 512; do
  sips -z $s $s src/ClipStack/Assets/icon-1024.png --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
  sips -z $((s*2)) $((s*2)) src/ClipStack/Assets/icon-1024.png --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/ClipStack.icns"
rm -rf "$ICONSET"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>ClipStack</string>
  <key>CFBundleDisplayName</key><string>ClipStack</string>
  <key>CFBundleIdentifier</key><string>app.clipstack</string>
  <key>CFBundleExecutable</key><string>ClipStack</string>
  <key>CFBundleIconFile</key><string>ClipStack</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>LSUIElement</key><true/>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST

# Ad-hoc signature: required on Apple silicon, and lets macOS remember the Accessibility permission.
codesign --force --deep --sign - "$APP"
rm -rf "$BUILD"

# Disk image: the app next to a shortcut to /Applications, so installing is a drag from one to the other.
DMG="dist/ClipStack-$VERSION-$ARCH.dmg"
STAGE="dist/dmg-stage"
rm -rf "$STAGE" "$DMG"
mkdir -p "$STAGE"
cp -R "$APP" "$STAGE/"
ln -s /Applications "$STAGE/Applications"
# Newer macOS deprecates `hdiutil create` in favour of `diskutil image`; older macOS only has hdiutil.
if diskutil image create from --help >/dev/null 2>&1; then
  # Its progress output is noisy: show it only if it fails.
  if ! OUT=$(diskutil image create from --format UDZO --volumeName "ClipStack $VERSION" "$STAGE" "$DMG" 2>&1); then
    echo "$OUT" >&2; exit 1
  fi
else
  hdiutil create -volname "ClipStack $VERSION" -srcfolder "$STAGE" -format UDZO -ov "$DMG" >/dev/null
fi
rm -rf "$STAGE"

echo "Built $APP and $DMG ($RID)."
