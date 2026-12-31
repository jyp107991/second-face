#!/bin/bash
# qa.sh <W> <slot> <seed>: a curl cut's shape again with the strand pictures already made (TOP SIDE NAPE by environment); the final build is curls.sh
S=/tmp/claude-0/s/249632833858/scratchpad; W=$S/hw/$1; slot=$2; H=$S/n4/tools/unity/people/hair/made; export HAIR_WORK=$W CURLY=1 SHEET=0; PY="$S/rbx/venv/bin/python -I"; B="$S/blender/blender-4.5.18-linux-x64/blender -b --factory-startup"
$PY $H/${HEAD:-press}.py $W/head.npz $W/src.jpg $W/pressed.npz | tail -1; $PY $H/afro.py $3 $W/g 134 | tail -1
OUT=$W/edge_head.png $PY $H/edge_tone.py $W/g_cap.npz $W/src.jpg | tail -1; $PY $H/baby.py $W/edge_head.png $W/out/${slot}_head_color.jpg | tail -1
$PY $H/mesh.py $W/g_cap.npz $W/ball.npz $W/hair.npz; $B --python $H/model.py -- $W/src.fbx $W/g_cap.npz $W/hair.npz $W/out $slot 2>&1 | grep -E "^IN done|Error"
