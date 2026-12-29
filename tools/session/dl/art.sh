#!/bin/bash
# art.sh <run id> <artifact name> <dir> [glob ...]
R=repos/jyp107991/second-face; D=/tmp/claude-0/s/249632833858/scratchpad/dl/runs/$3; mkdir -p "$D"
a=$(gh api $R/actions/runs/$1/artifacts --jq ".artifacts[]|select(.name==\"$2\")|.id" | head -1); [ -n "$a" ] || { echo "no artifact $2"; exit 1; }
gh api $R/actions/artifacts/$a/zip > "$D.zip" && python3 -I -c "
import zipfile,sys,fnmatch;z=zipfile.ZipFile(sys.argv[1]);g=sys.argv[3:];n=[x for x in z.namelist() if not g or any(fnmatch.fnmatch(x,p) for p in g)]
z.extractall(sys.argv[2],n);print(len(n),'of',len(z.namelist()),'files')" "$D.zip" "$D" "${@:4}"; find "$D.zip" -delete
