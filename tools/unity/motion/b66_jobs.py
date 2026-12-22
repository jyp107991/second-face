"""B66: which job (and which set's jobs module) makes each CMU-derived clip of the project, the latest set defining a name
winning (v4.5 > v4.4 > v4.3 > v4.2 > v4.1 > v4), as combat v4.6 staged them. numpy only; python3 -I."""
import glob, json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import combat_v4_jobs as J, combat_v41_jobs as V1, combat_v42_jobs as V2, combat_v43_jobs as V3, combat_v44_jobs as V4, combat_v45_jobs as V5
SETS = [('v4', J), ('v4_1', V1), ('v4_2', V2), ('v4_3', V3), ('v4_4', V4), ('v4_5', V5)]
PROJECT = '/home/user/second-face/unity/Assets/SecondFace/Combat/Motion'


def latest():
    out = {}
    for tag, mod in SETS:
        for d in mod.JOBS: out[d['name']] = (tag, d)
    return out


def project_cmu():
    import b66_standf_jobs as SF     # the stand_f chain builds its own 7 clips (b66_standf_jobs), whatever their json's src says
    res = {}
    for f in sorted(glob.glob(os.path.join(PROJECT, '*.json'))):
        j = json.load(open(f)); n = os.path.basename(f)[:-5]
        if isinstance(j, dict) and str(j.get('src', '')).startswith('CMU ') and n not in SF.NAMES: res[n] = j
    return res


if __name__ == '__main__':
    L = latest(); P = project_cmu()
    by = {}
    for n, j in P.items():
        tag = L[n][0] if n in L else 'NONE'
        d = L.get(n, (None, {}))[1]
        r = d.get('range'); same = d.get('src') == j['src'][4:] and (isinstance(r, str) or [round(x, 3) for x in (r or [])] == [round(x, 3) for x in (j.get('range') or [])])
        by.setdefault(tag, []).append(n + ('' if same or not d.get('range') or isinstance(d.get('range'), str) else f" (job range {d.get('range')} vs json {j.get('range')})"))
    for k, v in by.items(): print(k, len(v), v)
