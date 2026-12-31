# sof.sh <W> <base folder in rblib> <share> [name]: own_<W> as installed and softened toward a library head (whole face); <W>s/ holds the trial
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; b=$2; q=$3; s=$(cat $W/slot); B=$S/blender/blender-4.5.18-linux-x64/blender; T=$S/n4/tools/unity/people/hair; R=unity/Assets/SecondFace/People/Rocketbox/own_$W; D=${W}s; mkdir -p $D/out $D/w/out; echo $s > $D/slot; echo $s > $D/w/slot
for f in $(git -C $S/n4 ls-tree --name-only HEAD $R/ | grep -E "\.(jpg|png|fbx)$"); do g=$(basename $f); [ "$g" = own_$W.fbx ] && g=p.fbx; [ -s $D/w/out/$g ] || git -C $S/n4 show HEAD:$f > $D/w/out/$g; [ $g = p.fbx ] || ln -sf ../w/out/$g $D/out/$g; done
unlink $D/out/p.fbx 2>/dev/null; FACE=1 $B -b --factory-startup --python $T/soften.py -- $D/w/out/p.fbx $S/pf/rblib/$b/$b.fbx $D/out/p.fbx $q 2>&1 | grep -E "SOFTEN|Error" | tail -3
for v in $D/w $D; do unlink $v/v.jpg 2>/dev/null; SM=8 PX=330 ARMS=42 TURN=0,2,0,0 timeout 45 bash look.sh $v v.jpg .60:-.03:-4:0 .60:-.03:-4:38 2>&1 | grep -i error; done
$S/rbx/venv/bin/python -I -c "
import cv2,numpy as np; a,b=cv2.imread('$D/w/v.jpg'),cv2.imread('$D/v.jpg'); cv2.putText(a,'$W',(6,24),0,.7,(255,255,255),2); cv2.putText(b,'$b $q',(6,24),0,.6,(255,255,255),2); cv2.imwrite('$D/ab.jpg',np.hstack([a,b]))"
