# waitrun.sh <run id>: end when the run ends
for i in $(seq 1 110); do s=$(gh api repos/jyp107991/second-face/actions/runs/$1 --jq '.status+" "+(.conclusion//"")' 2>/dev/null || true); case "$s" in completed*) echo "run $1 $s"; gh api repos/jyp107991/second-face/actions/runs/$1/artifacts --jq '.artifacts[]|[.id,.name,.size_in_bytes]|@tsv'; exit 0;; esac; sleep 40; done; echo "still running: $s"
