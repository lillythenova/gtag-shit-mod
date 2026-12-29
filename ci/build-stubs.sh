#!/usr/bin/env bash
set -euo pipefail

# Compiles the pure signature-only reference stubs in ci/RefStubs/ into ci/out/
# so GitHub Actions (and contributors without Gorilla Tag installed) can compile ShitBucketMod.dll.

REPO_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
STUB_SRC="$REPO_DIR/ci/RefStubs"
OUT_DIR="${STUB_OUT_DIR:-$REPO_DIR/ci/out}"
mkdir -p "$OUT_DIR"

DOTNET_BIN="${DOTNET_BIN:-$(command -v dotnet || echo "$HOME/.dotnet/dotnet")}"
SDK_ROOT="$("$DOTNET_BIN" --list-sdks | tail -n 1 | sed -E 's/.*\[(.*)\]/\1/')"
SDK_VER="$("$DOTNET_BIN" --list-sdks | tail -n 1 | awk '{print $1}')"
CSC="$SDK_ROOT/$SDK_VER/Roslyn/bincore/csc.dll"

# Resolve UnityEngine.CoreModule + UnityEngine.PhysicsModule + netstandard reference assemblies
UNITY_DIR="${UNITY_REF_DIR:-}"
if [ -z "$UNITY_DIR" ]; then
  NUGET_ROOT="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
  UNITY_DIR="$(find "$NUGET_ROOT/unityengine.modules" -type f -name 'UnityEngine.CoreModule.dll' 2>/dev/null | head -n 1 | xargs -r dirname || true)"
fi
if [ -z "$UNITY_DIR" ] && [ -n "${GORILLA_TAG_DIR:-}" ]; then
  UNITY_DIR="$GORILLA_TAG_DIR/Gorilla Tag_Data/Managed"
fi
if [ -z "$UNITY_DIR" ] && [ -d "$HOME/.local/share/Steam/steamapps/common/Gorilla Tag/Gorilla Tag_Data/Managed" ]; then
  UNITY_DIR="$HOME/.local/share/Steam/steamapps/common/Gorilla Tag/Gorilla Tag_Data/Managed"
fi

if [ -z "$UNITY_DIR" ] || [ ! -f "$UNITY_DIR/UnityEngine.CoreModule.dll" ]; then
  echo "ERROR: Could not locate UnityEngine.CoreModule.dll (run 'dotnet restore -p:UseCiStubs=true' first)." >&2
  exit 1
fi

BCL_ARGS=()
if [ -f "$UNITY_DIR/mscorlib.dll" ] && [ -f "$UNITY_DIR/netstandard.dll" ]; then
  BCL_ARGS=("-nostdlib+" "-r:$UNITY_DIR/mscorlib.dll" "-r:$UNITY_DIR/netstandard.dll" "-r:$UNITY_DIR/System.dll" "-r:$UNITY_DIR/System.Core.dll")
else
  # Use netstandard2.1 ref pack from installed .NET SDK (case-insensitive for Linux!)
  NETSTD_DIR="$(find "$SDK_ROOT/.." -ipath '*netstandard.library.ref/2.1.*/ref/netstandard2.1' -type d 2>/dev/null | head -n 1 || true)"
  if [ -z "$NETSTD_DIR" ]; then
    NETSTD_DIR="$(find "${NUGET_PACKAGES:-$HOME/.nuget/packages}" -ipath '*netstandard.library.ref/2.1.*/ref/netstandard2.1' -type d 2>/dev/null | head -n 1 || true)"
  fi
  if [ -n "$NETSTD_DIR" ] && [ -f "$NETSTD_DIR/netstandard.dll" ]; then
    BCL_ARGS=("-nostdlib+" "-r:$NETSTD_DIR/netstandard.dll")
  else
    RUNTIME_DIR="$(dirname "$("$DOTNET_BIN" --list-runtimes | grep 'Microsoft.NETCore.App ' | tail -n 1 | sed -E 's/.*\[(.*)\]/\1/')")/$(basename "$("$DOTNET_BIN" --list-runtimes | grep 'Microsoft.NETCore.App ' | tail -n 1 | awk '{print $2}')")"
    BCL_ARGS=("-r:$RUNTIME_DIR/netstandard.dll" "-r:$RUNTIME_DIR/System.Runtime.dll" "-r:$RUNTIME_DIR/System.Collections.dll")
  fi
fi

compile_stub() {
  local name="$1"
  shift
  "$DOTNET_BIN" "$CSC" \
    -target:library \
    -noconfig \
    -langversion:latest \
    -nowarn:0067 \
    "${BCL_ARGS[@]}" \
    "$@" \
    -out:"$OUT_DIR/$name.dll" \
    "$STUB_SRC/$name.cs"
}

compile_stub "Photon3Unity3D"
compile_stub "PhotonRealtime" "-r:$OUT_DIR/Photon3Unity3D.dll"
compile_stub "PhotonUnityNetworking" "-r:$OUT_DIR/Photon3Unity3D.dll" "-r:$OUT_DIR/PhotonRealtime.dll"
compile_stub "Unity.InputSystem"
compile_stub "Utilla"
compile_stub "ComputerInterface"
compile_stub "Assembly-CSharp" \
  "-r:$UNITY_DIR/UnityEngine.CoreModule.dll" \
  "-r:$UNITY_DIR/UnityEngine.PhysicsModule.dll"

echo "Built 7 CI reference stubs in $OUT_DIR"
