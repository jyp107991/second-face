import re,sys,html,glob
seen={}
for f in glob.glob('an_*.html'):
    s=open(f,encoding='utf8',errors='replace').read()
    s=s[s.find('Search Results'):]
    for b in re.split(r'(?i)Download Mp3',s):
        m=re.findall(r'(?i)(/?Music/+[^"\']+\.mp3)',b); t=re.sub(r'\s+',' ',html.unescape(re.sub('<[^>]+>',' ',b))).strip()
        if m: seen[m[-1].lstrip('/')]=(f[3:-5],t.replace('Search Results','')[-200:])
for k,(c,t) in sorted(seen.items(),key=lambda x:x[1]):
    if re.search(r'Tempo: (Slow|Medium)',t,re.I) and not re.search(r'Mood:.*(bouncy|bright|uplift|epic|energ)',t,re.I): print(c,'|',k,'|',t)
