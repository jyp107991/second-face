"""partings.py <hair sheet in> <out> <x0,y0,x1,y1 of the boxes on it, of 1024> [share .6]: the skin between boxed braids as dark as a scalp looks between tight hair. Painted in the forehead's own colour it drew an orange net over the head (own_W5, seen in the game 2026-12-31).
Only what is warm goes down (the hair is not touched); thread, cord and ties lie elsewhere on the sheet. Colour only: no new build of the head."""
import sys,cv2,numpy as np
a=cv2.imread(sys.argv[1],-1); n=a.shape[0]; x0,y0,x1,y1=[int(float(v)*n/1024) for v in sys.argv[3].split(',')]; k=float(sys.argv[4]) if len(sys.argv)>4 else .6
r=a[y0:y1,x0:x1]; L=cv2.cvtColor(r[...,:3].astype('f4')/255,cv2.COLOR_BGR2LAB); w=np.clip((L[...,2]-5)/8,0,1)[...,None]; o=L*np.array([k,k*.95,k*.9],'f4'); L=L*(1-w)+o*w; r[...,:3]=(np.clip(cv2.cvtColor(L.astype('f4'),cv2.COLOR_LAB2BGR),0,1)*255).round(); print('PARTINGS',int((w>.5).sum()),'texels darker'); cv2.imwrite(sys.argv[2],a)
