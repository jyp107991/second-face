import re
s=open('/tmp/claude-0/s/249632833858/scratchpad/hw/samem.py').read()
s=re.sub(r"c=\[.*?\]","import os; c=sorted(f[:-4] for f in os.listdir(S+'hw/ph') if f.endswith('.jpg'))",s,1).replace("[f for f in glob.glob(S+'pf/rblib/%s/**/*head_color*'%k,recursive=True)]","[S+'hw/ph/'+k+'.jpg']").replace("(5*300,3*300)","(5*300,2*300)")
exec(s)
