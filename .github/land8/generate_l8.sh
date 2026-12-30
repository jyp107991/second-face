#!/usr/bin/env bash
# .github/land8/generate_l8.sh <out dir> (KM, LAND8, 2026-12-22) [gh_mb5: GEN.txt's second line names the processor, PREREG_MB_AMEND5 4]: on the GitHub runner, at the checkout of a LAND8 branch's G0 (made by
# mkbranch_l8.py), what Unity must generate, by the methods chain_land7.sh runs and in its order (chain_land7.sh l.236-312), each
# through tools/unity/editor.sh as $SP/unityrun.sh calls it here (the same wrapper, the same flags). It judges nothing: every record
# goes to <out dir> and place_l8.py judges them offline, by chain_land7.sh's conditions, before anything is put on the branch.
#   C   MotionImportPostprocessor.ConfigureAll           SC  StanceWidthBuild.Capture (the capture moved to <out>/stance)
#   SW  swcap_l8.py make (the seeded sidecars' blocks from the capture; the tree's stance_sidecar.py), stance_sidecar.py --check
#   SI  StanceWidthBuild.Reimport                        R   CombatAnimatorBuild.Rebuild     B  RefreshFacts     K  DerivedAssets.Check
#   T1  playmode RootMotionTableTests.WriteTheRootMotionStepTable          T3  export_applied_steps.py, then --check
# Records, per step <s>: logs/<s>.out (unityrun.sh's: start, editor.sh's output, end, exit), logs/<s>.<log or xml> (test-results files
# newer than its mark), rec/<s>_b.porc and rec/<s>_a.porc (git status --porcelain -uall, sorted), rec/<s>.sha256 (unity/Assets after it,
# mancheck_l3.py record), rec/<s>.settings (unity/ProjectSettings and unity/Packages), rec/<s>.stat (path, size, mtime of the files
# the step's records name). Then files/<path>: every path git status names at the end, as it is. A step that cannot run (its launch
# did not end 'exit 0', a refusal of swcap or the export) ends the job there: GEN.txt's last line names it.
set -u
OUT=${1:?usage generate_l8.sh out-dir}; G=.github/land8; TRS=unity/test-results
[ -f "$G/PINS.txt" ] && [ -f tools/unity/editor.sh ] || { echo "not at a LAND8 branch's checkout"; exit 2; }
mkdir -p "$OUT/logs" "$OUT/rec" "$OUT/stance" "$OUT/files" || exit 2
say(){ echo "$(date -u +%FT%TZ) $*" | tee -a "$OUT/GEN.txt"; }
porc(){ git status --porcelain -uall | LC_ALL=C sort > "$OUT/rec/$1.porc"; }
rec(){ python3 -I -B "$G/mancheck_l3.py" record "$PWD" "$OUT/rec/$1.sha256" > "$OUT/rec/$1.rec.txt" 2>&1
  (find unity/ProjectSettings unity/Packages -type f | LC_ALL=C sort | xargs -d '\n' sha256sum) > "$OUT/rec/$1.settings"; porc "$1_a"; }
# ul <step> <editor.sh args...>: one editor launch, as $SP/unityrun.sh makes one
# a launch lost to the licence server (its log names 143.002, 'maximum same user attempt', 408 or no licence, and the tree is as before
# it) is tried again after at least 5 minutes; every try counts against the job's three sign-ins in all ($LAND8_SIGNINS, the licence
# step's count); a lost launch that changed anything is a STOP. logs/<s>.out keeps every try, the last last.
lic_fail(){ local f; for f in "$OUT/logs/$1".*.log "$OUT/logs/$1.out"; do [ -f "$f" ] && grep -q -i -E "143\.002|maximum same user attempt|No valid Unity Editor license|Machine bindings don't match|status code 408|^no working licence" "$f" && return 0; done; return 1; }
ul(){ local s=$1 f rc t n w; shift; porc "${s}_b"; python3 -I -B "$G/mancheck_l3.py" record "$PWD" "$OUT/rec/${s}_pre.sha256" > /dev/null 2>&1
  for t in 1 2 3; do touch "$OUT/rec/mark_$s"; sleep 1
    echo "start $(date -u +%FT%TZ) $* (try $t)" >> "$OUT/logs/$s.out"; timeout -k 30 "${LAND8_STEP_LIMIT:-720}" tools/unity/editor.sh "$@" >> "$OUT/logs/$s.out" 2>&1; rc=$?
    for f in editmode.log playmode.log editmode-results.xml playmode-results.xml run.log; do
      [ -f "$TRS/$f" ] && [ "$TRS/$f" -nt "$OUT/rec/mark_$s" ] && scrub "$TRS/$f" "$OUT/logs/$s.$f" "$s.$f"; done
    echo "end $(date -u +%FT%TZ)" >> "$OUT/logs/$s.out"; echo "exit $rc" >> "$OUT/logs/$s.out"
    # an editor that hangs (seen twice at ab, last in run 52701224509: 21 minutes without a line; every step takes 1 to 5) is stopped and started once more, on the same tree
    if [ "$rc" = 124 ] || [ "$rc" = 137 ]; then [ "$t" = 1 ] && [ "$(git status --porcelain -uall | LC_ALL=C sort)" = "$(cat "$OUT/rec/${s}_b.porc")" ] && { say "$s: hung, stopped after ${LAND8_STEP_LIMIT:-720}s; once more"; sleep 5; continue; }; break; fi
    lic_fail "$s" || break
    python3 -I -B "$G/mancheck_l3.py" record "$PWD" "$OUT/rec/${s}_try$t.sha256" > /dev/null 2>&1
    cmp -s "$OUT/rec/${s}_pre.sha256" "$OUT/rec/${s}_try$t.sha256" && [ "$(git status --porcelain -uall | LC_ALL=C sort)" = "$(cat "$OUT/rec/${s}_b.porc")" ] \
      || { say "STOP at $s: try $t lost to the licence after the tree changed"; rec "$s"; fin; exit 1; }
    n=$(( $(cat "${LAND8_SIGNINS:-/dev/null}" 2>/dev/null || echo 3) + 1 )); [ "$n" -le 3 ] || { say "STOP at $s: lost to the licence; the job's three sign-ins are used"; rec "$s"; fin; exit 1; }
    echo "$n" > "$LAND8_SIGNINS"; w=$((300 + RANDOM % 300)); say "$s: try $t lost to the licence; sign-in $n of 3 in ${w}s"; sleep "$w"
  done; rec "$s"
  [ "$rc" = 0 ] || { say "STOP at $s: editor.sh exit $rc"; fin; exit 1; }; say "$s: exit 0 ($(grep -c 'error CS' "$OUT/logs/$s.run.log" 2>/dev/null || echo -) error CS)"; }
fin(){ local l p; git status --porcelain -uall | LC_ALL=C sort > "$OUT/rec/end.porc"
  while IFS= read -r l; do p=${l:3}; [ -f "$p" ] || continue; mkdir -p "$OUT/files/$(dirname "$p")" && cp -p "$p" "$OUT/files/$p"; done < "$OUT/rec/end.porc"
  (cd "$OUT/files" && find . -type f | sed 's#^\./##' | LC_ALL=C sort | xargs -r -d '\n' sha256sum) > "$OUT/FILES.sha256"
  for f in "$OUT"/rec/mark_*; do echo "$(basename "$f") $(stat -c %.9Y "$f")"; done > "$OUT/rec/marks.txt"
  (for f in tools/unity/motion/root_motion_steps.json tools/unity/motion/root_motion_paths.json "$TRS/root_motion_steps.txt"; do [ -e "$f" ] && echo "$f $(stat -c '%s %.9Y' "$f")"; done) > "$OUT/rec/t1.stat"
  say "records: $(wc -l < "$OUT/rec/end.porc") paths in git status at the end, copied to files/"; }
# scrub <log> <copy> <name>: the copy without the lines that could carry the account or a licence (the address, 'password', a licence
# file's XML); rec/scrub.txt counts them and how many of them also held 'error CS', 'Exception' or the GotoState line (place_l8.py
# stops on any: such a line would be hidden from its proofs). The licence file itself is never in <out>.
scrub(){ python3 -I -B - "$1" "$2" "$3" >> "$OUT/rec/scrub.txt" <<'PY'
import os, re, sys
src, dst, name = sys.argv[1:]; em = os.environ.get('UNITY_EMAIL', '') or '\0'
rx = re.compile(r'(?i)password|<license|developerdata|<signature|ulf')
keep, drop, risky = [], 0, 0
for l in open(src, encoding='utf-8', errors='replace'):
    if em in l or rx.search(l):
        drop += 1; risky += any(s in l for s in ('error CS', 'Exception', 'Animator.GotoState: State could not be found'))
    else: keep.append(l)
open(dst + '.tmp', 'w', encoding='utf-8').write(''.join(keep)); os.replace(dst + '.tmp', dst)
print(f'{name} dropped {drop} risky {risky}')
PY
  touch -r "$1" "$2"; }
declare -F say porc rec ul fin scrub lic_fail >/dev/null || { echo "the definitions did not load"; exit 2; }
: > "$OUT/rec/scrub.txt"
say "generate_l8 start: $(git rev-parse HEAD); root $PWD; this script $(sha256sum "$0" | cut -c1-16); UNITY_HOME ${UNITY_HOME:-/opt/unity/6000.3.27f1}; $(uname -srm); $(. /etc/os-release && echo "$PRETTY_NAME")"
say "processor: $(grep -m1 'model name' /proc/cpuinfo | sed 's/.*: //'), $(nproc) cores (the facts' bake, B, runs on it: main's ruling of about 20:10Z, PREREG_MB_AMEND5 4)"
[ -z "$(git status --porcelain -uall)" ] || { say "STOP: git status is not empty at the start"; exit 1; }
[ ! -e "$TRS/stance_capture.json" ] || { say "STOP: a capture is there before the capture"; exit 1; }
rec s0
# (a base whose slim changed is imported with it; every body's prefab, layers, skin points and soles are built again; its flanks stay as committed unless PEOPLE_FLANKS names it)
ul bs run SecondFace.EditorTools.BodySlim.Rebuild
ul c run SecondFace.EditorTools.MotionImportPostprocessor.ConfigureAll
# (the stance blocks are of a clip's own playback: only a clip new to the tree, its sidecar seeded, needs them; a batch of bodies has none, and
# swcap refuses to make nothing: run 51948009939 stopped there)
if grep -qE '"seed \([A-Za-z0-9_-]+\): puts the clip in StanceWidthBuild' unity/Assets/SecondFace/Combat/Motion/*.json; then
ul sc run SecondFace.EditorTools.StanceWidthBuild.Capture
[ -f "$TRS/stance_capture.json" ] && mv -n "$TRS/stance_capture.json" "$OUT/stance/stance_capture.json" || { say "STOP at sw: no capture"; fin; exit 1; }
porc sw_b; python3 -I -B "$G/swcap_l8.py" make "$PWD" "$OUT/stance/stance_capture.json" "$OUT/stance/made.sha256" > "$OUT/stance/make.txt" 2>&1 \
  || { say "STOP at sw: $(tail -1 "$OUT/stance/make.txt")"; rec sw; fin; exit 1; }
rec sw; python3 -I -B tools/unity/motion/stance_sidecar.py --root "$PWD" --capture "$OUT/stance/stance_capture.json" --check --report "$OUT/stance/check_report.tsv" > "$OUT/stance/check.txt" 2>&1
say "sw: $(tail -1 "$OUT/stance/make.txt" | cut -c1-200); stance_sidecar.py --check exit $? (reported)"
ul si run SecondFace.EditorTools.StanceWidthBuild.Reimport
else say "sc, sw, si: no sidecar carries a seed; the stance blocks stand as they are"; fi
ul r run SecondFace.EditorTools.CombatAnimatorBuild.Rebuild
# (every body's layers, skin points and soles, recorded: the garments' cut changed for everybody, not for the women with a slim alone)
ul s run SecondFace.EditorTools.DerivedAssets.BuildSkins
ul b run SecondFace.EditorTools.CombatAnimatorBuild.RefreshFacts
ul k run SecondFace.EditorTools.DerivedAssets.Check
ul t1 test playmode SecondFace.Tests.RootMotionTableTests.WriteTheRootMotionStepTable
[ -f "$TRS/root_motion_steps.txt" ] && cp -p "$TRS/root_motion_steps.txt" "$OUT/logs/t1.root_motion_steps.txt"
ul ab test playmode SecondFace.Tests.AimBladeTableTests.WriteTheAimBladeTable
porc t3_b; python3 -I -B tools/unity/motion/export_applied_steps.py > "$OUT/logs/t3.txt" 2>&1 || { say "STOP at t3: $(tail -1 "$OUT/logs/t3.txt")"; rec t3; fin; exit 1; }
python3 -I -B tools/unity/motion/export_applied_steps.py --check > "$OUT/logs/t3c.txt" 2>&1; rec t3; say "t3: export exit 0; --check exit $?"
fin; say "generate_l8 end: every step ran"
