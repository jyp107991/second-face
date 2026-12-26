# the app's icon (adaptive: a background and a foreground of 432 px, the safe circle 264 px; and one of both for the store)
import sys
# a head in profile facing right, about 0..100 by 0..130, the face's line at the right
P="M 33 126 C 34 112 33 104 27 95 C 15 82 9 68 10 50 C 11 24 32 6 58 6 C 78 6 92 17 95 33 C 96 39 95 43 95 47 C 95 50 97 52 98.5 55 C 100.5 59.5 105 65 107 69 C 108.5 72 106.5 74 103.5 75 C 101.5 75.6 100.6 76.4 100.8 78 C 101 79.6 102.6 80.8 102.6 82.6 C 102.6 84 101.2 84.8 99.8 85.4 C 101.4 86.2 102.2 87.4 101.8 89 C 101.4 90.6 99.6 91.4 99.4 93.2 C 99.2 95.2 100.4 96.6 99.8 99.6 C 99 103.8 95 106 89.6 106 C 83 106 77.6 104.6 74 105.6 C 70.6 106.6 69.6 110.6 70 116 C 70.3 120 71 123 72 126 Z"
def svg(bg,fg,size=432):
    s=f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="0 0 432 432">'
    s+='''<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2b2723"/><stop offset="1" stop-color="#171412"/></linearGradient>
    <linearGradient id="o" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#d99a3f"/><stop offset="1" stop-color="#a8621f"/></linearGradient>
    <linearGradient id="p" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#f4ecdc"/><stop offset="1" stop-color="#d9cbb0"/></linearGradient>
    <clipPath id="front"><path transform="translate(78 88) scale(2.02)" d="'''+P+'''"/></clipPath></defs>'''
    if bg: s+='<rect width="432" height="432" fill="url(#g)"/>'
    if fg:
        s+=f'<g><path transform="translate(150 74) scale(2.02)" d="{P}" fill="url(#o)"/>'
        s+=f'<path transform="translate(78 88) scale(2.02)" d="{P}" fill="url(#p)"/>'
        # where the two meet, the one behind shows through, as on a plate exposed twice
        s+=f'<g clip-path="url(#front)"><path transform="translate(150 74) scale(2.02)" d="{P}" fill="#a8621f" opacity="0.16"/></g></g>'
    return s+'</svg>'
open('bg.svg','w').write(svg(1,0)); open('fg.svg','w').write(svg(0,1)); open('icon.svg','w').write(svg(1,1,1024))
