#!/bin/bash
# edit8.sh <ref>: the editor's own suite, sent when the queue is empty, nothing of ours sent till ten minutes after it began
S=/tmp/claude-0/s/249632833858/scratchpad; A=repos/jyp107991/second-face/actions; cd /home/user/second-face || exit 1
for i in $(seq 1 60); do [ -s $S/dl/queue.txt ] || break; sleep 20; done; touch $S/dl/HOLD; sleep 110
gh api -X POST $A/workflows/398863629/dispatches -f ref=$1 -f 'inputs[what]=tests' -f 'inputs[land]=editmode' && echo "$(date -u +%T) sent the editor's suite of $1"
sleep 30; R=$(gh api "$A/runs?branch=$1&event=workflow_dispatch&per_page=5" --jq '[.workflow_runs[]|select(.name=="Android")][0].id'); echo "$(date -u +%T) run $R"
for i in $(seq 1 60); do n=$(gh api "$A/runs/$R/jobs?per_page=50" --jq '[.jobs[]|select(.name=="LAND8 EditMode suite" and .status=="in_progress")]|length'); [ "${n:-0}" -ge 1 ] && break; sleep 30; done
echo "$(date -u +%T) begun: $n"; sleep 600; find $S/dl -maxdepth 1 -name HOLD -delete; echo "$(date -u +%T) the queue goes on"
