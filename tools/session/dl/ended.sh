#!/bin/bash
# ended.sh <task output>: adds the ended runs to seen.txt and says what they were
S=/tmp/claude-0/s/249632833858/scratchpad; R=repos/jyp107991/second-face; date -u +%T
for i in $(grep -oE '^[0-9]{8,}' "$1"); do
  grep -qx $i $S/dl/seen.txt || echo $i >> $S/dl/seen.txt
  timeout 30 gh api $R/actions/runs/$i --jq '[.id,.name,.head_branch,.head_sha[0:8],.created_at,.updated_at,.conclusion]|@tsv'
  timeout 30 gh api $R/actions/runs/$i/artifacts --jq '.artifacts[]|["   ",.name,.size_in_bytes]|@tsv'
done
tail -1 $S/dl/chain33.out
