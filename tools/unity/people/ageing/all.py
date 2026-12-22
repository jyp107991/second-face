import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rend import *
import sys
F_=[n for n in SELECT if not P[n]['male']]; M_=[n for n in SELECT if P[n]['male']]
order=lambda l:sorted(l,key=lambda n:(P[n]['people'],n)); F_,M_=order(F_),order(M_)
k=int(sys.argv[1]) if len(sys.argv)>1 else 6; pre=sys.argv[2] if len(sys.argv)>2 else 'age'
for tag,l,ref in (('women',F_,'Business_Female_02'),('men',M_,'Business_Male_07')):
    for i in range(0,len(l),k): sheet(l[i:i+k],f'{pre}_{tag}_{i//k+1}.jpg',refs=[ref]*len(l[i:i+k]),W=250,H=300)
