#!/bin/bash
# borrow.sh <own_id> <hair: a library head> [borrow.py options]: the person's face as the game has it, on the head that brings the hair, on the person's own body; pictures in out/
S=${SF_SCRATCH:?the folder that holds blender, the python, the library people (pf/rblib) and a checkout (n4)}; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; A=$S/n4/unity/Assets/SecondFace/Game/Resources/Ageing; G=$S/n4/unity/Assets/SecondFace/People/Rocketbox; cd $S/pf/bw; I=$1; h=$2; shift 2; n=${NAME:-$I}; o=p_$n; mkdir -p $o out; L=$o/log.txt; : > $L
hb=../rblib/$h/$h.fbx; [ -e maps/$h.png ] && HMAP=${HMAP:-maps/$h.png}; run(){ "$@" 2>&1 | grep -E "Error|line |PLACE|SWAP neck|SWAP hair" >> $L; }
run $B -b --python ../bh/dump.py -- $G/$I/$I.fbx $o/f.npz & run $B -b --python ../bh/dump.py -- $hb $o/h.npz; wait
$PY borrow.py $o/f.npz $G/$I $A/$I.png $o/h.npz ../rblib/$h ${HMAP:-$A/$h.png} $o "$@" >> $L 2>&1 || { tail -2 $L | sed "s/^/$n: /"; exit 1; }
run $B -b --python place.py -- $hb $G/$I/$I.fbx $o/move.npz $o/head.fbx $RINGS; HAIRV=$o/move.npz run $B -b --python ../bh/swap.py -- $o/head.fbx $G/$I/$I.fbx $o/p.fbx; rm -f $o/f.npz $o/h.npz
for t in $G/$I/*_body_color.jpg $G/$I/*_body_normal.jpg; do ln -sfn $t $o/$(basename $t); done
[ -n "$NOSHOT" ] && { rm -f $o/head.fbx; exit 0; }
SM=${SM:-6} TH=1 DIST=.95 PX=${PX:-300} CZ=-.03 $B -b --python ../shot.py -- $o/p.fbx $o/v ${V:-25,115} 2>&1 | grep -iE "error|line " >> $L
for v in $(echo ${V:-25,115} | tr , ' '); do mv $o/v_$v.png out/${n}_$v.png; done; grep -v "skin \[" $L | tail -5 | cut -c1-170 | sed "s/^/$n: /"
