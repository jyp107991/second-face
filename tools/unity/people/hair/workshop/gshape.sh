# gshape.sh <W>: the shape alone in grey from four sides and from the game's height, into z.jpg
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw; L=$S/n4/tools/unity/people/hair/made; for v in 20 90 270 180 20:42; do ( $S/blender/blender-4.5.18-linux-x64/blender -b --factory-startup -t 1 --python $L/grey.py -- $1/hair.npz $1/gr_${v/:/u}_ $v 340 2>&1 | grep -iE "^Error|Traceback" ) & done; wait
$S/rbx/venv/bin/python -I -c "
from PIL import Image; import glob
o=Image.new('RGB',(1700,340)); [o.paste(Image.open(glob.glob('$S/hw/$1/gr_%s_*.png'%v)[0]).convert('RGB').resize((340,340)),(k*340,0)) for k,v in enumerate(('20','90','270','180','20u42'))]; o.save('$S/hw/z.jpg',quality=88)"
