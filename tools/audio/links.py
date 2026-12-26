import re,sys,html
s=open(sys.argv[1],encoding='utf8',errors='replace').read()
for m in re.finditer(r'(?is)<a [^>]*href=["\']([^"\']+)["\'][^>]*>(.*?)</a>',s):
    t=re.sub(r'\s+',' ',re.sub('<[^>]+>',' ',m.group(2))).strip(); print(m.group(1),'|',html.unescape(t)[:80])
