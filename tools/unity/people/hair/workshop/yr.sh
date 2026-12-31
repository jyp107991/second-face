# yr.sh <W> <m|f> <share>: a trial of years.py on a head as it is in the game: <W>y, and one sheet W/yr.jpg (left as it is, right with the share)
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; s=$(cat $W/slot); mkdir -p ${W}y/out; for f in $W/*; do [ -f "$f" ] && ln -sf ../$f ${W}y/$(basename $f); done; for f in $W/out/*; do ln -sf $(readlink -f $f) ${W}y/out/$(basename $f); done
unlink ${W}y/out/${s}_head_color.jpg; $S/rbx/venv/bin/python -I $S/n4/tools/unity/people/hair/made/years.py $W/out/${s}_head_color.jpg $2 $3 ${W}y/out/${s}_head_color.jpg
for v in $W ${W}y; do unlink $v/yv.jpg 2>/dev/null; SM=12 PX=400 ARMS=42 TURN=0,4,0,0 timeout 40 bash look.sh $v yv.jpg .60:-.01:-6:22 2>&1 | grep -i error; done
$S/rbx/venv/bin/python -I -c "
import cv2,numpy as np; cv2.imwrite('$W/yr.jpg',np.hstack([cv2.imread('$W/yv.jpg'),cv2.imread('${W}y/yv.jpg')]))"
