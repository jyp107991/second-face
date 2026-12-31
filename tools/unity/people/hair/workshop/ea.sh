# ea.sh <id> <L of lips> : brows and lips of the men with Male_Adult_09's photograph; trial in E<id>
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; PY=$S/rbx/venv/bin/python; T=$S/n4/tools/unity/people/hair/made; x=$1; mkdir -p E$x/out; for f in K$x/out/*; do g=${f##*/}; [ -e E$x/out/$g ] || cp $f E$x/out/$g; done
$PY -I browgain.py K$x/out/m017_head_color.jpg E$x/b.jpg "385,232,482,268;534,232,642,285" ${3:-1.9} ${4:-.45}; $PY -I $T/lips_lids.py E$x/b.jpg E$x/out/m017_head_color.jpg $2,21,22 1 | tail -1
SM=10 PX=420 ARMS=42 TURN=0,2,0,0 timeout 60 bash look.sh E$x nose.jpg .60:-.03:-4:0 .60:-.03:-4:38 > /dev/null 2>&1
