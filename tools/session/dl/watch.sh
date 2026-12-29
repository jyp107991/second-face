#!/bin/bash
# watch.sh <seen file>: ends as soon as a run of the repository has ended that is not in the seen file, printing it (at most 110 min)
W=repos/jyp107991/second-face/actions
for i in $(seq 220); do
  gh api "$W/runs?per_page=100" --jq '.workflow_runs[]|select(.status=="completed" and .created_at>"2026-12-26T00:00:00Z")|[.id,.name,.head_branch,.conclusion,.updated_at]|@tsv' 2>/dev/null > /tmp/claude-0/s/249632833858/scratchpad/dl/ended.tsv
  new=$(grep -v -F -f "$1" /tmp/claude-0/s/249632833858/scratchpad/dl/ended.tsv); [ -n "$new" ] && { echo "$new"; exit 0; }
  sleep 30
done; echo "nothing ended in 110 min"
