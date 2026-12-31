# inst.sh <W>...: put finished heads into the game's folder and link what is the same (saves disk)
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/n4; R=unity/Assets/SecondFace/People/Rocketbox
for w in "$@"; do for f in $(git ls-tree --name-only HEAD $R/own_$w/); do [ -e "$f" ] || git show HEAD:$f > $f; done
 $S/rbx/venv/bin/python -I tools/unity/people/hair/install.py own_$w=$S/hw/$w/out > $S/hw/inst.log 2>&1; echo "$w install $?"
 for f in $S/hw/$w/out/*; do [ -f "$f" ] && [ ! -L "$f" ] || continue; b=$(basename $f); [ $b = p.fbx ] && t=$PWD/$R/own_$w/own_$w.fbx || t=$PWD/$R/own_$w/$b; cmp -s $f $t && { unlink $f; ln -s $t $f; }; done; [ ! -e $S/hw/$w/pressed.npz ] || unlink $S/hw/$w/pressed.npz; done
