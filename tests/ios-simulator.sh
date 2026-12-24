#!/bin/bash
set -uo pipefail

APP=$1
OUT=$2
BUNDLE=in.iwayplus.maui.sample
ROOT=$(cd "$(dirname "$0")" && pwd)
PAGE="$OUT/page.log"
CONSOLE="$OUT/app.log"
mkdir -p "$OUT"
: > "$PAGE"
: > "$CONSOLE"
failed=0
summary=""

wait_for() {
  local file=$1 pattern=$2 seconds=$3
  for _ in $(seq "$seconds"); do
    grep -qE -- "$pattern" "$file" && return 0
    sleep 1
  done
  return 1
}

check() {
  local name=$1 result=PASS
  shift
  "$@" || { result=FAIL; failed=1; }
  summary+="$result $name%0A"
  echo "$result $name"
}

DEVICE=$(xcrun simctl create iwayplus-test "iPhone 16" com.apple.CoreSimulator.SimRuntime.iOS-26-0)
python3 "$ROOT/bridge-page/serve.py" "$PAGE" &
SERVER=$!
trap 'kill $SERVER; xcrun simctl delete "$DEVICE"' EXIT

xcrun simctl bootstatus "$DEVICE" -b
xcrun simctl install "$DEVICE" "$APP" || exit 1
xcrun simctl privacy "$DEVICE" grant location "$BUNDLE"
xcrun simctl location "$DEVICE" set 28.5674,77.3213

SIMCTL_CHILD_IWAYPLUS_MAP_URL="http://localhost:8130/index.html?auto=1" \
  xcrun simctl launch --console-pty "$DEVICE" "$BUNDLE" > "$CONSOLE" 2>&1 &

check "bridge present at document start" wait_for "$PAGE" 'at document start: true' 90
check "page commands reach the app" wait_for "$PAGE" 'ready sent: true' 10
check "app identifies itself as ios" wait_for "$PAGE" '"type":"hello".*"platform":"ios"' 15
check "adapter state reported" wait_for "$PAGE" '"type":"adapter"' 10
check "gps fix delivered" wait_for "$PAGE" '"type":"gps".*"latitude":28\.56' 30
check "screen reader state reported" wait_for "$PAGE" 'screenReader (true|false)' 5
check "custom command reaches the host" wait_for "$CONSOLE" 'Iwayplus command share' 15
check "speech starts" wait_for "$PAGE" 'speech .*"start"' 20
check "speech finishes" wait_for "$PAGE" 'speech .*"done"' 20
xcrun simctl io "$DEVICE" screenshot "$OUT/bridge.png"

xcrun simctl launch "$DEVICE" com.apple.Preferences > /dev/null
sleep 6
before=$(wc -l < "$PAGE")
xcrun simctl launch "$DEVICE" "$BUNDLE" > /dev/null
xcrun simctl location "$DEVICE" set 28.5680,77.3220
resumed() {
  for _ in $(seq 20); do
    tail -n "+$((before + 1))" "$PAGE" | grep -q '^counts ' && return 0
    sleep 1
  done
  return 1
}
check "page resumes after background" resumed
gaps() { ! grep -q '^gap ' "$PAGE"; }
check "no lost events" gaps

printf close > "$PAGE.command"
check "page can close the map" wait_for "$CONSOLE" 'Iwayplus map closed' 15
sleep 2
xcrun simctl io "$DEVICE" screenshot "$OUT/closed.png"
alive() { xcrun simctl spawn "$DEVICE" launchctl list | grep -q "$BUNDLE"; }
check "app still running" alive

lines() { cut -c1-260 | tr -d '\r' | sed 's/%/%25/g' | awk '{printf "%s%%0A", $0}'; }
echo "::notice title=iOS simulator checks::$summary"
echo "::notice title=Page log::$(grep -vE '^counts' "$PAGE" | head -25 | lines)"
if [ "$failed" = 1 ]; then
  echo "::error title=App output::$(tail -30 "$CONSOLE" | lines)"
fi
exit $failed
