"""Clips of the FSD50K dataset (Fonseca, Favory, Pons, Font, Serra; UPF Music Technology Group, 2020; doi 10.5281/zenodo.4060432),
from its Hugging Face copy datasets/Fhrozen/FSD50k, commit ccf1acaff12f3f4a4c10052dddafbb6d22152c9b. Each clip keeps the licence its
author gave it, listed in the dataset's own metadata (raw/fsd/dev.json, eval.json); only CC0 and CC BY are taken. Nothing is fetched from
freesound.org, where the recordings were first published (its robots.txt refuses us): the link is for the credit."""
import json,os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
B='https://huggingface.co/datasets/Fhrozen/FSD50k/resolve/ccf1acaff12f3f4a4c10052dddafbb6d22152c9b/'; D=os.path.join(RAW,'fsd'); _m={}
def info(i):
    if not _m:
        for s in('eval','dev'):
            for k,v in json.load(open(fetch(B+'metadata/%s_clips_info_FSD50K.json'%s,os.path.join(D,s+'.json')))).items(): _m[k]=dict(v,split=s)
    return _m[str(i)]
def get_fsd(i):
    x=info(i); l=x['license']
    if 'publicdomain/zero' in l: L,U='CC0 1.0',CC0
    elif l.endswith('licenses/by/3.0/'): L,U='CC BY 3.0','https://creativecommons.org/licenses/by/3.0/'
    else: raise SystemExit('licence refused: %s %s'%(i,l))
    t=re.sub(r'\.(wav|mp3|aiff?|flac|ogg)$','',x['title'],flags=re.I)
    return fetch(B+'clips/%s/%s.wav'%(x['split'],i),os.path.join(D,'%s.wav'%i),.5),dict(title=t,author=x['uploader'],page='https://freesound.org/s/%s/'%i,lic=L,licurl=U)
