#!/bin/bash
# on.sh <style dir> <person> <base> [views]: grow the style from this person's head, put it on, look
S=${SF_SCRATCH:?the folder that holds blender, the python and the library people}; B=$S/blender/blender-4.5.18-linux-x64/blender; cd $S/pf/bh; T=$(ls $2/*_head_color.jpg | head -1); BT=$(ls ../rblib/$3/*_head_color.jpg | head -1); V=${4:-0,40,90,150}
SHELL_TEX=$BT $S/rbx/venv/bin/python style.py $2/head.npz $T $1/style.json $1 > $1.log 2>&1 || { tail -4 $1.log; exit 1; }
for f in $2/*_color.jpg $2/*_normal.jpg $2/*_color.png; do case $f in *ffhq*|*\**) ;; *) ln -sfn $(realpath $f) $1/;; esac; done
$B -b --python put.py -- $2/bp_$2.fbx $1/hair.npz $1/p.fbx 2>&1 | grep -E "PUT|Error|error|Trace|line" >> $1.log
TH=${TH:-1} SM=${SM:-8} DIST=${DIST:-.95} $B -b --python ../shot.py -- $1/p.fbx $1/v $V 2>&1 | grep -iE "error|Trace" >> $1.log
python3 -I ../sheet.py $1.jpg 4 420 $(for a in $(echo $V | tr , ' '); do echo $1/v_$a.png; done) > /dev/null; grep -hE "hair:|Error|line [0-9]" $1.log | cut -c1-170 | sed "s/^/$1 /"
