#!/bin/bash
# round_all.sh <blender> <work folder> : round.py over every person of the story's own (People/Rocketbox/own_*), each once: one whose mesh has the finer head already is left. Checked before it is put in place
# (the same materials, bones and size as before, the head finer). Then the data build (Android workflow, land=generate), for the layers and the skins are told by the mesh's points.
B=$1; W=$2; T=$(cd "$(dirname "$0")" && pwd); G=$(cd "$T/../../../.." && pwd)/unity/Assets/SecondFace/People/Rocketbox; mkdir -p "$W"; export B W T G
one() { i=$1; "$B" -b --python "$T/round.py" -- "$G/$i/$i.fbx" "$W/$i.fbx" 2>&1 | grep -E "ROUND|Error" | tr '\n' ' ' | sed "s/^/$i /"; echo; }
export -f one; ls -d "$G"/own_*/ | xargs -n1 basename | xargs -P 4 -I{} bash -c 'one {}'
