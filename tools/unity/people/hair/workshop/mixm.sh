# mixm.sh <W> <W of the other's photograph> <library base of the shape> <share>: own_<W> mixed with another library man; the trial lies in <W>s/, <W>s/ab.jpg = installed | shape alone | shape and photograph
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; P=$S/rbx/venv/bin/python; T=$S/n4/tools/unity/people/hair; R=unity/Assets/SecondFace/People/Rocketbox
mkdir -p $W; f=$(git -C $S/n4 ls-tree --name-only HEAD $R/own_$W/ | grep -E "_head_color.jpg$" | xargs -n1 basename); echo ${f%%_*} > $W/slot
bash sof.sh $W $3 $4
o=$(git -C $S/n4 ls-tree --name-only HEAD $R/own_$2/ | grep -E "_head_color.jpg$"); git -C $S/n4 show HEAD:$o > ${W}s/other.jpg
WHOLE=1 $P -I $T/made/skin_of.py ${W}s/w/out/$f ${W}s/other.jpg ${W}s/laid.jpg | head -2; $P -I $T/made/two_in_one.py ${W}s/w/out/$f ${W}s/laid.jpg ${W}s/mix.jpg $4 && unlink ${W}s/out/$f && cp ${W}s/mix.jpg ${W}s/out/$f
SM=8 PX=330 ARMS=42 TURN=0,2,0,0 timeout 45 bash look.sh ${W}s v2.jpg .60:-.03:-4:0 .60:-.03:-4:38 2>&1 | grep -i error
$P -I -c "
import cv2,numpy as np; a,b=cv2.imread('${W}s/ab.jpg'),cv2.imread('${W}s/v2.jpg'); cv2.imwrite('${W}s/ab.jpg',np.hstack([a,b]))"
