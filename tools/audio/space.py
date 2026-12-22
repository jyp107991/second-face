"""guard: called before every download. raw/ must stay under 150 MB, and / must keep 4500 MB free"""
import os,shutil,sys
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','raw')
def used(): return sum(os.path.getsize(os.path.join(d,f)) for d,_,fs in os.walk(R) for f in fs)/1e6
def check(need=0):
    free=shutil.disk_usage('/').free/2**20; u=used()
    if free<4500: raise SystemExit('STOP: free disk on / is %.0f MiB, under 4500'%free)
    if u+need>148: raise SystemExit('RAW FULL: raw/ is %.0f MB and the next file is %.0f MB'%(u,need))
    return free,u
if __name__=='__main__': print('free %.0f MiB, raw %.0f MB'%check())
