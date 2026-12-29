#!/bin/bash
# seat.sh <name> <person> <body> <base of the person's head> <dyes top,legs,accent>: the person on that body, in that hair (n_<name>/style.json), dressed, and four looks
S=/tmp/claude-0/s/249632833858/scratchpad; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; cd $S/pf/bh; n=n_$1; mkdir -p $n/a out; L=$n/log.txt; : > $L
[ $3 = own ] && BD=../body/$4 || BD=../body/$3
$B -b --python swap.py -- $2/bp_$2.fbx $BD/$(basename $BD).fbx $n/a/person.fbx 2>&1 | grep -E "SWAP|Error|line " >> $L
$PY skin.py $2 $2/bp_$2.fbx $BD $n/a/person.fbx $n/a $5 2>&1 | grep -E "SKIN|Error|line " >> $L
$B -b --python dump.py -- $n/a/person.fbx $n/a/head.npz 2>&1 | grep -E "Error|line " >> $L
T=$(ls $n/a/*_head_color.jpg | head -1); BT=$(ls ../rblib/$4/*_head_color.jpg | head -1)
SHELL_TEX=$BT $PY style.py $n/a/head.npz $T $n/style.json $n >> $L 2>&1 || { tail -3 $L; exit 1; }
for f in $n/a/*_color.jpg $n/a/*_normal.jpg $n/a/*_dye.png $n/a/*_opacity_color.png; do [ -e $f ] && cp $f $n/; done
$B -b --python put.py -- $n/a/person.fbx $n/hair.npz $n/p.fbx 2>&1 | grep -E "PUT|Error|line " >> $L
# looks: with the dyes on
mkdir -p $n/look; for f in $n/*_color.jpg $n/*_normal.jpg $n/*_color.png; do ln -sfn ../$(basename $f) $n/look/; done; for f in $n/a/look/*; do ln -sfn ../a/look/$(basename $f) $n/look/; done; ln -sfn ../p.fbx $n/look/p.fbx
export SM=${SM:-10} TH=1
DIST=.85 PX=380 $B -b --python ../shot.py -- $n/look/p.fbx $n/look/v 12,115,160,215 2>&1 | grep -iE "error|line " >> $L
DIST=4.6 PX=380 CZ=-.74 PITCH=4 $B -b --python ../shot.py -- $n/look/p.fbx $n/look/w 15,195 2>&1 | grep -iE "error|line " >> $L
for v in v_12 v_115 v_160 v_215 w_15 w_195; do cp $n/look/$v.png out/$1_$v.png; done; grep -hE "SWAP neck|SKIN body|hair:|held out|PUT done|Error|line [0-9]" $L | cut -c1-150 | sed "s/^/$1 /"
