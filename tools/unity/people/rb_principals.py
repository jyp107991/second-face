"""rb_principals.py: the faces made for the story's own people (data/principals.json) as rows of data/rb_bodies.json ("principals"). Each stands on a body of the
library and has its clothes, dyes, trades and material; the face, the hair and the years are its own. rb_bodies.py calls it at its end; run by itself it redoes only these rows:
    python3 -I tools/unity/people/rb_principals.py && python3 -I tools/unity/people/rb_gen_core.py > unity/Assets/SecondFace/Core/Npc/RbPeopleData.cs"""
import json, os
HERE = os.path.dirname(os.path.abspath(__file__)); DATA = os.path.join(HERE, 'data')


def rows(people):
    by = {p['id']: p for p in people}; out = []
    for r in json.load(open(os.path.join(DATA, 'principals.json'), encoding='utf-8'))['principals']:
        b = by[r['body']]
        out.append(dict(id=r['id'], source='kept/' + r['kept'] if r['kept'] else 'head/' + r['head'], sex=r['sex'], age=r['age'], people=r['people'], body=b['body'], stands_on=r['body'], face=r['id'],
                        whose=r['whose'], sculpt=False, style=b['style'], roles=b['roles'], dye=b['dye'], body_mat=b['body_mat'], **({'out':r['out']} if r.get('out') else {})))
    return out


if __name__ == '__main__':
    p = os.path.join(DATA, 'rb_bodies.json'); d = json.load(open(p, encoding='utf-8')); counts = d.pop('counts'); d['principals'] = rows(d['people']); d['counts'] = counts
    with open(p + '.tmp', 'w', encoding='utf-8') as w: json.dump(d, w, indent=1)
    os.replace(p + '.tmp', p); print(len(d['principals']), 'of the story\'s own')
