import sys,os,uuid
for p in sys.argv[1:]:
    m=p+'.meta'
    if not os.path.exists(m): open(m,'w').write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n"); print(m)
