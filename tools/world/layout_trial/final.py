import os
from PIL import Image,ImageDraw,ImageFont
import glob
D=os.environ['OUT'].rstrip('/')+'/'; f=[p for p in glob.glob('/usr/share/fonts/**/*.ttf',recursive=True) if 'DejaVuSans-Bold' in p or 'LiberationSans-Bold.' in p][0]; F=lambda n:ImageFont.truetype(f,n)
def sheet(rows,w,h,out,title,note,heads):
    P=16; T=112; R=46; S=Image.new('RGB',(2*w+3*P,T+len(rows)*(h+R+P)+8),(24,26,28)); g=ImageDraw.Draw(S)
    g.text((P,14),title,font=F(30),fill=(240,236,226)); g.text((P,54),note,font=F(18),fill=(170,172,170))
    for j,t in enumerate(heads): g.text((P+j*(w+P),82),t,font=F(22),fill=((226,150,110),(140,200,150))[j])
    y=T
    for a,b,ta,tb in rows:
        for j,(n,t) in enumerate(((a,ta),(b,tb))):
            x=P+j*(w+P); S.paste(Image.open(D+n+'.jpg').resize((w,h),Image.LANCZOS),(x,y+R-8)); g.text((x,y+6),t,font=F(19),fill=(235,232,224))
        y+=h+R+P
    S.save(D+out,quality=87,optimize=True); print(out,S.size)
sheet([('p_market_now','p_market_new','Meridian, Old Market','A poor trading quarter of the megacity'),('p_rich_now','p_rich_new','Halcyon, the terrace','A wealthy quarter: park, avenue, homes left, shops right'),('p_shale_now','p_shale_new','Shale','A poor desert town grown round its well'),('p_wild_now','p_wild_new','A ruin by the road (a different kind of place)','Open country: a creek, a path, one farm')],800,567,'layouts.jpg','Layout trial: today\'s maps against a new way of making them','Both sides redrawn with the same plain blocks, to compare the layout only. Not the game\'s graphics. No people drawn.',('TODAY','TRIAL'))
sheet([('g_market_y','g_market_a','Old Market','A poor trading quarter'),('g_rich_x','g_rich_b','Halcyon','A wealthy residential street'),('g_shale_y','g_shale_b','Shale','A poor desert town')],900,405,'game_view.jpg','The same layouts from the game\'s own camera','Plain blocks on both sides, same light. Not the game\'s graphics. No people drawn.',('TODAY','TRIAL'))
