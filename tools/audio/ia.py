"""archive.org search helper: python3 ia.py 'query' [rows] ; prints id | licence | title | creator | dl"""
import sys,json,urllib.request,urllib.parse,time
def get(u):
    r=urllib.request.Request(u,headers={'User-Agent':'audio-library-fetch/1.0'})
    for i in range(4):
        try:
            return urllib.request.urlopen(r,timeout=60).read()
        except Exception as e:
            err=e; time.sleep(3*(i+1))
    raise err
def search(q,rows=50,sort='downloads desc'):
    p=[('q',q),('rows',rows),('output','json'),('sort[]',sort)]+[('fl[]',f) for f in('identifier','title','creator','licenseurl','downloads','item_size','subject')]
    return json.loads(get('https://archive.org/advancedsearch.php?'+urllib.parse.urlencode(p)))['response']
if __name__=='__main__':
    r=search(sys.argv[1],int(sys.argv[2]) if len(sys.argv)>2 else 50)
    print('found',r['numFound'])
    for d in r['docs']:
        print(d['identifier'],'|',(d.get('licenseurl')or'-').replace('http://creativecommons.org/','').replace('https://creativecommons.org/',''),'|',str(d.get('title'))[:90],'|',str(d.get('creator'))[:40],'|',round(int(d.get('item_size',0))/1e6),'MB')
