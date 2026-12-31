#!/usr/bin/env bash
set -euo pipefail

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

GAME_DIR="${GORILLA_TAG_DIR:-}"
if [ -z "$GAME_DIR" ]; then
  for candidate in \
    "$HOME/.local/share/Steam/steamapps/common/Gorilla Tag" \
    "$HOME/.steam/steam/steamapps/common/Gorilla Tag"; do
    if [ -d "$candidate/Gorilla Tag_Data/Managed" ]; then
      GAME_DIR="$candidate"
      break
    fi
  done
fi

if [ -z "$GAME_DIR" ] || [ ! -d "$GAME_DIR/Gorilla Tag_Data/Managed" ]; then
  echo "ERROR: Gorilla Tag install not found. Set GORILLA_TAG_DIR=/path/to/Gorilla Tag" >&2
  exit 1
fi

M="$GAME_DIR/Gorilla Tag_Data/Managed"
B="$GAME_DIR/BepInEx/core"
P="$GAME_DIR/BepInEx/plugins"

DOTNET="${DOTNET_BIN:-$(command -v dotnet || echo "$HOME/.dotnet/dotnet")}"
SDK_LINE="$("$DOTNET" --list-sdks | tail -n 1)"
SDK_VER="$(echo "$SDK_LINE" | awk '{print $1}')"
SDK_ROOT="$(echo "$SDK_LINE" | sed -E 's/.*\[(.*)\]/\1/')"
CSC="$SDK_ROOT/$SDK_VER/Roslyn/bincore/csc.dll"

mkdir -p "$PROJECT_DIR/bin/Release"

# Prefer the same real ComputerInterface assembly used by the local .csproj.
# The dependency archive contains two copies; choose the explicit canonical path first.
CI_REF=""
for candidate in \
  "$P/computer interface/ComputerInterface/ComputerInterface.BepInEx.dll" \
  "$P/ComputerInterface/ComputerInterface.BepInEx.dll"; do
  if [ -f "$candidate" ]; then
    CI_REF="$candidate"
    break
  fi
done

CI_TMP_STUB=""
if [ -n "$CI_REF" ]; then
  echo "Using real ComputerInterface reference: $CI_REF"
else
  echo "WARNING: ComputerInterface.BepInEx.dll not found; using CI reference stub." >&2
  mkdir -p "$PROJECT_DIR/bin/Release/_stubs"
  CI_TMP_STUB="$PROJECT_DIR/bin/Release/_stubs/ComputerInterface.dll"
  "$DOTNET" "$CSC" \
    -target:library \
    -nostdlib+ \
    -noconfig \
    -langversion:latest \
    -out:"$CI_TMP_STUB" \
    -r:"$M/mscorlib.dll" \
    -r:"$M/netstandard.dll" \
    -r:"$M/System.dll" \
    -r:"$M/System.Core.dll" \
    "$PROJECT_DIR/ci/RefStubs/ComputerInterface.cs"
  CI_REF="$CI_TMP_STUB"
fi

RES_ARGS=()
for wav in "$PROJECT_DIR"/Resources/Sounds/*.wav; do
  [ -f "$wav" ] || continue
  RES_ARGS+=("-resource:$wav,ShitBucketMod.Sounds.$(basename "$wav")")
done

"$DOTNET" "$CSC" \
  -target:library \
  -optimize+ \
  -nostdlib+ \
  -noconfig \
  -langversion:latest \
  -unsafe+ \
  -out:"$PROJECT_DIR/bin/Release/GTagShitMod.dll" \
  -r:"$M/mscorlib.dll" \
  -r:"$M/netstandard.dll" \
  -r:"$M/System.dll" \
  -r:"$M/System.Core.dll" \
  -r:"$B/BepInEx.dll" \
  -r:"$B/0Harmony.dll" \
  -r:"$P/utilla.dll" \
  -r:"$CI_REF" \
  -r:"$M/Assembly-CSharp.dll" \
  -r:"$M/PhotonUnityNetworking.dll" \
  -r:"$M/PhotonRealtime.dll" \
  -r:"$M/Photon3Unity3D.dll" \
  -r:"$M/UnityEngine.dll" \
  -r:"$M/UnityEngine.CoreModule.dll" \
  -r:"$M/UnityEngine.PhysicsModule.dll" \
  -r:"$M/UnityEngine.IMGUIModule.dll" \
  -r:"$M/UnityEngine.TextRenderingModule.dll" \
  -r:"$M/UnityEngine.AudioModule.dll" \
  -r:"$M/UnityEngine.ParticleSystemModule.dll" \
  -r:"$M/UnityEngine.JSONSerializeModule.dll" \
  -r:"$M/UnityEngine.UnityWebRequestModule.dll" \
  -r:"$M/UnityEngine.UnityWebRequestAudioModule.dll" \
  -r:"$M/UnityEngine.XRModule.dll" \
  -r:"$M/Unity.InputSystem.dll" \
  "${RES_ARGS[@]}" \
  "$PROJECT_DIR"/*.cs

if [ -n "$CI_TMP_STUB" ]; then
  rm -rf "$PROJECT_DIR/bin/Release/_stubs"
fi

cp -f "$PROJECT_DIR/bin/Release/GTagShitMod.dll" "$P/GTagShitMod.dll"
echo "Built and installed (${#RES_ARGS[@]} embedded WAVs): $P/GTagShitMod.dll"
