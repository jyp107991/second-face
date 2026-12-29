#!/bin/bash
# regrow.sh <own_id> <style json file> [tail]: other hair on a person already in the game; result in g_<own_id>/ (put.sh copies it back)
S=${SF_WORK:?the work folder}; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; cd $S/pf/bh; I=$1; g=g_$I; D=${SRC:-$S/n4/unity/Assets/SecondFace/People/Rocketbox/$I}; mkdir -p $g/a $g/look out; L=$g/log.txt; : > $L
cp $2 $g/style.json; $B -b --python unhair.py -- $D/$I.fbx $g/a/person.fbx $FLAP 2>&1 | grep -E "UNHAIR|Error|line " >> $L
$B -b --python dump.py -- $g/a/person.fbx $g/a/head.npz 2>&1 | grep -E "Error|line " >> $L
T=$(ls $D/*_head_color.jpg | head -1); h=$(basename $T _color.jpg); cp $T $g/a/; cp $D/${h}_normal.jpg $g/a/ 2>/dev/null
$PY - $T ${MAP:-$S/n4/unity/Assets/SecondFace/Game/Resources/Ageing/$I.png} $g/a/shell.jpg <<'P'
import sys,numpy as np
from PIL import Image
im=Image.open(sys.argv[1]).convert('RGB'); m=np.asarray(Image.open(sys.argv[2]).convert('RGB').resize(im.size,1),float)[...,0:1]/255; a=np.asarray(im,float); a=np.maximum(a,60)*(1-np.clip(m*1.6,0,1)); Image.fromarray(a.astype(np.uint8)).save(sys.argv[3],quality=92)
P
SHELL_TEX=$g/a/shell.jpg $PY style.py $g/a/head.npz $g/a/${h}_color.jpg $g/style.json $g >> $L 2>&1 || { tail -4 $L; exit 1; }
$B -b --python put.py -- $g/a/person.fbx $g/hair.npz $g/p.fbx ${3:+--tail $3} 2>&1 | grep -E "PUT|Error|line " >> $L
for f in $D/*_color.jpg $D/*_normal.jpg $D/*_color.png; do b=$(basename $f); case $b in *_head_*|*_hair_*) ;; *) ln -sfn $f $g/look/$b;; esac; done
cp $g/head_color.jpg $g/look/${h}_color.jpg; cp $g/$( [ -e $g/head_normal.jpg ] && echo head_normal.jpg || echo a/${h}_normal.jpg ) $g/look/${h}_normal.jpg; cp $g/hair_color.png $g/look/${h%_head}_hair_color.png; ln -sfn ../p.fbx $g/look/p.fbx
export SM=${SM:-6} TH=1; DIST=.95 PX=${PX:-420} CZ=-.03 $B -b --python ../shot.py -- $g/look/p.fbx $g/look/v ${V:-20,100,170} 2>&1 | grep -iE "error|line " >> $L
for v in $(echo ${V:-20,100,170} | tr , ' '); do cp $g/look/v_$v.png out/${I}_$v.png; done; grep -hE "UNHAIR|hair:|PUT done|Error|line [0-9]" $L | cut -c1-170 | sed "s/^/$I /"
