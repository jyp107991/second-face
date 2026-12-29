#!/bin/bash
# build2.sh <not before hh:mm:ss> <ref> [ref...]: data builds one after the other, each ten minutes after the last one's job began; nothing else sent meanwhile
S=/tmp/claude-0/s/249632833858/scratchpad; A=repos/jyp107991/second-face/actions; touch $S/dl/HOLD; T=$1; shift
until [ "$(date -u +%H%M%S)" -ge "$(echo $T | tr -d :)" ]; do sleep 10; done
for ref in "$@"; do
  gh api -X POST $A/workflows/398863629/dispatches -f ref=$ref -f 'inputs[what]=tests' -f 'inputs[land]=generate' && echo "$(date -u +%T) sent the data build of $ref"
  sleep 30; R=$(gh api "$A/runs?branch=$ref&event=workflow_dispatch&per_page=5" --jq '[.workflow_runs[]|select(.name=="Android")][0].id'); echo "$(date -u +%T) run $R"
  for i in $(seq 1 600); do s=$(gh api $A/runs/$R/jobs --jq '[.jobs[]|select(.name|startswith("LAND8 generate"))][0].status'); [ "$s" = in_progress ] || [ "$s" = completed ] && break; sleep 30; done
  echo "$(date -u +%T) $R is $s"; [ "$s" = completed ] || sleep 600
done
find $S/dl -maxdepth 1 -name HOLD -delete; echo "$(date -u +%T) the queue goes on"
