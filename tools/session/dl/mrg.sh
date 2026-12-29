#!/bin/bash
# mrg.sh <tree> <remote branch> <subject>: merge origin/<branch> with our kind of message and push
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/$1 || exit 1; git fetch -q origin $2 || exit 1
f=$(mktemp $S/msgXXXX); { printf '%s (gate red, 104)\n\n' "$3"; cat $S/dl/trail.txt; } > $f
git merge -q --no-ff -F $f origin/$2 2>&1 | tail -5; find $f -delete
git status --short | head -5; git push -q origin HEAD 2>&1 | grep -v "^remote" | tail -1; git log --oneline -1 | cat
