#!/usr/bin/env bash
# Playtest event log: records every analytics event a development build sends while someone
# plays on the connected phone, then prints a summary (what was done, in what order, how long
# each screen was up, where the tutorial stopped).
#
# A development build prints each event to the device log as "[NC-Event] name key=value ...",
# with the common snapshot (creek, tier, Gems, play minutes ...). Release builds do not.
# The script also turns on Firebase DebugView for the game, so the same events show live in
# the Firebase console (Analytics > DebugView) while it runs; it turns it off at the end.
#
# Usage:
#   scripts/android-events.sh [log]       record until Ctrl+C (default: Builds/playtest-<time>.log)
#   scripts/android-events.sh --summary log   summarise a recorded log again
set -euo pipefail

PKG=com.yilkgames.nuggetcreek
TAG='[NC-Event]'

summarise() {
    local log=$1
    [ -s "$log" ] || { echo "no events in $log" >&2; return 1; }
    echo
    echo "== $(wc -l < "$log") events in $log"
    echo
    echo "-- count per event"
    awk '{ print $3 }' "$log" | sort | uniq -c | sort -rn
    echo
    echo "-- time per screen (seconds, from screen_view prev_secs)"
    awk '$3 == "screen_view" {
            prev = ""; secs = 0;
            for (i = 4; i <= NF; i++) {
                split($i, kv, "=");
                if (kv[1] == "prev_screen") prev = kv[2];
                if (kv[1] == "prev_secs") secs = kv[2];
            }
            if (prev != "") { total[prev] += secs; visits[prev]++ }
         }
         END { for (s in total) printf "%7d s  %3d visits  %s\n", total[s], visits[s], s }' "$log" | sort -rn
    echo
    echo "-- progress timeline"
    grep -E ' (tutorial_[a-z]+|first_manual_catch|idle_unlocked|feature_unlock|upgrade_buy|tier_up|region_unlock|wall_hit|prestige[a-z_]*|goal_complete|crew_candidate|chest_open|mother_lode|offline_claim|ad_rewarded|iap_[a-z]+|session_end) ' "$log" \
        | awk '{ line = $1 " " $2 " " $3; for (i = 4; i <= NF; i++) if ($i !~ /^(creek|tier|prestige_n|crew_n|amos_lvl|guild_lvl|gem_bal|dollar_log10|session_n|mins_since_install|secs_since_install)=/) line = line " " $i; print line }'
}

if [ "${1:-}" = "--summary" ]; then
    summarise "${2:?log file}"
    exit
fi

mkdir -p Builds
LOG=${1:-Builds/playtest-$(date +%Y%m%d-%H%M%S).log}

echo "device: $(adb shell getprop ro.product.model | tr -d '\r')"
adb shell pm list packages | grep -q "$PKG" || { echo "$PKG is not installed" >&2; exit 1; }
adb shell setprop debug.firebase.analytics.app "$PKG"
adb logcat -c

finish() {
    trap - INT TERM
    adb shell setprop debug.firebase.analytics.app .none. || true
    summarise "$LOG" || true
}
trap finish INT TERM

echo "recording to $LOG; play on the phone, Ctrl+C to stop"
# "-v time": date and time first, then the tag; keep only our event lines, without the tag prefix.
adb logcat -v time -s Unity:I | tr -d '\r' | grep --line-buffered -F "$TAG" \
    | sed -u -E 's/^([0-9-]+ [0-9:.]+) .*\[NC-Event\] /\1 /' | tee "$LOG" || true
finish
