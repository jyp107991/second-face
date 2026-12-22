import re,html,glob
for n in range(1,15):
    s=open('sbp%d.html'%n,encoding='utf8',errors='replace').read(); s=re.sub(r'(?is)<(script|style)[^>]*>.*?</\1>',' ',s)
    for a in re.findall(r'(?is)<article.*?</article>',s) or [s]:
        m=re.search(r'href="(https://www\.scottbuckley\.com\.au/library/[a-z0-9-]+/)"',a); t=re.sub(r'\s+',' ',html.unescape(re.sub('<[^>]+>',' ',a))).strip()
        print(m.group(1).split('/')[-2] if m else '?','|',t[:300])
