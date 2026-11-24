#!/usr/bin/env bash
# Runs the package's EditMode tests headlessly, without opening the Editor.
#
#   scripts/run-editmode-tests.sh
#   UNITY_PATH="/path/to/Unity.app/Contents/MacOS/Unity" scripts/run-editmode-tests.sh
#
# Uses the Editor version pinned in ProjectSettings/ProjectVersion.txt. Exits non-zero if the
# run fails or any test fails. Results land in TestResults/ (git-ignored).
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
project="$repo_root/OpenWebView"
version="$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")"

unity="${UNITY_PATH:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity" ]]; then
  echo "Unity editor not found at: $unity" >&2
  echo "Install Unity $version, or set UNITY_PATH to its executable." >&2
  exit 1
fi

out="$repo_root/TestResults"
mkdir -p "$out"

status=0
"$unity" \
  -batchmode -nographics \
  -projectPath "$project" \
  -runTests -testPlatform EditMode \
  -testResults "$out/editmode.xml" \
  -logFile "$out/unity.log" || status=$?

if (( status != 0 )); then
  echo "EditMode tests failed (exit $status). Log: $out/unity.log" >&2
  exit "$status"
fi

echo "EditMode tests passed. Results: $out/editmode.xml"
