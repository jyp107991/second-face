# look.sh <W> <out jpg> <DIST:CZ:PITCH:az>... : pictures of the game's model
S=/tmp/claude-0/s/249632833858/scratchpad; W=$S/hw/$1; O=$2; shift 2; B="$S/blender/blender-4.5.18-linux-x64/blender -b --factory-startup -t 1 --python $S/n4/tools/unity/people/hair/shot.py --"; rm -f $W/k*_*.png; i=0
for a in "$@"; do IFS=: read d c p z <<< "$a"; DIST=$d CZ=$c PITCH=$p SM=${SM:-20} PX=${PX:-520} $B $W/out/p.fbx $W/k$i $z 2>&1 | grep -iE "^Error|Traceback" & i=$((i+1)); [ $((i%4)) = 0 ] && wait; done; wait
$S/rbx/venv/bin/python -I -c "
from PIL import Image; import glob
f=sorted(glob.glob('$W/k[0-9]*_*.png')); I=[Image.open(x).convert('RGB') for x in f]; w,h=I[0].size; c=min(4,len(I)) if len(I)!=6 else 3; r=-(-len(I)//c); o=Image.new('RGB',(w*c,h*r)); [o.paste(im,((k%c)*w,(k//c)*h)) for k,im in enumerate(I)]; o.save('$W/$O',quality=90); print(o.size)"
