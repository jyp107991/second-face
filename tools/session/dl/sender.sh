#!/bin/bash
# sender.sh: sends the lines of queue.txt (ref|test filter or APP|) one every 101 s (HEAVY: before a filter runs its Heavy tests), the first first; a line put at the top goes next. HOLD (a file) stops it between two. A LAND8 build goes
# by itself: build.sh makes HOLD.
S=/tmp/claude-0/s/249632833858/scratchpad; W=repos/jyp107991/second-face/actions/workflows/398863629/dispatches; Q=$S/dl/queue.txt
while :; do
  if [ -e $S/dl/HOLD ] || [ ! -s $Q ]; then sleep 15; continue; fi
  l=$(head -1 $Q); sed -i 1d $Q; ref=${l%%|*}; r=${l#*|}; f=${r%%|*}
  if [ "$f" = APP ]; then gh api -X POST $W -f ref=$ref -f 'inputs[what]=build' -F 'inputs[development]=true' -F 'inputs[emulator]=true'; else
    h=(); case "$f" in HEAVY:*) f=${f#HEAVY:}; h=(-F 'inputs[heavy]=true');; esac
    gh api -X POST $W -f ref=$ref -f 'inputs[what]=tests' -f "inputs[filter]=$f" "${h[@]}"; fi && echo "$(date -u +%T) sent $ref $f" || echo "$(date -u +%T) FAILED $l"
  sleep 101
done
