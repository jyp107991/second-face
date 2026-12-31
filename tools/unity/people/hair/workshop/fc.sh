# fc.sh <W>: a head with loose hair built by its own <w>.env, no pictures (f1c.sh for any head)
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; s=$(cat $W/slot); L=$S/n4/tools/unity/people/hair/made; . ./$(echo $W | tr A-Z a-z).env; export HAIR_WORK=$S/hw/$W; PY=$S/rbx/venv/bin/python; BL=$S/blender/blender-4.5.18-linux-x64/blender; O=$W/out
for f in $O/p.fbx $O/${s}_head_color.jpg $O/${s}_hair_color.png; do [ -L $f ] && unlink $f; done
[ -n "$TONE" ] && $PY -I $L/locktone.py $W/l_sheet.npy $W/src.jpg $O/${s}_hair_color.png 1024 | tail -1
$PY -I $L/press.py $W/head.npz $W/src.jpg $W/pressed.npz > $W/press.txt 2>&1 || { tail -3 $W/press.txt; exit 1; }
$PY -I $L/under.py $W/src.jpg $W/plain.jpg | tail -1; $PY -I $L/shell.py $W/hair.npz ${SEED:-5} 2>&1 | tail -1 | cut -c1-260; $PY -I $L/shade.py $W/plain.jpg $O/${s}_head_color.jpg $O/${s}_hair_color.png | tail -1; $BL -b --factory-startup --python $L/model.py -- $W/src.fbx $W/hair.npz $W/hair.npz $O $s 2>&1 | grep -E "^IN done|Error"
[ -n "$YOKE" ] && { $BL -b --factory-startup --python $L/yoke.py -- $O/p.fbx $W/yoked.fbx $O/${s}_head_color.jpg $YOKE 2>&1 | grep -E "^YOKE done|Error"; [ -s $W/yoked.fbx ] && mv $W/yoked.fbx $O/p.fbx; }
