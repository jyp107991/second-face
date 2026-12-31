#!/bin/bash
# rs.sh <id>: the committed head and body of own_<id>, reshaped into K<id>/out, pictures v.jpg (whole, turned, face)
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw; i=$1; [ -s K$i/was.fbx ] || { bash kk.sh $i >/dev/null 2>&1; cp K$i/out/p.fbx K$i/was.fbx; }
$S/blender/blender-4.5.18-linux-x64/blender -b --factory-startup -t 1 --python $S/n4/tools/unity/people/bodies/reshape.py -- K$i/was.fbx K$i/new.fbx $S/n4/tools/unity/people/data/women_shapes.json own_$i 2>&1 | grep -E "RESHAPE|Error|line [0-9]"; [ -s K$i/new.fbx ] && cp K$i/new.fbx K$i/out/p.fbx.t && mv K$i/out/p.fbx.t K$i/out/p.fbx
[ -n "$2" ] || SM=8 PX=380 ARMS=42 TURN=0,-30,0,-10 bash look.sh K$i v.jpg ${V:-4.3:-.72:4:25 4.3:-.72:4:100 .56:-.01:-6:22} 2>&1 | grep -iE "error" 
