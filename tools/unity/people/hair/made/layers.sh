#!/bin/bash
# layers.sh <game id> <slot> <folder to work in> [seed]: straight or wavy hair cut in layers (a shag, a mullet) on a woman's own head whose photographed hair is combed close (README, "How a new haircut is made"). Then install.py <id>=<folder>/out.
# BLENDER and PYTHON (numpy, scipy, cv2, PIL) by environment; CUT = the cut's lengths in mm as json (layers.py names them), POLE = where the whorl lies, MELANIN = how dark the strands are drawn, GAIN = lighter or darker than her photograph. About a minute. Made this way: own_F2.
set -e; id=$1; slot=$2; export HAIR_WORK=$(realpath -m "$3") POLE=${POLE:-0,128,110} MELANIN=${MELANIN:-.62}; n=${4:-5}; H=$(cd "$(dirname "$0")" && pwd); P=$(cd "$H/../../../../../unity/Assets/SecondFace/People/Rocketbox/$id" && pwd); W=$HAIR_WORK; PY="${PYTHON:-python3} -I"; B="${BLENDER:-blender} -b --factory-startup"
mkdir -p "$W/out"; [ -f "$W/src.fbx" ] || { cp "$P/$id.fbx" "$W/src.fbx"; cp "$P/${slot}_head_color.jpg" "$W/src.jpg"; }
! grep -qa "${slot}_hair" "$W/src.fbx" || { echo "Error: this head already wears made hair: put the head as it was before into $W/src.fbx and src.jpg (from the history: the last commit before install.py)"; exit 1; }
[ -f "$W/head.npz" ] || $B --python "$H/../dump.py" -- "$W/src.fbx" "$W/head.npz" > "$W/log.txt" 2>&1
$PY "$H/close.py" "$W/head.npz" "$W/src.jpg" "$W/pressed.npz"
( $PY "$H/locksheet.py" "$W/l_sheet.npz" 2; $B -t 3 --python "$H/sheet.py" -- "$W/l_sheet.npz" "$W/l_sheet.exr" 1536 24 2.4 >> "$W/log.txt" 2>&1; $PY "$H/locktone.py" "$W/l_sheet.npy" "$W/src.jpg" "$W/out/${slot}_hair_color.png" 1024 ) &
rm -f "$W/out/${slot}_head_color.jpg"; $PY "$H/under.py" "$W/src.jpg" "$W/out/${slot}_head_color.jpg"; $PY "$H/layers.py" "$W/hair.npz" "$n"; wait
for f in head_normal.jpg opacity_color.png body_color.jpg body_normal.jpg body_dye.png; do ln -sf "$P/${slot}_$f" "$W/out/${slot}_$f"; done
$B --python "$H/model.py" -- "$W/src.fbx" "$W/hair.npz" "$W/hair.npz" "$W/out" "$slot" 2>&1 | grep -E "^IN|Error|line"
