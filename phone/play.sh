#!/bin/bash
# starts the emulated phone, installs the app, starts it and taps by phone/taps.txt; everything seen goes to out/
S=/usr/local/lib/android/sdk; export PATH=$S/platform-tools:$S/emulator:$PATH
mkdir -p out; . phone/run.env
adb() { command adb "$@" < /dev/null; }   # (adb reads what it is given: it had eaten the list of taps)
{ emulator -help-gpu; ls -la "$(dirname "$(readlink -f "$(command -v emulator)")")"/lib64/vulkan; } > out/emulator_gpu.txt 2>&1 || true
emulator -avd phone -no-window -no-audio -no-boot-anim -no-snapshot -gpu ${GPU:-swiftshader_indirect} -memory 8192 -cores 4 -partition-size 10240 $EMU > out/emulator.log 2>&1 &
adb wait-for-device
for i in $(seq 120); do [ "$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ] && break; sleep 5; done
echo "booted after $SECONDS s"; adb shell getprop ro.product.cpu.abilist; adb shell wm size
adb shell settings put system accelerometer_rotation 0; adb shell settings put system user_rotation 1
adb shell settings put global window_animation_scale 0; adb shell svc power stayon true
adb shell settings put global hide_error_dialogs 1
# (Android's own Photos timed out on the slow phone; its fall took the storage service with it, and that ends every app with a file open there: ours)
for q in com.google.android.apps.photos com.google.android.googlequicksearchbox com.google.android.adservices.api; do adb shell pm disable-user --user 0 $q | head -1; done
# (drawn in software: a third of the dots, so that a frame does not take a second)
adb shell wm size ${SIZE:-540x1200}; adb shell wm density ${DENSITY:-210}
adb shell settings put secure immersive_mode_confirmations confirmed   # (Android's own 'viewing full screen' card)
P=$($(ls -d $S/build-tools/* | sort -V | tail -1)/aapt2 dump badging app.apk | sed -n "s/^package: name='\([^']*\)'.*/\1/p"); echo "package $P"
T0=$SECONDS; adb install --no-streaming -r app.apk; echo "installed in $((SECONDS-T0)) s"
if [ -f libVkLayer_SF_chip.so ]; then
  adb root; sleep 5; adb wait-for-device; adb shell setenforce 0; adb shell getprop ro.debuggable
  adb shell mkdir -p /data/local/debug/vulkan; adb push libVkLayer_SF_chip.so /data/local/debug/vulkan/; adb shell chmod -R 755 /data/local/debug
  adb shell settings put global enable_gpu_debug_layers 1; adb shell settings put global gpu_debug_app "$P"; adb shell settings put global gpu_debug_layers VK_LAYER_SF_chip
  adb shell setprop debug.vulkan.layers VK_LAYER_SF_chip
fi
adb shell cmd gpu vkjson > out/vkjson.txt 2>&1; adb shell dumpsys SurfaceFlinger | grep -i 'GLES' > out/gl.txt; head -3 out/gl.txt; head -c 300 out/vkjson.txt
# (root before the log is followed: asked for later, for the threads' places, it restarts the phone's end of adb, and the log ended there: the app
# stood at its title after eight minutes and nobody heard it, 12-26)
adb root; sleep 5; adb wait-for-device
adb logcat -c; adb logcat -G 16M; adb logcat -v time > out/logcat.txt &
adb shell am start -n "$P/com.unity3d.player.UnityPlayerActivity" -e unity "'$ARGS'"
T0=$SECONDS; n=0
shot() { n=$((n+1)); adb exec-out screencap -p > "out/$(printf %03d $n)_$((SECONDS-T0))s_$1.png"; }
alive() { [ -n "$(adb shell pidof "$P" | tr -d '\r')" ]; }
mem() { adb shell dumpsys meminfo "$P" 2>/dev/null | grep -E "TOTAL( PSS|:)|TOTAL  " | head -1 | sed "s/^/$((SECONDS-T0)) s: /" >> out/memory.txt; }
# lines: "<seconds from the last line> <what> [x y [x2 y2 ms]]", x and y in thousandths of the screen
W=$(adb shell wm size | grep -o '[0-9]*x[0-9]*' | tail -1); A=${W%x*}; B=${W#*x}; [ "$A" -gt "$B" ] && { X=$A; Y=$B; } || { X=$B; Y=$A; }
echo "screen $X x $Y"
begun() { grep -q "Bootstrap: started" out/logcat.txt; }
# where the app's threads stand and which of them work (twice, so that a slow one can be told from a stuck one)
stacks() {
  local p; p=$(adb shell pidof "$P" | tr -d '\r'); [ -n "$p" ] || return 0
  { echo "== $((SECONDS-T0)) s"; adb shell top -H -b -n 1 -p "$p" | head -25; adb shell "debuggerd -b $p"; } > "out/stacks_$1.txt" 2>&1
}
# the taps mean nothing until the title stands: waited for ten minutes (the emulated Vulkan unpacks our pictures on the processor), or for WAIT times ten seconds, and said if it never comes
for i in $(seq ${WAIT:-60}); do
  sleep 10; begun && break; alive || break
  [ $((i % 12)) = 6 ] && { shot waiting; mem; }; [ $i = 24 ] && stacks 1; [ $i = 58 ] && stacks 2
done
begun && echo "the app stood after $((SECONDS-T0)) s" || { echo "the app never came to its title in $((SECONDS-T0)) s"; LATE=1; shot late; mem; }
while read -r wait what a b c d ms; do
  [ -z "$wait" ] && continue; [ "${wait:0:1}" = "#" ] && continue
  sleep $((wait*${SLOW:-1}))   # (Vulkan here draws a frame in seconds at first: its waits are SLOW times as long)
  if ! alive; then echo "the app is gone after $((SECONDS-T0)) s"; shot gone; GONE=1; break; fi
  case "$what" in
    tap) adb shell input tap $((X*a/1000)) $((Y*b/1000));;
    drag) adb shell input swipe $((X*a/1000)) $((Y*b/1000)) $((X*c/1000)) $((Y*d/1000)) ${ms:-400};;
    back) adb shell input keyevent 4;;
    home) adb shell input keyevent 3;;
    key) adb shell input keyevent $a;;
    open) adb shell monkey -p "$P" -c android.intent.category.LAUNCHER 1 > /dev/null;;
    text) adb shell input text "$a";;
    shot) shot "${a:-look}"; mem;;
    # the measuring tour gone round the whole country (asked for by the argument -tour-everywhere): waited for, at most <a> minutes, a look every two
    # minutes (the key is held two seconds: pressed and let go within one frame of a seventh of a second the game never saw it down, and the first
    # tour stood 70 minutes in the first yard, 12-26)
    tour) for i in $(seq 20); do adb shell input keyevent --duration 2000 134 2>&1 | grep -qi "error\|usage\|exception\|unknown" && adb shell input keyevent --longpress 134; sleep 10; grep -q "MeasureTour: begun" out/logcat.txt && break; done
      for i in $(seq $((a*6))); do
        sleep 10; grep -q "MeasureTour: went round" out/logcat.txt && { echo "went round the country after $((SECONDS-T0)) s"; break; }; alive || break
        [ $((i % 12)) = 0 ] && { shot tour; mem; }
      done; grep -q "MeasureTour: went round" out/logcat.txt || { echo "the tour did not come to its end in $a minutes"; LATE=1; };;
  esac
done < <([ -n "$LATE" ] || cat phone/taps.txt)
shot end; mem
mkdir -p out/files; adb pull /sdcard/Android/data/$P/files/. out/files 2>&1 | tail -1; find out/files -type f -size +20M -delete
adb logcat -d -b crash -v time > out/crash.txt
grep -E "Unity|DEBUG|AndroidRuntime|lowmemorykiller|ActivityManager.*$P" out/logcat.txt > out/unity.txt
wc -l out/*.txt; head -c 3000 out/crash.txt; tail -40 out/unity.txt; cat out/memory.txt
adb emu kill || true
[ -z "$GONE$LATE" ] || exit 1
