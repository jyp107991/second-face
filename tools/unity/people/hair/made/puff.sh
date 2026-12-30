#!/bin/bash
# puff.sh <game id> <slot> <folder to work in> [seed]: a high puff on a Black woman's own head (README, "How a new haircut is made"): the moulded hairdo is pressed to a skull of real
# size, the hair is drawn strand by strand up to the tie along her own photographed hairline, and curls are laid over a dark core. Then install.py <id>=<folder>/out.
# BLENDER and PYTHON (numpy, scipy, cv2, PIL) by environment. About two minutes. Made this way: own_W7.
set -e; id=$1; slot=$2; export HAIR_WORK=$(realpath -m "$3"); seed=${4:-3}; H=$(cd "$(dirname "$0")" && pwd); P=$H/../../../../../unity/Assets/SecondFace/People/Rocketbox/$id; W=$HAIR_WORK; PY="${PYTHON:-python3} -I"; B="${BLENDER:-blender} -b --factory-startup"
mkdir -p "$W/out"; [ -f "$W/src.fbx" ] || { cp "$P/$id.fbx" "$W/src.fbx"; cp "$P/${slot}_head_color.jpg" "$W/src.jpg"; }      # (the head as it was before: kept, so that it can be run again)
$B --python "$H/../dump.py" -- "$W/src.fbx" "$W/head.npz" > "$W/log.txt" 2>&1
$PY "$H/press.py" "$W/head.npz" "$W/src.jpg" "$W/pressed.npz"; $PY "$H/cap.py" $seed "$W/g" 134 | tail -1; $PY "$H/tufts.py" 7 "$W/t_sheet.npz"
$B -t 2 --python "$H/sheet.py" -- "$W/g_sheet.npz" "$W/g_sheet.exr" 1408 12 >> "$W/log.txt" 2>&1 & $B -t 2 --python "$H/sheet.py" -- "$W/t_sheet.npz" "$W/t_sheet.exr" 1280 16 3.2 >> "$W/log2.txt" 2>&1 & wait
AM=134 $PY "$H/tone.py" "$W/g_sheet.npy" "$W/g704.png" 704 ${LUM:-.013}; $PY "$H/tone.py" "$W/t_sheet.npy" "$W/t1280.png" 1280 ${CURL:-.020} bare; $PY "$H/pack.py" "$W/g704.png" "$W/t1280.png" "$W/out/${slot}_hair_color.png"
OUT="$W/out/${slot}_head_color.jpg" $PY "$H/edge_tone.py" "$W/g_cap.npz" "$W/src.jpg" | tail -1; $PY "$H/ball.py" 2 "$W/ball.npz"; $PY "$H/mesh.py" "$W/g_cap.npz" "$W/ball.npz" "$W/hair.npz"
$B --python "$H/model.py" -- "$W/src.fbx" "$W/g_cap.npz" "$W/hair.npz" "$W/out" "$slot" 2>&1 | tee -a "$W/log.txt" | grep -E "^IN|Error"
for f in "$P"/*_color.* "$P"/*_normal.* "$P"/*_dye.*; do n=$(basename "$f"); case $n in *.meta|${slot}_head_color.jpg|${slot}_hair_color.png) ;; *) ln -sf "$f" "$W/out/$n";; esac; done; rm -f "$W"/*_sheet.npy "$W/g_cap.npz" "$W/ball.npz"
