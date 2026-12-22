import json,re,os,sys
P=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','raw','pieces.json')))
bad=re.compile(r'humor|bouncy|ren faire|medieval|bright|epic',re.I)
badi=re.compile(r'kazoo|ukulele|accordion|choir|vocal|voice|sitar|tuba|bassoon|clavinet|theremin|organ\b|tabla|erhu|koto|brass|trumpet|trombone|horn|sax|harpsichord|banjo|calliope|didg|bagpipe|sleigh|glocken|celest|tango',re.I)
def f(ins,feel=None,lo=0,hi=999,nob=bad,noi=badi):
    for p in P:
        i=str(p['instruments']);fe=str(p['feel']);b=re.findall(r'\d+',str(p['bpm']) or '');b=int(b[0]) if b else 0
        if re.search(ins,i,re.I) and (not feel or re.search(feel,fe,re.I)) and not nob.search(fe) and not (noi and noi.search(i)) and lo<=b<=hi:
            print('%s | %s | %s | %s | %s | %s'%(p['title'],p['length'][3:],b,i[:80],fe[:50],re.sub(r'\s+',' ',str(p['description']))[:110]))
if __name__=='__main__':
    print('== guitar'); f('guitar|dobro|slide','dark|somber|calm|relax|eerie|myst|unnerv',0,110,noi=re.compile(badi.pattern+'|electric guitar|distort',re.I))
