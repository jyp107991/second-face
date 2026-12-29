"""take_gen.py <generate's folder> <tree> [apply]: what a LAND8 data build changed against the tree's HEAD; apply: put it into the tree's index and files (the people's data and the fight's; not the
kit's and sounds' .meta files nor ProjectSettings, which the editor rewrites by itself)."""
import sys,os,subprocess,collections,shutil
g,t=sys.argv[1],sys.argv[2]; only=[x[5:] for x in sys.argv[3:] if x.startswith('only=')]; apply='apply' in sys.argv[3:]; F=os.path.join(g,'files')
git=lambda *a,**k: subprocess.run(['git','-C',t,*a],capture_output=True,text=True,check=True,**k).stdout
names=[]
for d,_,fs in os.walk(F):
    for f in fs: names.append(os.path.relpath(os.path.join(d,f),F))
def ours(n):
    return n.startswith('unity/Assets/SecondFace/People/') or n in('unity/Assets/SecondFace/Combat/CombatSet.asset','unity/Assets/SecondFace/Core/Combat/AppliedSteps.cs','unity/Assets/SecondFace/Core/Combat/AimBlades.cs') or n.startswith('tools/unity/motion/')
take=sorted(n for n in names if ours(n) and (not only or any(o in n for o in only))); left=[n for n in names if not ours(n)]
head={l.split('\t',1)[1]:l.split()[2] for l in git('ls-tree','-r','HEAD','--',*{os.path.dirname(n)+'/' for n in take}).splitlines()}
h=git('hash-object','--stdin-paths','--no-filters',input='\n'.join(os.path.join(F,n) for n in take)+'\n').split()
diff=[(n,x) for n,x in zip(take,h) if head.get(n)!=x]
kind=lambda n: ('NEW ' if n not in head else '')+(n.rsplit('_',1)[-1] if n.endswith('.bytes') else os.path.splitext(n)[1] if 'Rocketbox/' in n else n)
print(len(names),'files in the build;',len(take),'ours;',len(diff),'differ from HEAD'); 
for k,c in sorted(collections.Counter(kind(n) for n,_ in diff).items()): print(f'  {c:4d} {k}')
print('left out:',collections.Counter(os.path.dirname(n) for n in left).most_common(8))
if apply:
    git('hash-object','-w','--stdin-paths','--no-filters',input='\n'.join(os.path.join(F,n) for n,_ in diff)+'\n')
    mode={l.split('\t',1)[1]:l.split()[0] for l in git('ls-files','-s','--',*[n for n,_ in diff]).splitlines()}
    git('update-index','--add','--index-info',input=''.join(f"{mode.get(n,'100644')} {x}\t{n}\n" for n,x in diff))
    skip={l[2:] for l in git('ls-files','-t','--',*[n for n,_ in diff]).splitlines() if l.startswith('S ')}
    out=0
    for n,_ in diff:
        p=os.path.join(t,n)
        if os.path.exists(p) or n not in skip and os.path.isdir(os.path.dirname(p)) and n not in head: shutil.copyfile(os.path.join(F,n),p+'.tmp'); os.replace(p+'.tmp',p); out+=1
    away=[n for n,_ in diff if not os.path.exists(os.path.join(t,n))]
    if away: git('update-index','--skip-worktree','--stdin',input='\n'.join(away)+'\n')
    print('put in:',len(diff),'of them as files here',out,'and by the index alone',len(away))
