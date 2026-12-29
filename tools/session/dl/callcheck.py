# callcheck.py <tree> ...: in the PlayMode tests, names called or named by typeof() without a dot before them that nothing in the repository declares; and, for the
# picks' own switches (Class.Name = ...), members of the game's own classes that nothing declares
import sys,re,subprocess,collections
def sh(t,*a): return subprocess.run(['git','-C',t]+list(a),capture_output=True,text=True).stdout
strip=lambda s:re.sub(r'//[^\n]*|/\*.*?\*/|@?\$?@?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'',lambda m:'""' if m.group(0)[-1] in '"' else ' ',s,flags=re.S)
KNOWN=set('Vector2 Vector3 Vector4 Quaternion Color Color32 Rect Bounds Ray Plane GameObject Texture2D Material Mesh MaterialPropertyBlock RenderTexture HashSet List Dictionary Action Func WaitForSeconds WaitForEndOfFrame WaitForFixedUpdate WaitForSecondsRealtime WaitUntil StringBuilder Random Regex Exception InvalidOperationException Timeout UnityTest Test Category PrebuildSetup Ignore Order TestCase TestCaseSource Values Explicit Matrix4x4 Keyframe AnimationCurve NativeArray SetUp TearDown SerializeField Range Header Tooltip DefaultExecutionOrder RequireComponent Destroy DestroyImmediate Instantiate GetComponent GetComponentInChildren GetComponentsInChildren StartCoroutine FindObjectsByType FindAnyObjectByType DateTime TimeSpan Stopwatch Mathf Math Debug Object Type Task Thread Tuple Guid Uri UnityWebRequest AndroidJavaClass AndroidJavaObject XmlDocument Vector2Int Vector3Int CultureInfo StreamWriter StreamReader FileInfo DirectoryInfo Process ProcessStartInfo MemoryStream BinaryReader BinaryWriter Label Button VisualElement ParticleSystem Animator Light Camera Transform Renderer SkinnedMeshRenderer MeshRenderer MeshFilter Collider BoxCollider'.split())
for t in sys.argv[1:]:
    files=[f for f in sh(t,'ls-files','unity/Assets/SecondFace').split('\n') if f.endswith('.cs')]
    src={}
    import os
    for f in files:
        p=t+'/'+f
        src[f]=strip(open(p,encoding='utf-8').read()) if os.path.exists(p) else strip(sh(t,'show','HEAD:'+f))
    decl=set(); mem=collections.defaultdict(set)
    for f,s in src.items():
        decl|=set(re.findall(r'\b(?:class|struct|interface|enum|delegate\s+[\w<>\[\],. ]+?|record)\s+([A-Z]\w*)',s))
        decl|=set(re.findall(r'[\w>\]\)?]\s+([A-Z]\w*)\s*(?:<[\w, ]+>)?\s*\(',re.sub(r'=>|\b(?:return|new|await|yield|else|in|is|as|case|throw|not|or|and|when)\s+','(',s)))
        decl|=set(re.findall(r'\b([A-Z]\w*)\s*(?:=|;|\{|,|\))',s))
    bad=collections.OrderedDict()
    for f,s in src.items():
        if '/Tests/PlayMode/' not in f: continue
        for m in re.finditer(r'(?<![\w.])([A-Z]\w*)\s*(?:<[\w, .\[\]]+>)?\s*\(|typeof\((?:\w+\.)*([A-Z]\w*)\)',s):
            n=m.group(1) or m.group(2)
            if n in KNOWN: continue
            d=(n in decl) if m.group(1) else re.search(r'\b(?:class|struct|enum|interface)\s+'+n+r'\b','\n'.join(src.values())) is not None
            if not d: bad.setdefault((f.split('/')[-1],n),s[:m.start()].count('\n')+1)
    # the picks' switches
    classes={}
    for f,s in src.items():
        for c in re.findall(r'\b(?:class|struct)\s+([A-Z]\w*)',s): classes.setdefault(c,[]).append(s)
    for f,s in src.items():
        if not f.endswith('HumanMotionGateTests.cs') and not f.endswith('WayPlayTests.cs'): continue
        for m in re.finditer(r'(?<![\w.])([A-Z]\w*)\.([A-Z]\w*)',s):
            c,n=m.groups()
            if c in classes and not any(re.search(r'\b'+n+r'\b',x) for x in classes[c]): bad.setdefault((f.split('/')[-1],c+'.'+n),s[:m.start()].count('\n')+1)
    print(t.split('/')[-1],len(files),'files;',len(bad),'names nothing declares'); [print('   ',a,b,'line',l) for (a,b),l in list(bad.items())]
