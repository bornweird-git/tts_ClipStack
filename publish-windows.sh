#!/usr/bin/env bash
# Builds dist/windows-<arch>/ClipStack.exe from macOS or Linux.  Usage: ./publish-windows.sh [x64|arm64]
set -euo pipefail
cd "$(dirname "$0")"
ARCH="${1:-x64}"
dotnet publish src/ClipStack -c Release -r "win-$ARCH" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -o "dist/windows-$ARCH"
echo "Built dist/windows-$ARCH/ClipStack.exe"
