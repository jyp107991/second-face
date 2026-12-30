#!/bin/bash
# loose.sh <own_id> <slot> <folder>: loose hair by looks/<own_id>.env. The folder holds src.fbx (the whole person), src.jpg (the head's picture), clump.npz, and out/ with the other pictures. SHEET=1 draws the strand sheet anew.
HERE=$(cd "$(dirname "$0")" && pwd); id=$1; slot=$2; export HAIR_WORK=$(cd "$3" && pwd); W=$HAIR_WORK; PY="${PYTHON:?} -I"; B="${BLENDER:?} -b --factory-startup"; . "$HERE/looks/$id.env"; L=$W/log.txt; : > $L
$B --python "$HERE/../dump.py" -- $W/src.fbx $W/head.npz >> $L 2>&1; $PY "$HERE/press.py" $W/head.npz $W/src.jpg $W/pressed.npz >> $L 2>&1 || { tail -3 $L; exit 1; }
[ -s $W/l_sheet.npy ] && [ -z "$SHEET" ] || { $PY "$HERE/locksheet.py" $W/l_sheet.npz ${SHEETSEED:-4}; $B --python "$HERE/sheet.py" -- $W/l_sheet.npz $W/l_sheet.exr 1536 14 2.4 >> $L 2>&1; rm -f "${W:?}/l_sheet.exr" "${W:?}/l_sheet.npz"; }
$PY "$HERE/locktone.py" $W/l_sheet.npy $W/src.jpg $W/out/${slot}_hair_color.png 1024 | tail -1; $PY "$HERE/under.py" $W/src.jpg $W/plain.jpg | tail -1; $PY "$HERE/shell.py" $W/hair.npz ${SEED:-5} | tail -1; $PY "$HERE/shade.py" $W/plain.jpg $W/out/${slot}_head_color.jpg $W/out/${slot}_hair_color.png | tail -1
$B --python "$HERE/model.py" -- $W/src.fbx $W/hair.npz $W/hair.npz $W/out $slot 2>&1 | grep -E "^IN done|Error"
# YOKE=<height of the collar behind>: a head whose moulded hair hid that the library made no back of the neck and left the shirt open there (own_F3)
if [ -n "$YOKE" ]; then $B --python "$HERE/yoke.py" -- $W/out/p.fbx $W/yoked.fbx $W/out/${slot}_head_color.jpg $YOKE 2>&1 | grep -E "^YOKE done|Error"; mv $W/yoked.fbx $W/out/p.fbx; fi
