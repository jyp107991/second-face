# kk.sh <id>…: K<id>/out = the committed files of own_<id>, real copies
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; G="git -C $S/n4"; R=unity/Assets/SecondFace/People/Rocketbox
for x in "$@"; do mkdir -p K$x/out; for l in K$x/out/*; do [ -L $l ] && unlink $l; done; for f in $($G ls-tree --name-only HEAD $R/own_$x/ | grep -E "\.(jpg|png|fbx)$"); do g=${f##*/}; [ $g = own_$x.fbx ] && g=p.fbx; $G show HEAD:$f > K$x/out/$g; done; done
