#!/bin/bash
# seat2.sh <name> <body> <dyes top,legs,accent>: a reshaped library head (hq/sf_<name>) on that body, its clothes dyed, in the hair women.txt/men.txt gives it (its own where none is given); looks
S=/tmp/claude-0/s/249632833858/scratchpad; B=$S/blender/blender-4.5.18-linux-x64/blender; PY=$S/rbx/venv/bin/python; cd $S/pf/bh; n=n_$1; F=../hq/sf_$1; BD=../body/$2; rm -rf ./$n/a; mkdir -p $n/a $n/look out; L=$n/log.txt; : > $L
line=$(cat women.txt men.txt women2.txt men2.txt 2>/dev/null | grep "^$1 "); base=$(echo "$line" | cut -d' ' -f2); st=$(echo "$line" | cut -d' ' -s -f3-); tail_=""; case "$st" in *TAIL*) tail_="--tail ${st##*TAIL}"; st=${st%TAIL*};; esac
if [ ! -e $BD/ease.npz ] && grep -q "\"$2\"" ../tools/unity/people/body_slim.py ../tools/unity/people/flat_shoes.py; then $B -b --python bodydump.py -- $BD/$2.fbx $BD/dump.npz >> $L 2>&1; $PY ease.py $BD/dump.npz $2 $BD/ease.npz 2>&1 | grep -E "EASE [A-Z]|Error|line " >> $L; fi
HOOPS=$([ $1 = Tamsin ] && echo off) WISPS=$([ $1 = hc01 ] && echo off) $B -b --python swap.py -- $F/sf_$1.fbx $BD/$2.fbx $n/a/person.fbx 2>&1 | grep -E "SWAP|Error|line " >> $L
$PY skin.py $F $F/sf_$1.fbx $BD $n/a/person.fbx $n/a $3 2>&1 | grep -E "SKIN|Error|line " >> $L
find $n -maxdepth 1 -type f \( -name "*_color.*" -o -name "*_normal.*" -o -name "*_dye.png" \) -delete; find $n/look -type l -delete
if [ -n "$st" ]; then echo "$st" > $n/style.json; $B -b --python dump.py -- $n/a/person.fbx $n/a/head.npz 2>&1 | grep -E "Error|line " >> $L
 SHELL_TEX=$(ls ../rblib/${base/#kW?/Business_Female_01}/*_head_color.jpg | head -1) $PY style.py $n/a/head.npz $(ls $n/a/*_head_color.jpg | head -1) $n/style.json $n >> $L 2>&1 || { tail -3 $L; exit 1; }
 for f in $n/a/*_color.jpg $n/a/*_normal.jpg $n/a/*_dye.png $n/a/*_opacity_color.png; do [ -e $f ] && [ ! -e $n/$(basename $f) ] && cp $f $n/; done; h=$(basename $n/a/*_head_color.jpg _color.jpg); [ -e $n/head_color.jpg ] && cp $n/head_color.jpg $n/${h}_color.jpg; [ -e $n/head_normal.jpg ] && cp $n/head_normal.jpg $n/${h}_normal.jpg
 $B -b --python put.py -- $n/a/person.fbx $n/hair.npz $n/p.fbx $tail_ 2>&1 | grep -E "PUT|Error|line " >> $L
else for f in $n/a/*_color.jpg $n/a/*_normal.jpg $n/a/*_dye.png $n/a/*_opacity_color.png; do [ -e $f ] && cp $f $n/; done; cp $n/a/person.fbx $n/p.fbx; fi
for f in $n/*_color.jpg $n/*_normal.jpg $n/*_color.png; do ln -sfn ../$(basename $f) $n/look/; done; for f in $n/a/look/*; do ln -sfn ../a/look/$(basename $f) $n/look/; done; ln -sfn ../p.fbx $n/look/p.fbx
export SM=${SM:-6} TH=1
DIST=.95 PX=380 CZ=-.03 $B -b --python ../shot.py -- $n/look/p.fbx $n/look/v 12,100,170 2>&1 | grep -iE "error|line " >> $L
DIST=4.6 PX=300 CZ=-.74 PITCH=4 $B -b --python ../shot.py -- $n/look/p.fbx $n/look/w 15 2>&1 | grep -iE "error|line " >> $L
for v in v_12 v_100 v_170 w_15; do cp $n/look/$v.png out/$1_$v.png; done; grep -hE "SWAP neck|SKIN body|hair:|Error|line [0-9]" $L | cut -c1-150 | sed "s/^/$1 /"
find $S/pf/bh/$n/a -maxdepth 1 -type f \( -name "*.npz" -o -name "*.fbx" -o -name "*.jpg" -o -name "*.png" \) -delete
