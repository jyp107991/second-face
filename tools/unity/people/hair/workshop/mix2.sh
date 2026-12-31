# mix2.sh <W> <shape one> <shape two> <share of two> <W with photograph one> <W with photograph two> [face: only the middle of the face, for a head with made hair]: own_<W> becomes a third man out of two others; trial in <W>s/, <W>s/ab.jpg = installed | new
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; P=$S/rbx/venv/bin/python; T=$S/n4/tools/unity/people/hair; B=$S/blender/blender-4.5.18-linux-x64/blender; R=unity/Assets/SecondFace/People/Rocketbox; D=${W}s; mkdir -p $D/w/out $D/out
G="git -C $S/n4"; for f in $($G ls-tree --name-only HEAD $R/own_$W/ | grep -E "\.(jpg|png|fbx)$"); do g=$(basename $f); [ $g = own_$W.fbx ] && g=p.fbx; [ -s $D/w/out/$g ] || $G show HEAD:$f > $D/w/out/$g; [ -L $D/out/$g ] && unlink $D/out/$g; cp $D/w/out/$g $D/out/$g; done
h=$(ls $D/out | grep _head_color.jpg); n=${h%_color.jpg}_normal.jpg
FACE=1 $B -b --factory-startup --python $T/soften.py -- $D/w/out/p.fbx $S/pf/rblib/$2/$2.fbx $D/one.fbx 1.0 2>&1 | grep -E "SOFTEN places|Error"; FACE=1 $B -b --factory-startup --python $T/soften.py -- $D/one.fbx $S/pf/rblib/$3/$3.fbx $D/out/p.fbx $4 2>&1 | grep -E "SOFTEN places|Error"; unlink $D/one.fbx
q(){ $G ls-tree --name-only HEAD $R/own_$1/ | grep -E "_head_$2.jpg$"; }; e(){ f=$(ls E$1/out/*_head_color.jpg 2>/dev/null); if [ -n "$f" ]; then cat $f; else $G show HEAD:$(q $1 color); fi; }; e $5 > $D/a.jpg; e $6 > $D/b.jpg; [ -f E$W/out/$h ] && cat E$W/out/$h > $D/w/out/$h; $G show HEAD:$(q $5 normal) > $D/n.jpg
WHOLE=1 $P -I $T/made/skin_of.py $D/a.jpg $D/b.jpg $D/laid.jpg | head -1; $P -I $T/made/two_in_one.py $D/a.jpg $D/laid.jpg $D/mix.jpg $4 .5 $D/w/out/$h
if [ -n "$7" ]; then NORMAL=$D/w/out/$n,$D/n.jpg,$D/out/$n $P -I $T/made/skin_of.py $D/w/out/$h $D/mix.jpg $D/out/$h | head -1; else cp $D/mix.jpg $D/out/$h; cp $D/n.jpg $D/out/$n; fi
for v in $D/w $D; do SM=8 PX=330 ARMS=42 TURN=0,2,0,0 timeout 45 bash look.sh $v v.jpg .60:-.03:-4:0 .60:-.03:-4:38 2>&1 | grep -i error; done
$P -I -c "
import cv2,numpy as np; a,b=cv2.imread('$D/w/v.jpg'),cv2.imread('$D/v.jpg'); cv2.putText(a,'$W',(6,24),0,.7,(255,255,255),2); cv2.putText(b,'$W: $5+$6',(6,24),0,.6,(255,255,255),2); cv2.imwrite('$D/ab.jpg',np.hstack([a,b]))"
