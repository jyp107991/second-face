import re,sys
src=open('/tmp/claude-0/s/249632833858/scratchpad/look/wears.py').read()
code=src[:src.find('npcs=json.load')]
exec(code)
data=open(N+'unity/Assets/SecondFace/Core/Npc/RbPeopleData.cs').read()
roles={}
for m in re.finditer(r'Id = "(\w+)"(.*?)(?=Id = "|\Z)',data,re.S):
    r=re.search(r'Roles = new\[\] \{ "(\w+)"',m[2]); roles[m[1]]=r[1] if r else None
if __name__=='__main__':
    for i in (sys.argv[1:] or roles): print(i,roles.get(i),layers('gate_'+i,roles.get(i) or 'settler'))
