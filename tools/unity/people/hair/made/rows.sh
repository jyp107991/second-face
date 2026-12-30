#!/bin/bash
# rows.sh <game id> <slot> <folder to work in> [rows]: cornrows back to a tie, on a Black woman's own head (README, "How a new haircut is made"). Then install.py <id>=<folder>/out.
# BLENDER and PYTHON (numpy, scipy, cv2, PIL) by environment; SKIN = her forehead's colour, LUM = her hair's light, CORD = the tie's colour. About a minute. Made this way: own_W6.
set -e; id=$1; slot=$2; export HAIR_WORK=$(realpath -m "$3"); n=${4:-24}; H=$(cd "$(dirname "$0")" && pwd); P=$(cd "$H/../../../../../unity/Assets/SecondFace/People/Rocketbox/$id" && pwd); W=$HAIR_WORK; PY="${PYTHON:-python3} -I"; B="${BLENDER:-blender} -b --factory-startup"
mkdir -p "$W/out"; [ -f "$W/src.fbx" ] || { cp "$P/$id.fbx" "$W/src.fbx"; cp "$P/${slot}_head_color.jpg" "$W/src.jpg"; }
$B --python "$H/../dump.py" -- "$W/src.fbx" "$W/head.npz" > "$W/log.txt" 2>&1
$PY "$H/press.py" "$W/head.npz" "$W/src.jpg" "$W/pressed.npz"
( $PY "$H/rowsheet.py" 3 "$W/r_sheet.npz"; $B -t 3 --python "$H/sheet.py" -- "$W/r_sheet.npz" "$W/r_sheet.exr" 1536 12 3.2 >> "$W/log2.txt" 2>&1; $PY "$H/rowtone.py" "$W/r_sheet.npy" "$W/out/${slot}_hair_color.png" 1024 ${LUM:-.0155} ${SKIN:-164,106,71} ${CORD:-126,74,52} ) &
$PY "$H/rows.py" "$W/shape.npz" "$n" | grep -v "^row,"; OUT="$W/out/${slot}_head_color.jpg" $PY "$H/edge_tone.py" "$W/shape.npz" "$W/src.jpg" | tail -2
$B -t 1 --python "$H/model.py" -- "$W/src.fbx" "$W/shape.npz" "$W/shape.npz" "$W/out" "$slot" 2>&1 | tee -a "$W/log.txt" | grep -E "^IN|Error"; wait
for f in "$P"/*_color.* "$P"/*_normal.* "$P"/*_dye.*; do b=$(basename "$f"); case $b in *.meta|${slot}_head_color.jpg|${slot}_hair_color.png) ;; *) ln -sf "$f" "$W/out/$b";; esac; done; rm -f "$W"/*_sheet.npy "$W/shape.npz"
