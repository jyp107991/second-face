#!/bin/bash
# new3.sh <workshop folder> <own id>: build the hair, then the shape; out/p.fbx is the finished one
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw; w=$1; TONE=1 timeout 75 bash fc.sh $w 2>&1 | tail -1 | cut -c1-110; cp $w/out/p.fbx $w/hairy.fbx
$S/blender/blender-4.5.18-linux-x64/blender -b --factory-startup -t 1 --python $S/n4/tools/unity/people/bodies/reshape.py -- $w/hairy.fbx $w/shaped.fbx $S/n4/tools/unity/people/data/women_shapes.json $2 2>&1 | grep -E "RESHAPE|Error|line [0-9]" | cut -c1-190; [ -s $w/shaped.fbx ] && mv $w/shaped.fbx $w/out/p.fbx
SM=8 PX=330 ARMS=42 TURN=0,0,0,0 bash look.sh $w v.jpg .60:-.03:-4:0 .60:-.03:-4:38 .60:-.03:-14:-24 4.1:-.72:4:25 2>&1 | grep -i error
