#!/bin/bash
# re.sh <name> <base>: the hair again on a person already seated and dressed (after a change to style.py), and the looks
S=/tmp/claude-0/s/249632833858/scratchpad; B=$S/blender/blender-4.5.18-linux-x64/blender; cd $S/pf/bh; n=n_$1; L=$n/log.txt; T=$(ls $n/a/*_head_color.jpg | head -1)
SHELL_TEX=$(ls ../rblib/$2/*_head_color.jpg | head -1) $S/rbx/venv/bin/python style.py $n/a/head.npz $T $n/style.json $n >> $L 2>&1 || { tail -3 $L; exit 1; }
$B -b --python put.py -- $n/a/person.fbx $n/hair.npz $n/p.fbx 2>&1 | grep -E "PUT|Error|line " >> $L
DIST=.85 PX=380 SM=8 TH=1 $B -b --python ../shot.py -- $n/look/p.fbx $n/look/v 12,115,160,215 2>&1 | grep -iE "error|line " >> $L; for v in 12 115 160 215; do cp $n/look/v_$v.png out/$1_v_$v.png; done; grep -hE "held out|PUT done|Error" $L | tail -2 | cut -c1-120 | sed "s/^/$1 /"
