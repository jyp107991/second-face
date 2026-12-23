"""ear.py : an ear for the sound library. Two published audio models on the CPU (onnxruntime + numpy, no pickles):
  CED-small  AudioSet tagger, 527 classes (Xiaomi 'mispeech/ced-small'; ONNX export by the k2-fsa project)
             huggingface.co/k2-fsa/sherpa-onnx-ced-small-audio-tagging-2024-04-19  model.onnx
             commit afbf166bdf847d68f2adfe0c358be20d704c2289
  CLAP       zero-shot audio-text model (LAION 'larger_clap_general'; ONNX export by Xenova / Hugging Face)
             huggingface.co/Xenova/larger_clap_general  onnx/audio_model_quantized.onnx (saved as audio_q.onnx),
             onnx/text_model_quantized.onnx (text_q.onnx), tokenizer.json
             commit d78c3994912c441f0151a5cc44d86f6b7bf4c861
The models are not in the repository: put them in the folder named by EAR_MODELS (ced/ and clap/ inside it); each is checked
against SHA before it is loaded. Text embeddings are cached in EAR_MODELS/clap/text.npz.
Run: python3 -I ear.py tags FILE..."""
import hashlib,json,os,subprocess,sys
import numpy as np
M=os.environ.get('EAR_MODELS','models')
SHA={'ced/ced_small.onnx':'75f880efd4a3d3c4ca4011a83d7d35b00397597286f1217f0458342febafa392',
 'ced/labels.csv':'cdd1049833c4b86127c2773ac0d14a2754b6a6d0d1798002ed5c66e699708429',
 'clap/audio_q.onnx':'320b831d0043d36aa8cfad0f36b64b7c597fa9ff01a5a9b505e37632923cf9ac',
 'clap/text_q.onnx':'045614ce697750cf8876cb965ebfad3ef2d0ae7900dda897d7569f7be86521cd',
 'clap/tokenizer.json':'dc239041d98de27ffc3975473a1a23e3db4c937b23c138c38bbc66588bd247e5'}
def model(k):
    p=os.path.join(M,k); h=hashlib.sha256()
    with open(p,'rb') as f:
        for b in iter(lambda:f.read(1<<20),b''): h.update(b)
    if h.hexdigest()!=SHA[k]: raise SystemExit('%s is not the model this tool was calibrated on'%p)
    return p
def session(k):
    import onnxruntime as ort
    o=ort.SessionOptions(); o.intra_op_num_threads=2; o.inter_op_num_threads=1; o.enable_cpu_mem_arena=False
    return ort.InferenceSession(model(k),o,providers=['CPUExecutionProvider'])
def decode(p,sr,ch=1):
    b=subprocess.run(['ffmpeg','-v','error','-i',p,'-map','0:a:0','-f','f32le','-ac',str(ch),'-ar',str(sr),'-'],stdout=subprocess.PIPE,stderr=subprocess.PIPE)
    x=np.frombuffer(b.stdout,np.float32)
    if len(x)==0: raise RuntimeError(p+': '+b.stderr.decode()[:200])
    return x if ch==1 else x.reshape(-1,ch)
def htk(f): return 2595*np.log10(1+f/700)
def ihtk(m): return 700*(10**(m/2595)-1)
def slaney(f):
    f=np.asarray(f,float); return np.where(f>=1000,15+np.log(np.maximum(f,1e-9)/1000)*27/np.log(6.4),f*3/200)
def islaney(m): m=np.asarray(m,float); return np.where(m>=15,1000*np.exp((m-15)*np.log(6.4)/27),m*200/3)
def bank(sr,n,mels,lo,hi,kind):
    f=np.linspace(0,sr/2,n//2+1); a,b=(htk,ihtk) if kind=='htk' else (slaney,islaney)
    p=b(np.linspace(a(lo),a(hi),mels+2)); d=np.diff(p); s=p[:,None]-f[None]
    w=np.maximum(0,np.minimum(-s[:-2]/d[:-1,None],s[2:]/d[1:,None]))
    return w if kind=='htk' else w*(2/(p[2:]-p[:-2]))[:,None]
def power(x,n,hop):
    x=np.pad(x,(n//2,n//2),mode='reflect' if len(x)>n//2 else 'constant'); k=1+(len(x)-n)//hop
    w=np.hanning(n+1)[:-1]; i=np.arange(n)[None]+hop*np.arange(k)[:,None]
    return np.abs(np.fft.rfft(x[i]*w,axis=1))**2
class Ced:
    def __init__(s):
        import csv
        s.s=session('ced/ced_small.onnx'); s.names=[r['display_name'] for r in csv.DictReader(open(os.path.join(M,'ced/labels.csv')))]
        s.b=bank(16000,512,64,0,8000,'htk'); s.i=s.s.get_inputs()[0].name; s.ix={n:k for k,n in enumerate(s.names)}
    def feat(s,x):
        m=10*np.log10(np.maximum(power(x.astype(np.float64),512,160)@s.b.T,1e-10)); return np.maximum(m,m.max()-120).astype(np.float32).T
    def probs(s,x,pad=1.0,win=10.0):
        """527 class scores; sounds under pad seconds are followed by silence (-80 dB noise) up to pad; long ones: mean over 10 s windows"""
        n=int(pad*16000)
        if len(x)<n: x=np.concatenate([x,1e-4*np.random.default_rng(0).standard_normal(n-len(x)).astype(np.float32)])
        w=int(win*16000); r=[]
        for a in range(0,max(1,len(x)-w//2),w): r.append(s.s.run(None,{s.i:s.feat(x[a:a+w])[None]})[0][0])
        return np.mean(r,0)
class Clap:
    def __init__(s,text=False):
        s.s=session('clap/audio_q.onnx') if not text else None; s.b=bank(48000,1024,64,50,14000,'slaney')
    def embed(s,x,fill='silence'):
        """512-d unit vector of a sound at 48 kHz; over 10 s: the mean of 10 s windows. fill: 'silence' or 'repeat' for short sounds"""
        N=480000; r=[]
        for a in range(0,max(1,len(x)-N//2),N):
            y=x[a:a+N].astype(np.float64)
            if len(y)<N:
                if fill=='repeat': y=np.tile(y,max(1,N//len(y)))
                y=np.concatenate([y,np.zeros(N-len(y))])
            m=10*np.log10(np.maximum(power(y,1024,480)@s.b.T,1e-10))
            e=s.s.run(None,{s.s.get_inputs()[0].name:m[None,None].astype(np.float16 if 'float16' in s.s.get_inputs()[0].type else np.float32)})[0][0].astype(float); r.append(e/np.linalg.norm(e))
        e=np.mean(r,0); return e/np.linalg.norm(e)
class Bpe:
    """the RoBERTa byte-level tokenizer from tokenizer.json, for plain ASCII prompts"""
    def __init__(s):
        d=json.load(open(model('clap/tokenizer.json')))['model']; s.v=d['vocab']
        s.r={tuple(m.split(' ')) if isinstance(m,str) else tuple(m):k for k,m in enumerate(d['merges'])}
    def __call__(s,t):
        import re
        assert t.isascii(); r=[s.v['<s>']]
        for w in re.findall(r" ?[A-Za-z]+| ?[0-9]+| ?[^\sA-Za-z0-9]+",t):
            p=list(w.replace(' ','\u0120'))
            while len(p)>1:
                k,i=min((s.r.get((p[i],p[i+1]),1e9),i) for i in range(len(p)-1))
                if k==1e9: break
                p[i:i+2]=[p[i]+p[i+1]]
            r+=[s.v[q] for q in p]
        return r+[s.v['</s>']]
def texts(ts):
    """unit text embeddings, cached; the text model is only needed for texts not seen before"""
    p=os.path.join(M,'clap/text.npz'); c=dict(np.load(p)) if os.path.exists(p) else {}
    new=[t for t in dict.fromkeys(ts) if t not in c]
    if new:
        tk=Bpe(); se=session('clap/text_q.onnx'); names=[i.name for i in se.get_inputs()]
        for t in new:
            i=tk(t); f={'input_ids':np.array([i],np.int64),'attention_mask':np.ones((1,len(i)),np.int64)}
            v=se.run(None,{k:f[k] for k in names})[0][0].astype(float); c[t]=v/np.linalg.norm(v)
        np.savez(p,**c)
    return np.stack([c[t] for t in ts])
if __name__=='__main__' and sys.argv[1:2]==['tags']:
    c=Ced()
    for p in sys.argv[2:]:
        q=c.probs(decode(p,16000)); print(os.path.basename(p),' '.join('%s %.2f;'%(c.names[i],q[i]) for i in np.argsort(-q)[:6]))
