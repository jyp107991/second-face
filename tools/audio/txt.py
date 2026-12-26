import sys,re,html
s=open(sys.argv[1],encoding='utf8',errors='replace').read()
s=re.sub(r'(?is)<(script|style|svg|nav)[^>]*>.*?</\1>',' ',s)
if len(sys.argv)>3: s=re.sub(r'(?i)<a [^>]*href="([^"]*)"[^>]*>',r' [\1] ',s)
s=re.sub(r'<[^>]+>','\n',s); s=html.unescape(s); s=re.sub(r'[ \t\r]+',' ',s); s=re.sub(r'\n\s*\n+','\n',s)
print(s[:int(sys.argv[2])])
