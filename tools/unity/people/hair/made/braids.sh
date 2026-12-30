#!/bin/bash
# braids.sh <rows|boxes> <game id> <slot> <folder to work in> [rows or seed]: cornrows back to a tie, or box braids half tied back, on a Black woman's own head (README, "How a new haircut
# is made"). Then install.py <id>=<folder>/out.
# BLENDER and PYTHON (numpy, scipy, cv2, PIL) by environment; SKIN = her forehead's colour, LUM = her hair's light, CORD = the tie's colour. About a minute. Made this way: own_W6 (rows), own_W5 (boxes). Loose braids: LOOSE=18 WIRE=0 BRAID=5.2 LOW=-118; short twists: LOOSE=-14 WIRE=0 BRAID=4.3 LOW=-66 BOX=22 STRAND=twist. Rows wound into a bun: BUN=<radius> TIE=<x,y,z>.
# A man's head, his own hair cut short: HEAD=close and his skull's size (MOULD=<breadth,length,top>).
# The settings of each head: own_W7 rows 18 TIE=0,150,92 BUN=35 CORD=150,58,40 LUM=.0160; own_P32 rows 22 TIE=0,186,44 BUN=33 CORD=70,84,96 SKIN=150,96,64 LUM=.0150; own_P3 rows 15 CORD=120,52,44 LUM=.0160; own_P70 boxes 21 WIRE=0 BRAID=4.8 BOX=24 LOW=-118 CORD=104,60,44 LUM=.0160;
# own_P6 boxes 11 LOOSE=-20 WIRE=0 BRAID=4.7 LOW=-106 BOX=20.5 STRAND=twist LUM=.0180; own_P1 boxes 7 SKIN=150,96,64 LUM=.0165; own_P2 boxes 9 SKIN=150,96,64 LUM=.0150; own_P24 (a man's short locs) boxes 13 HEAD=close MOULD=152,192,113 LOOSE=-34 WIRE=0 BRAID=6.0 LOW=-74 BOX=20.5 STRAND=twist LUM=.0170 SKIN=92,54,38; own_P69 (short locs) boxes 13 LOOSE=-18 WIRE=0 BRAID=6.6 LOW=-82 BOX=27 STRAND=twist LUM=.0190.
set -e; style=$1; id=$2; slot=$3; export HAIR_WORK=$(realpath -m "$4"); n=$5; case $style in rows) s=row; n=${n:-24};; boxes) s=box; n=${n:-4};; *) echo "rows or boxes"; exit 1;; esac; H=$(cd "$(dirname "$0")" && pwd); P=$(cd "$H/../../../../../unity/Assets/SecondFace/People/Rocketbox/$id" && pwd); W=$HAIR_WORK; PY="${PYTHON:-python3} -I"; B="${BLENDER:-blender} -b --factory-startup"
mkdir -p "$W/out"; [ -f "$W/src.fbx" ] || { cp "$P/$id.fbx" "$W/src.fbx"; cp "$P/${slot}_head_color.jpg" "$W/src.jpg"; }
! grep -qa "${slot}_hair" "$W/src.fbx" || { echo "Error: this head already wears made hair: put the head as it was before into $W/src.fbx and src.jpg (from the history: the last commit before install.py)"; exit 1; }
$B --python "$H/../dump.py" -- "$W/src.fbx" "$W/head.npz" > "$W/log.txt" 2>&1
$PY "$H/${HEAD:-press}.py" "$W/head.npz" "$W/src.jpg" "$W/pressed.npz"
( $PY "$H/${s}sheet.py" 3 "$W/r_sheet.npz"; $B -t 3 --python "$H/sheet.py" -- "$W/r_sheet.npz" "$W/r_sheet.exr" 1536 12 3.2 >> "$W/log2.txt" 2>&1; $PY "$H/${s}tone.py" "$W/r_sheet.npy" "$W/out/${slot}_hair_color.png" 1024 ${LUM:-.0155} ${SKIN:-164,106,71} ${CORD:-126,74,52} ) &
$PY "$H/$style.py" "$W/shape.npz" "$n" | grep -v "^row,"; OUT="$W/edge_head.png" $PY "$H/edge_tone.py" "$W/shape.npz" "$W/src.jpg" | tail -2; $PY "$H/baby.py" "$W/edge_head.png" "$W/out/${slot}_head_color.jpg" | tail -2
$B -t 1 --python "$H/model.py" -- "$W/src.fbx" "$W/shape.npz" "$W/shape.npz" "$W/out" "$slot" 2>&1 | tee -a "$W/log.txt" | grep -E "^IN|Error"; wait
for f in "$P"/*_color.* "$P"/*_normal.* "$P"/*_dye.*; do b=$(basename "$f"); case $b in *.meta|${slot}_head_color.jpg|${slot}_hair_color.png) ;; *) ln -sf "$f" "$W/out/$b";; esac; done; rm -f "$W"/*_sheet.npy "$W/shape.npz"
