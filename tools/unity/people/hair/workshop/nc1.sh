# nc1.sh <id> <seed> [notone]: the layered cut on workshop C<id> by c<id>.env, on the sheet it has; then pictures v.jpg
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; x=$1; C=C$x; s=$(cat $C/slot); L=$S/n4/tools/unity/people/hair/made; . ./c$x.env; export HAIR_WORK=$S/hw/$C; PY=$S/rbx/venv/bin/python; BL=$S/blender/blender-4.5.18-linux-x64/blender; O=$C/out
[ -n "$3" ] || $PY -I $L/locktone.py $C/l_sheet.npy $C/src.jpg $O/${s}_hair_color.png 1024 | tail -1 | cut -c1-160
$PY -I $L/under.py $C/src.jpg $C/plain.jpg | tail -1 | cut -c1-160; $PY -I $L/layers.py $C/hair.npz $2 | grep -E "thin|bare|locks|Error" | cut -c1-200; $PY -I $L/shade.py $C/plain.jpg $O/${s}_head_color.jpg $O/${s}_hair_color.png | tail -1 | cut -c1-160
$BL -b --factory-startup --python $L/model.py -- $C/src.fbx $C/hair.npz $C/hair.npz $O $s 2>&1 | grep -E "^IN done|Error" | sed "s/^/$x /"
