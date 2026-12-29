#!/bin/bash
# lift.sh <own_id> <hair: a library head> <reference: a close-cropped head of that sex> [lift.py options]; NAME, V, NOSHOT as in borrow.sh; FILL=1 paints the braids' partings on her own scalp over with hair
S=${SF_SCRATCH:?the folder that holds blender, the python, the library people (pf/rblib) and a checkout (n4)}; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; A=$S/n4/unity/Assets/SecondFace/Game/Resources/Ageing; G=$S/n4/unity/Assets/SecondFace/People/Rocketbox; cd $S/pf/bw; I=$1; h=$2; r=$3; shift 3; n=${NAME:-$I}; o=p_$n; mkdir -p $o t out; L=$o/log.txt; : > $L; m=$A/$h.png; [ -e maps/$h.png ] && m=maps/$h.png
run(){ "$@" 2>&1 | grep -E "Error|line [0-9]|GRAFT" >> $L; }
run $B -b --python ../bh/dump.py -- $G/$I/$I.fbx $o/f.npz; for x in $h $r; do [ -e t/$x.npz ] || run $B -b --python ../bh/dump.py -- ../rblib/$x/$x.fbx t/$x.npz; done
$PY lift.py $o/f.npz t/$h.npz ../rblib/$h $m t/$r.npz $o "$@" >> $L 2>&1 || { tail -3 $L; exit 1; }
run $B -b --python graft.py -- $G/$I/$I.fbx $o/hair.npz $o/p.fbx; for t in $G/$I/*_body_color.jpg $G/$I/*_body_normal.jpg $G/$I/*_head_color.jpg $G/$I/*_head_normal.jpg $G/$I/*_opacity_color.png; do [ -e $t ] && ln -sfn $t $o/$(basename $t); done
[ -n "$FILL" ] && { t=$(ls $G/$I/*_head_color.jpg); rm -f $o/$(basename $t); $PY fill.py $t $A/$I.png $o/$(basename $t) $o/f.npz >> $L 2>&1; }
rm -f $o/f.npz
[ -n "$NOSHOT" ] || { SM=${SM:-8} TH=1 DIST=${DIST:-.95} PX=${PX:-330} CZ=-.03 $B -b --python ../shot.py -- $o/p.fbx $o/v ${V:-0,25,115,160} 2>&1 | grep -iE "^error|line [0-9]" >> $L; for v in $(echo ${V:-0,25,115,160} | tr , ' '); do mv $o/v_$v.png out/${n}_$v.png; done; }
sed "s/^/$n: /" $L | cut -c1-200
