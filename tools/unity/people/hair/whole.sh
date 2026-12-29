#!/bin/bash
# whole.sh <own_id> <a library person> [whose hair map]: that person's head as photographed, hair and all, on the body and in the clothes of <own_id>; pictures in out/
S=${SF_SCRATCH:?the folder that holds blender, the python, the library people (pf/rblib) and a checkout (n4)}; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; T=$S/n4/tools/unity/people/hair; A=$S/n4/unity/Assets/SecondFace/Game/Resources/Ageing; G=$S/n4/unity/Assets/SecondFace/People/Rocketbox; I=$1; h=$2; o=${OUT:-$S/pf/wh}/$I; mkdir -p $o; find $o -maxdepth 1 -type f -delete; L=$o/log.txt; : > $L; H=$S/pf/rblib/$h; [ -d $H ] || H=$S/pf/hq/$h      # (hq: a library head reshaped by more.py, its hair as it came)
run(){ "$@" 2>&1 | grep -E "Error|line |PLACE|SWAP neck|SWAP hair" >> $L; }; m=$T/maps/${3:-$h}.png; [ -e $m ] || m=$A/${3:-$h}.png; [ -e $m ] || { echo "$I: no hair map of $h"; exit 1; }
run $B -b --python $T/dump.py -- $H/$h.fbx $o/h.npz
$PY -I $T/whole.py $G/$I $o/h.npz $H $m $o >> $L 2>&1 || { tail -3 $L; exit 1; }
run $B -b --python $T/place.py -- $H/$h.fbx $H/$h.fbx $o/move.npz $o/head.fbx ${RINGS---rings-off}; # (the body as it was before any hair was laid on it: ${CLEAN}, a commit)
F=$G/$I/$I.fbx; [ -n "$CLEAN" ] && git -C $S/n4 show $CLEAN:unity/Assets/SecondFace/People/Rocketbox/$I/$I.fbx > $o/body.fbx && F=$o/body.fbx
HAIRV=$o/move.npz run $B -b --python $T/swap.py -- $o/head.fbx $F $o/p.fbx
$PY -I $T/whole.py $G/$I $o/h.npz $H $m $o $o/head.fbx $o/p.fbx >> $L 2>&1 || { tail -3 $L; exit 1; }; rm -f $o/h.npz $o/head.fbx $o/body.fbx
case ${3:-$h} in bp_C1) ;; bp_*) f=$(ls $o/*_head_color.jpg); $PY -I $T/edge.py "$f" "$m" "$f" >> $L 2>&1 || tail -2 $L;; esac      # (the kept men's hard hairline)
$PY -I $T/hands.py $o >> $L 2>&1 || tail -2 $L
SM=${SM:-6} TH=1 DIST=.95 PX=${PX:-320} CZ=-.03 KEY=13 RIM=5 SKY=1.15 SPEC=.06 $B -b --python $T/shot.py -- $o/p.fbx $o/v ${V:-25,100} 2>&1 | grep -iE "error|line " >> $L
grep -E "WHOLE|Error|line " $L | cut -c1-170 | sed "s/^/$I: /"
