#!/bin/bash
# verdict8.sh <ref>: the whole cast's verdict in eight parts side by side, nothing of ours sent till ten minutes after the last part started
S=/tmp/claude-0/s/249632833858/scratchpad; A=repos/jyp107991/second-face/actions; touch $S/dl/HOLD; sleep 110
gh api -X POST $A/workflows/398863629/dispatches -f ref=$1 -f 'inputs[what]=tests' -f 'inputs[land]=cast' && echo "$(date -u +%T) sent the verdict of $1 in eight parts"
sleep 30; R=$(gh api "$A/runs?branch=$1&event=workflow_dispatch&per_page=5" --jq '[.workflow_runs[]|select(.name=="Android")][0].id'); echo "$(date -u +%T) run $R"
for i in $(seq 1 240); do n=$(gh api "$A/runs/$R/jobs?per_page=50" --jq '[.jobs[]|select((.name|startswith("Unity tests (cast")) and .status!="queued" and .status!="waiting")]|length'); [ "${n:-0}" -ge 8 ] && break; sleep 30; done
echo "$(date -u +%T) $R: $n parts begun"; sleep 600; find $S/dl -maxdepth 1 -name HOLD -delete; echo "$(date -u +%T) the queue goes on"
