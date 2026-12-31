# the data build of the sixteen heads of 979256ba, then wait for it
R=repos/jyp107991/second-face; until [ "$(date -u +%H%M)" -ge 0000 ]; do sleep 15; done
gh api -X POST $R/actions/workflows/398863629/dispatches -f ref=wip/made-hair -f 'inputs[land]=generate' -f 'inputs[what]=tests'; sleep 12
id=$(gh api "$R/actions/workflows/398863629/runs?branch=wip/made-hair&per_page=1" --jq '.workflow_runs[0]|.id'); echo "run $id $(gh api $R/actions/runs/$id --jq '[.head_sha[0:8],.status]|@tsv')"
bash /tmp/claude-0/s/249632833858/scratchpad/dl/waitrun.sh $id
