# curw.sh <W> key=value,...: any head's shape alone in grey with other LOOSE settings (the head as last pressed), into z.jpg
S=/tmp/claude-0/s/249632833858/scratchpad; cd $S/hw || exit 1; W=$1; . ./$(echo $W | tr A-Z a-z).env; export HAIR_WORK=$S/hw/$W; L=$S/n4/tools/unity/people/hair/made
export LOOSE=$(python3 -I -c "
import json,sys
d=json.loads(sys.argv[1]); [d.__setitem__(k,json.loads(v)) for k,v in (q.split('=') for q in sys.argv[2].split(',') if q)]; print(json.dumps(d))" "$LOOSE" "$2")
$S/rbx/venv/bin/python -I $L/shell.py $W/hair.npz ${SEED:-5} 2>&1 | tail -1 | cut -c1-230; rm -f $W/gr_* z.jpg; bash gshape.sh $W; echo "$LOOSE" > $W/loose.txt
