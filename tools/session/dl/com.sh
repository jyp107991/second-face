#!/bin/bash
# com.sh <tree name> <branch> <count> <subject> [body file]: commit what is staged with our trailer, push, verify
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/$1 || exit 1; [ -n "$4" ] || exit 1
f=$(mktemp $S/msgXXXX); { printf '%s (gate red, %s)\n\n' "$4" "$3"; [ -n "$5" ] && { cat "$5"; echo; }; cat $S/dl/trail.txt; } > $f
git commit -q -F $f; find $f -delete
for w in 0 2 4 8 16; do sleep $w; git push -q origin HEAD:$2 2>&1 | grep -v "^remote" | tail -1; [ "$(git ls-remote origin refs/heads/$2 | cut -c1-40)" = "$(git rev-parse HEAD)" ] && { echo "pushed $(git log --oneline -1)"; break; }; done
git status --short | head -5; git show --stat HEAD | tail -1
