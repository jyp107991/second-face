# both picture tests of made hair in one run: every face at rest, and the made hair turned and from above
S=/tmp/claude-0/s/249632833858/scratchpad; R=repos/jyp107991/second-face
gh api -X POST $R/actions/workflows/398863629/dispatches -f ref=wip/made-hair -f 'inputs[what]=tests' -f 'inputs[heavy]=true' -f 'inputs[filter]=SecondFace.Tests.OwnFacesPicturesTests.EveryFaceMadeForSomebody;SecondFace.Tests.OwnFacesPicturesTests.HairFromAboveAndTurned;SecondFace.Tests.EyewearTests;SecondFace.Tests.LayersHideTests'
sleep 15; I=$(gh api "$R/actions/workflows/398863629/runs?branch=wip/made-hair&per_page=1" --jq '.workflow_runs[0]|"\(.id) \(.head_sha[0:8]) \(.status) \(.created_at)"'); echo "run $I"; bash $S/dl/waitrun.sh ${I%% *}
