# tolook.py <w.env> <own_id> <first line>: the workshop's settings as looks/<own_id>.env
import re,sys
S='/tmp/claude-0/s/249632833858/scratchpad/'; M=S+'n4/tools/unity/people/hair/made/'; w,i,head=sys.argv[1:]; e={}
for l in open(S+'hw/'+w).read().splitlines():
    m=re.search(r"LOOSE=('\{.*?\}')",l)
    if m: e['LOOSE']=m.group(1); l=l.replace(m.group(0),'')
    l=re.sub(r"CUT='.*?'",'',l)
    for k,v in re.findall(r"(\w+)=(\S*)",l): e[k]=v
e['FAIR']=e['MAP']=f'$HERE/looks/{i}_hair.png'; e['CLUMP']='$HAIR_WORK/'+e['CLUMP'].split('/')[-1]
open(M+f'looks/{i}.env','w').write('# '+head+'\n'+''.join(f"export {k}={v}\n" for k,v in e.items()))
