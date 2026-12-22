import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from pieces import *
n=re.compile(badi.pattern+'|drum kit|flute|harp|bell|zither|santur|tanpura|electric guitar',re.I)
print('== dark ambient'); f(r'synth|drone|pad|strings|cello|bass','dark|eerie|myst|somber',0,75,re.compile(r'humor|bouncy|ren faire|medieval|bright|epic|driving|groov',re.I),n)
