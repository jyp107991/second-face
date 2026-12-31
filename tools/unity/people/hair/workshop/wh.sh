# wh.sh <X>: whorl.sh on installed own_X into workshop W<X>c
S=/tmp/claude-0/s/249632833858/scratchpad; R=$S/n4/unity/Assets/SecondFace/People/Rocketbox/own_$1; W=$S/hw/H$1; mkdir -p $W/out; for f in $R/*.jpg $R/*.png; do ln -sfn $f $W/out/$(basename $f); done; [ -L $W/out/p.fbx ] && unlink $W/out/p.fbx
PYTHON=$S/rbx/venv/bin/python BLENDER=$S/blender/blender-4.5.18-linux-x64/blender bash $S/n4/tools/unity/people/hair/made/whorl.sh $R/own_$1.fbx $W/out/p.fbx "$2"
