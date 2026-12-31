#!/usr/bin/env python3
"""Who of the library stands for each named person: worked out once for the whole cast and written as a table.

The library holds 79 people and the story names some 460 who stand somewhere, so faces repeat. Drawn one place at a time (RbPeople.Pick,
each apart from the people of their own map only), 55 of the 60 people who say most had somebody with their very face within three levels of
them, and three pairs met in the first hour (2026-12-26). Here everybody is weighed together: what a face costs its person (their trade's
clothes, their people, their years: RbPeople.Pick's own weights, and a face much too old, which no ageing undoes) against what it costs that
somebody else wears it, by how near the two are in the story (data place_levels.json: the level a place is met at) and how much they say.
Whoever is met on the road is in the places of the encounter's regions; those of one encounter stand together.

Two bodies can be one man in other clothes: the 79 have 53 faces (ONE; the played first hour of 2026-12-26 still had two pairs alike, each two
bodies with one head). Read from the bodies as in the game (the heads' surfaces laid on one another: 17 groups of theirs lie 0-0.6 mm apart, all
others 0.9 and more) and from the face in their photographs (alike by 0.95 and more on heads up to 3 mm apart), then looked at one by one.

    python3 -I tools/unity/people/cast_faces.py [--again | --few | --kept | --hair | --check]

Writes unity/Assets/SecondFace/Core/Npc/RbCastData.cs. Whoever has a face keeps it: a run gives one to those who are new, and another to those
who stand in one map with their double. --again weighs everybody anew (a face held is worth KEEP); --check writes nothing and fails when
somebody has none. --few gives the faces of a people the library has few of to more of that people (FEW). --hair deals
again to whoever wears an office cut without cause (NEAT). Prints counts only (names and places are the story's)."""
import collections, json, os, random, re, sys
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
C = os.path.join(ROOT, 'unity/Assets/StreamingAssets/content/')
NPC = os.path.join(ROOT, 'unity/Assets/SecondFace/Core/Npc/')
OUT = NPC + 'RbCastData.cs'
SAME, NEAR, MID, FAR = 600.0, 2.0, 1.0, 0.12     # two of one face: in one map, met within a level, within three, further off
MOST, MOST_BOTH, PRINCIPALS = 3.0, 8.0, 60       # and one of them, or both, among those who say most
WITH, BOTH_WITH = 3.0, 40.0                      # one of them a companion, who goes wherever the player goes; two companions
OPENING, EARLY = 6, 60.0                         # and both met by this level: every player meets them, in the first hours (at 3 there were 11 to 14 such pairs among 470, at 60 one, the rest as good)
ROAD = 0.5                                       # and one of them met on the road alone, once and in passing
KEEP = 0.7
# A people the library has a face or two of (one Black woman, two Black men). On 2026-12-28 most who carry a West or East African name stood in northern
# European bodies: her one face was kept for her suit's trade. Her suit is a jacket and trousers, and what is worn over it is of the trade and in its colours:
# so it is lent to women of her people of any trade (LENT). --few goes through them, who says most first, and gives such a face to each with a name of theirs
# who has nobody of the same face in their own places or, where one of the two is among those who say most, met within a level of
# them; a guard called by their post gives such a face up; nor one more than twelve years older than they are; nobody changes for a face that is not of their people either, and the companions keep theirs.
FEW, THEIRS, LENT = {'africa'}, 14.0, {'Business_Female_01'}
OLDER, WAY_OLD = 20.0, 150.0                      # and a face this many years older than its person: sooner a rich person in plain clothes (a girl of 19 wore a face of 55)
BARE = 120.0                                     # one of the rich in clothes that are not a rich person's (nothing is worn over theirs, RbLayers.For): only sooner than a double beside them
ONE = ['Business_Female_04 Medical_Female_02 rel_FA06k rel_FA10k', 'Construction_Female_01 Female_Adult_13', 'Female_Adult_09 Medical_Female_03',
       'Female_Adult_11 Medical_Female_01', 'Business_Male_01 Medical_Male_01', 'Business_Male_02 cap_Police_Male_05n',
       'Business_Male_03 cap_Police_Male_03n cap_PM01i', 'Business_Male_05 Construction_Male_08 cap_Military_Male_02n rel_MA21pk',
       'Business_Male_07 Construction_Male_02', 'Construction_Male_03 Male_Adult_12', 'Construction_Male_05 Male_Adult_13',
       'Construction_Male_06 Male_Adult_01', 'Construction_Male_07 Male_Adult_08', 'Gardener_Male_01 Male_Adult_05 cap_PM02m Construction_Male_01',
       'Male_Adult_03 cap_Security_Male_01n', 'Male_Adult_06 Medical_Male_02', 'Male_Adult_14 Medical_Male_03',
       'Police_Male_07 rel_MA19k', 'Sports_Male_04 cap_Fire_Male_07n Male_Adult_20']
ONE = {b: g.split()[0] for g in ONE for b in g.split()}
# one head under another photograph (another beard, another skin): brothers rather than one man, weighed by half
# the faces made for the story's own people (data/principals.json, owner 2026-12-29: whoever matters has a face nobody else has, and the eleven faces the owner kept are in
# the game): one with a name to it is that person's and nobody else's; the others go to people of their own people who have no face of theirs, or share one with more than
# MANY, at most MANY to a face and never two in one place (--kept).
# At most MANY named people to one face, over the whole cast and not only the story's own faces, and never two in one town (owner, 2026-12-29); in the megacity, in one district.
CROWD = 400.0                                     # what each one over MANY costs, for every one who is there already
STORY = json.load(open(os.path.join(ROOT, 'tools/unity/people/data/principals.json'), encoding='utf-8'))['principals']; MANY = 5; CITY = 10
HALF = [('Business_Male_05', 'cap_MA17k'), ('Construction_Male_05', 'cap_Police_Male_01n'), ('cap_Military_Male_03n', 'cap_Police_Male_04n')]
GROWN = 14                                        # from this age on people wear a grown person's body (the library has three children, of about ten)
KIN = 100.0                                       # a face reshaped from the head an important person wears, on that person's own map: rather anybody else, but sooner this than one face twice
def one(b): return ONE.get(b, b)
TAKEN = {one(r['head']) for r in STORY if r['whose'] and r.get('head')}   # (the library's heads that people who matter wear whole, hair/whole.txt: the library's own body with that head is nobody else's)
# what the story's own words say of a head, beside the portrait that shows it (read one by one, 2026-12-27: eleven men spoken of with a beard or a moustache
# were clean-shaven, two with a shaved head had a full one, three red heads were black, fair and brown). Looked at on the photographs; nobody of the library's
# women has a shaved head or true red hair: the most coppery brown stands for it, a dark red-brown half. (Where no such face could be given without a double
# beside it, the words were changed to the face.)
HEADS = [(r['id'], r['head']) for r in STORY if r['id'].startswith('own_P') and r.get('head')]; DYED = 'own_P19 own_P20 own_P34 own_P59'   # (hair/crowd.txt: fair hair made brown)
def those(names): return ' '.join(names.split() + [i for i, h in HEADS if h in names.split()])   # and the towns' faces made from those heads: the hair and the beard are the head's own
FULL = those('Gardener_Male_01 Male_Adult_04 Male_Adult_05 Male_Adult_15 Construction_Male_01 Delivery_Male_01 cap_DM01s cap_PM02m rel_MA15s'); CHIN = those('Fire_Male_04 Police_Male_07 Wood_Male_01 Police_Male_01 cap_MA17k cap_Police_Male_01n rel_MA19k')
BALD = 'Business_Male_04 Business_Male_07 Construction_Male_02'; FAIR = ' '.join(x for x in those('Business_Female_02 Construction_Female_01 Female_Adult_01 Female_Adult_04 Female_Adult_13 Female_Adult_17 Sports_Female_01').split() if x not in DYED.split())
LOOSE = 'Business_Female_02 Business_Female_03 Construction_Female_01 Female_Adult_03 Female_Adult_05 Female_Adult_08 Female_Adult_13 Female_Adult_14 Female_Adult_15'; HERS = 'Business_Female_01 own_W5 own_W6 own_W7'
LOOKS = {'beard': (FULL, CHIN), 'moustache': (CHIN + ' Medical_Male_03', FULL), 'shaved': (BALD, ''), 'red': ('Male_Adult_11 Female_Adult_15', 'Female_Adult_12'), 'dark': ('!' + FAIR, ''),
         # how the women wear it (drawn from their own meshes, from the side and from behind, 2026-12-27: five spoken of with their hair cut short had a tail, a mane or a bob, four with a braid wore it loose or short)
         'cropped': (those('Construction_Female_01 Female_Adult_13'), those('Business_Female_03 ' + HERS)), 'braid': ('!' + those(LOOSE + ' ' + HERS), those(HERS)),
         'silver': ('Business_Female_02', ''),
         'fair braid': (those('Female_Adult_01'), 'Female_Adult_04 Female_Adult_17')}
SAID = dict(npc_ar_06='beard', npc_dk_10='beard', npc_ds_05='beard', npc_ds_09='beard', npc_hc_07='beard', npc_hs_08='beard', npc_nb_11='beard', npc_nw_06='beard',
            npc_rc_14='beard', npc_sk_08='beard', npc_tm_w1='beard', npc_dk_13='moustache', npc_mk_04='moustache', npc_nw_14='moustache', npc_rc_07='moustache', npc_hc_13='shaved', npc_hs_13='shaved',
            npc_nw_02='red', npc_hc_02='dark', npc_nw_11='dark', npc_rc_16='cropped', npc_nb_01='silver', npc_hs_15='braid',
            npc_nw_05='braid', npc_or_02='braid', npc_rc_02='braid', npc_rc_g4='braid', npc_tm_01='braid', npc_nw_07='fair braid',
            npc_c9_02='beard', npc_c9_r3='beard', npc_md_01='beard', npc_of_01='beard')   # (these are spoken of in others' talks)
UNSAID = 15.0                                     # a face that is not as the words beside it say (half of it for one that nearly is)
def unsaid(i, b):
    if i not in SAID: return 0.0
    full, half = LOOKS[SAID[i]]; has = (b in full.split()) if full[0] != '!' else b not in full[1:].split()
    return 0.0 if has else UNSAID / 2 if b in half.split() else UNSAID
# Whose hair is neat (owner, 2026-12-30: the library's office cuts "for wealthier people, older people, people in a formal well to [do] working capacity, but they shouldnt be the end all and be all for
# everyone"). Looked at head by head: of the men's these are neat, the rest shorn, bald, cropped, spiked, curled, long, in locs or under a cap; of the women's all but four are.
NEAT_M = set(map(one, 'Male_Adult_01 Male_Adult_02 Male_Adult_03 Male_Adult_13 Male_Adult_14 Business_Male_01 Business_Male_02 Business_Male_03 Business_Male_06 Medical_Male_03 Police_Male_06 cap_Pilot_Male_03n cap_Security_Male_01n'.split()))
WILD_F = set('Female_Party_01 Female_Party_02 Female_Adult_12 Business_Female_03'.split()); NEAT, WILD, SETTLED = 12.0, 3.0, 50   # (what a neat cut costs somebody who has no cause for one; a rough one somebody who has; the age from which one has)
def cause(n):    # for a neat cut
    a = float((n.get('look') or {}).get('age') or 35); r = n.get('role'); return a >= SETTLED or r in ('gilded', 'corp', 'medic') or r == 'trader' and a >= 40
def cut(b):      # the library's head whose hair it is
    h = next((r.get('head') for r in STORY if r['id'] == b), b); return cut(h) if h and h != b and h.startswith('own_') else one(h or b)
def neat(b, man): return cut(b) in NEAT_M if man else cut(b) not in WILD_F
LIKE = {(x, y): .5 for a, b in HALF for x, y in ((a, b), (b, a))}
# one head of the library reshaped twice is two people with one hairdo: like brothers or sisters, so not in one place either (and not where the person who matters stands who is that very head)
HEAD = {r['id']: one(r['head']) for r in STORY if r.get('head')}
def root(b): return HEAD.get(b, one(b))
def alike(a, b): return 1.0 if a == b else .9 if one(a) == one(b) else max(LIKE.get((one(a), one(b)), 0.0), .5 if root(a) == root(b) else 0.0)   # (one face twice: rather in other clothes)

def load(n):
    d = json.load(open(C + n, encoding='utf-8'))
    return {x['id']: x for x in (d if isinstance(d, list) else d.values())}

def library():
    out = []; story = {r['id'] for r in STORY}
    for l in open(NPC + 'RbPeopleData.cs', encoding='utf-8'):
        m = re.search(r'Id = "(\w+)", Male = (\w+), Age = ([\d.]+), People = "(\w+)", Style = "(\w+)", Roles = (.*?), Own', l)
        if m: out.append(dict(id=m[1], male=m[2] == 'true', age=float(m[3]), people=m[4], style=m[5], roles=re.findall(r'"(\w+)"', m[6]), story=m[1] in story))
        elif 'new RbPerson' in l: sys.exit('not read: ' + l[:120])
    return [p for p in out if p['roles']]

def machines():  # (Core Machines: they are of one make, and no face of theirs is seen)
    s = open(NPC + 'Machines.cs', encoding='utf-8').read(); return {i: re.search(r'Body = "(\w+)"', s)[1] for i in re.findall(r'\["(npc_\w+)"\] = new Make', s)}

ALIAS = {'caucasian': 'north_european', 'european': 'north_european', 'african': 'west_african', 'asian': 'east_asian'}
GROUP = {'west_african': 'africa', 'east_african': 'africa', 'caribbean': 'africa', 'east_asian': 'east', 'southeast_asian': 'east',
         'north_european': 'europe', 'mediterranean': 'europe', 'south_asian': 'south', 'latin_american': 'americas', 'indigenous_american': 'americas'}
def kin(a, b):   # RbPeople.Kin
    if a is None or b is None: return 0.5
    if a == b: return 1.0
    x, y = GROUP.get(a, a), GROUP.get(b, b)
    if x == y: return 0.6
    return 0.3 if (x == 'europe' and y in ('south', 'americas')) or (y == 'europe' and x in ('south', 'americas')) else 0.0

def shares(a, b):   # is a shared face of the story's for them: one of their own people, or of those next to them where the library has few of either
    if a is None: return GROUP.get(b, b) not in FEW      # (nothing is said of where their people came from: 21 of the 203 named women; on 2026-12-29 that shut them out of every face made for the towns)
    return a == b or (g := GROUP.get(a, a)) == GROUP.get(b, b) and g != 'europe'

def male(n):     # Routine.Male
    l = n.get('look') or {}; beard = (l.get('over') or {}).get('facialHair')
    return True if beard and beard != 'none' else l.get('frame') == 'broad'

NAMES = set("""Achebe Adebayo Adeyemi Adjei Ajayi Asamoah Asante Asiedu Bankole Bello Boateng Brill Chidi Coker Danso Deel Diallo Diop Dube Fenner Frimpong Girma Kamara Kariuki Kibet
Kwarteng Lawal Lowe Mekonnen Mutasa Mwangi Nkemelu Nnadi Nwosu Oduya Ofori Okafor Okeke Okello Okonjo Okoro Okoye Olatunji Osei Owusu Oyelaran Oyo Sarr Tadesse Uzor Wekesa Wolde""".split())
def called(n):   # by a name of a people of FEW, first or last (Adaeze Brill, Oyin Fenner, Mama Deel, Idris Lowe)
    return not NAMES.isdisjoint(n['name'].split())

def words(o):
    if isinstance(o, dict): return sum(words(v) for k, v in o.items() if k != 'id')
    if isinstance(o, list): return sum(map(words, o))
    return len(o.split()) if isinstance(o, str) and ' ' in o else 0

def main():
    npcs, maps, lib = load('npcs.json'), load('maps.json'), library()
    levels = json.load(open(C + 'place_levels.json', encoding='utf-8'))['places']
    said = {i: words(d) for i, d in load('dialogues.json').items()}
    def level(k):
        if k in levels: return levels[k]
        s = maps[k].get('settlement')
        if s in levels: return levels[s]
        return next((levels[p] for p in sorted(levels, key=len, reverse=True) if k.startswith(p)), None)
    at = collections.defaultdict(list)
    for k in sorted(maps):
        for p in maps[k].get('npcs') or []:
            if p.get('def') in npcs and k not in at[p['def']]: at[p['def']].append(k)
    spots = json.load(open(C + 'world_map.json', encoding='utf-8'))['locations'].values()
    region = collections.defaultdict(set)
    for s in spots: region[s['region']].update(l for l in (levels.get(s['id']), levels.get(s.get('settlement')), s.get('map') and level(s['map'])) if l is not None)
    road = collections.defaultdict(set)
    for e in load('road_encounters.json').values():
        for n in e.get('npcs') or []:
            d = n if isinstance(n, str) else n.get('def')
            if d in npcs: at[d].append('road:' + e['id']); road[d].update(l for r in e['regions'] for l in region[r])
    theirs_alone = {r['whose']: r['id'] for r in STORY if r['whose']}
    made = {**machines(), **theirs_alone}; who = [i for i in sorted(npcs) if at.get(i) and i not in made and float((npcs[i].get('look') or {}).get('age') or 35) >= 16]
    lv = {i: sorted({l for k in at[i] if not k.startswith('road:') and (l := level(k)) is not None} | road[i]) for i in who}
    size = collections.Counter(m.get('settlement') for m in maps.values())   # (the megacity, 183 named people on fourteen maps: a district of it is a town, and one map is told already)
    town = {i: {s for k in at[i] if k in maps and (s := maps[k].get('settlement')) and size[s] < CITY} for i in who}
    passing = {i for i in who if all(k.startswith('road:') for k in at[i])}
    say = {i: said.get(npcs[i].get('dialogue') or '', 0) for i in who}
    first = set(sorted(who, key=lambda i: (-say[i], i))[:PRINCIPALS])
    beside = set(re.findall(r'"inParty": ?"(\w+)"', open(C + 'dialogues.json', encoding='utf-8').read())) & set(who)
    held = dict(re.findall(r'\["(\w+)"\] = "(\w+)"', open(OUT, encoding='utf-8').read())) if os.path.exists(OUT) else {}

    tidy = {p['id']: neat(p['id'], p['male']) for p in lib}; of_ = {p['id']: p['people'] for p in lib}
    def loss(i):
        n = npcs[i]; l = n.get('look') or {}; m, age, role = male(n), float(l.get('age') or 35), n.get('role'); ppl = ALIAS.get(l.get('ancestry'), l.get('ancestry')); o = {}
        for p in lib:
            if p['male'] != m or not p['story'] and one(p['id']) in TAKEN or p['story'] and (p['id'] in theirs_alone.values() or not shares(ppl, p['people'])): continue
            if (p['style'] == 'child') != (age < GROWN): continue                       # a child's body is a child's, and nobody else's
            if '--hair' in sys.argv and i in held and held[i] in of_ and kin(ppl, p['people']) < kin(ppl, of_[held[i]]): continue   # (nobody goes further from their own people for a haircut)
            fits = role is None or role in p['roles']
            own = GROUP.get(p['people']) in FEW and GROUP.get(ppl) in FEW and called(n)
            if not fits and p['style'] in ('formal', 'medic') and not (own and p['id'] in LENT): continue   # never office or hospital wear out of its trade
            old = p['age'] - age - 8
            o[p['id']] = (0 if fits else BARE if role in ('gilded', 'corp') else 5) - (THEIRS if own else 4) * kin(ppl, p['people']) + abs(age - p['age']) / 9 + max(0, old) / 1.5 + (WAY_OLD if p['age'] - age > OLDER else 0) + unsaid(i, p['id']) + (NEAT if tidy[p['id']] and not cause(n) else WILD if not tidy[p['id']] and cause(n) and p['age'] < SETTLED else 0) - (KEEP if held.get(i) == p['id'] else 0)
        b = min(o.values()); return {k: v - b for k, v in o.items()}
    where = {r['whose']: r for r in STORY if r['whose'] and r.get('head')}
    beside_them = {i: {root(r['id']) for w, r in where.items() if set(at[w]) & set(at[i])} for i in who}
    base = {i: {b: v + (KIN if root(b) in beside_them[i] else 0) for b, v in loss(i).items()} for i in who}; bodies = sorted(p['id'] for p in lib)
    def pair(a, b):
        if set(at[a]) & set(at[b]) or town[a] & town[b]: return SAME
        if a in beside and b in beside: return BOTH_WITH
        g = min((abs(x - y) for x in lv[a] for y in lv[b]), default=99)
        early = EARLY if lv[a] and lv[b] and min(lv[a]) <= OPENING and min(lv[b]) <= OPENING else 1
        return max(WITH if a in beside or b in beside else 0, NEAR if g <= 1 else MID if g <= 3 else FAR) * (MOST_BOTH if a in first and b in first else MOST if a in first or b in first else 1) * early * (ROAD if a in passing or b in passing else 1)
    P = {}
    for x, a in enumerate(who):
        for b in who[:x]:
            if male(npcs[a]) == male(npcs[b]): P.setdefault(a, {})[b] = P.setdefault(b, {})[a] = pair(a, b)
    B = np.array([[base[i].get(b, np.inf) for b in bodies] for i in who]); S = np.array([[alike(a, b) for b in bodies] for a in bodies])
    W = np.array([[P[i].get(o, 0.0) for o in who] for i in who]); row = {i: k for k, i in enumerate(who)}; col = {b: k for k, b in enumerate(bodies)}
    group = {f: k for k, f in enumerate(sorted({one(b) for b in bodies}))}; G = np.array([group[one(b)] for b in bodies])
    def settle(face, order):
        f = np.array([col[face[i]] if face.get(i) else -1 for i in who]); has = f >= 0
        n = np.bincount(G[f[has]], minlength=len(group)); c = W[:, has] @ S[f[has]]; moved = True                                   # what each body costs each person, for who else wears its face
        while moved:
            moved = False
            for i in map(row.get, order):
                m = n.copy(); m[G[f[i]]] -= f[i] >= 0; t = B[i] + c[i] + CROWD * np.maximum(0, m + 1 - MANY)[G]; k = int(np.argmin(t))
                if f[i] < 0 or t[k] < t[f[i]] - 1e-9:
                    n = m; n[G[k]] += 1
                    c += np.outer(W[i], S[k] - (S[f[i]] if f[i] >= 0 else 0)); f[i] = k; moved = True
        return {i: bodies[f[k]] for i, k in row.items()}
    def total(face):
        f = np.array([col[face[i]] for i in who]); o = np.maximum(0, np.bincount(G[f]) - MANY); return B[np.arange(len(who)), f].sum() + (W * S[np.ix_(f, f)]).sum() / 2 + CROWD * (o * (o + 1) / 2).sum()
    rng = random.Random(20261226); order = sorted(who, key=lambda i: (-say[i], i))
    best = {i: held[i] for i in who if held.get(i) in base[i]}
    for i in order:
        if i in best and any(best.get(o) == best[i] and w >= SAME for o, w in P[i].items()): del best[i]
    if '--check' not in sys.argv:
        for i in order:                                                           # nor does whoever is spoken of otherwise than they look
            if i in best and unsaid(i, best[i]) and min(unsaid(i, b) for b in base[i]) < unsaid(i, best[i]): del best[i]
    # one of the rich in clothes that are not gives them up where a rich person's body is free whose face nobody beside them has (and is not far too old)
    trade = {p['id']: p['roles'] for p in lib}; years = {p['id']: p['age'] for p in lib}
    for i in order:
        r = npcs[i].get('role'); near = [best[o] for o, w in P[i].items() if w >= SAME and o in best]
        if i in best and r in ('gilded', 'corp') and r not in trade[best[i]] and any(r in trade[b] and years[b] - float((npcs[i].get('look') or {}).get('age') or 35) <= OLDER and all(alike(b, x) < .9 for x in near) for b in base[i]): del best[i]
    if '--few' in sys.argv:
        of = {p['id']: p['people'] for p in lib}; aged = {p['id']: p['age'] for p in lib}
        theirs = lambda i: GROUP.get(ALIAS.get(a := (npcs[i].get('look') or {}).get('ancestry'), a)) in FEW and called(npcs[i])
        for i in order:                                                           # (a guard who is not of them)
            if i in best and GROUP.get(of[best[i]]) in FEW and npcs[i]['name'].split()[-1].lower() in ('guard', 'warden') and kin((npcs[i].get('look') or {}).get('ancestry'), of[best[i]]) == 0: del best[i]
        for i in order:
            if i not in best or i in beside or not theirs(i) or GROUP.get(of[best[i]]) in FEW: continue
            free = [b for b in base[i] if GROUP.get(of[b]) in FEW and aged[b] - float((npcs[i].get('look') or {}).get('age') or 35) <= 12 and unsaid(i, b) <= unsaid(i, best[i]) and not any(alike(b, best[o]) and (set(at[i]) & set(at[o]) or (i in first or o in first or o in beside) and min((abs(x - y) for x in lv[i] for y in lv[o]), default=99) <= 1) for o in P[i] if o in best)]
            if free: best[i] = min(free, key=lambda b: (base[i][b], b))
    if '--hair' in sys.argv:                                                      # whoever has no cause for the neat cut they wear, and who has one and wears a young rough one, are dealt a face again
        years_ = {p['id']: p['age'] for p in lib}
        for i in order:
            if i in best and i not in beside and (tidy[best[i]] and not cause(npcs[i]) or not tidy[best[i]] and cause(npcs[i]) and npcs[i].get('role') not in ('gilded', 'corp') and years_[best[i]] < SETTLED): del best[i]   # (the rich may wear either: they keep their own clothes)
    if '--kept' in sys.argv:
        L_ = {p['id']: p for p in lib}; few = [p['id'] for p in lib if GROUP.get(p['people']) in FEW and p['style'] != 'child' and p['id'] not in theirs_alone.values()]
        mine = [i for i in order if GROUP.get(ALIAS.get(a := (npcs[i].get('look') or {}).get('ancestry'), a)) in FEW and i not in beside]
        count = collections.Counter(one(b) for i, b in best.items()); aged = lambda i: float((npcs[i].get('look') or {}).get('age') or 35)
        # whoever is not of them gives such a face up; then the most crowded faces, whoever says least first; then who has a face of another people, whoever says most first
        for i in order:
            if i in best and best[i] in few and i not in mine and kin((npcs[i].get('look') or {}).get('ancestry'), L_[best[i]]['people']) < .5 and called(npcs[i]) is False: count[one(best[i])] -= 1; del best[i]
        held_ = {}; oldest = max(L_[b]['age'] for b in few)
        for i in reversed(mine):
            if i in best and best[i] in few and count[one(best[i])] > MANY: count[one(best[i])] -= 1; held_[i] = best.pop(i)
        for i in sorted([*held_, *(i for i in mine if i in best and best[i] not in few)], key=order.index):
            was = held_.get(i, best.get(i)); a = aged(i)
            free = [b for b in few if b in base[i] and count[one(b)] < MANY and L_[b]['age'] - a <= 12 and a - L_[b]['age'] <= (30 if L_[b]['age'] == oldest else 20) and unsaid(i, b) <= unsaid(i, was)
                    and not any(alike(b, best[o]) >= .9 and w >= SAME for o, w in P[i].items() if o in best)]
            best[i] = min(free, key=lambda b: (base[i][b] + 2 * count[one(b)] + sum(w * alike(b, best[o]) for o, w in P[i].items() if o in best) / 4, b)) if free else was; count[one(best[i])] += 1
    new = sorted((i for i in order if i not in best), key=lambda i: cause(npcs[i])) if '--hair' in sys.argv else [i for i in order if i not in best]      # (who has no cause for a neat cut chooses first)
    if '--check' in sys.argv:
        twice = len(beside) - len({one(best.get(i, i)) for i in beside})
        sys.exit(f'{len(new)} people have no face of their own in their place, {twice} companions have another\'s: run cast_faces.py' if new or twice else 0)
    again = '--again' in sys.argv or not held
    best = settle({} if again else best, order if again else new); low = total(best)
    for _ in range(1200 if again else 0):                                         # shaken loose a tenth at a time, kept when better
        f = {i: b for i, b in best.items() if rng.random() > 0.1}; o = order[:]; rng.shuffle(o); f = settle(f, o); t = total(f)
        if t < low - 1e-9: best, low = f, t

    L = {p['id']: p for p in lib}; by = collections.Counter(best.values()); n = collections.Counter()
    for x, a in enumerate(who):
        for b in who[:x]:
            if one(best[a]) == one(best[b]):
                g = 0 if set(at[a]) & set(at[b]) else min((abs(p - q) for p in lv[a] for q in lv[b]), default=99)
                n['one map' if set(at[a]) & set(at[b]) else 'a level apart' if g <= 1 else 'two or three' if g <= 3 else 'further'] += 1
                if a in first and b in first: n['both of those who say most'] += 1
                if lv[a] and lv[b] and max(min(lv[a]), min(lv[b])) <= OPENING: n['both in the opening'] += 1
    others = [sum(one(best[o]) == one(best[i]) for o in P[i]) for i in beside]
    near = sum(any(one(best[o]) == one(best[i]) and P[i][o] >= MID * MOST for o in P[i]) for i in first)
    anc = [(kin(ALIAS.get(a, a), L[best[i]]['people'])) for i in who if (a := (npcs[i].get('look') or {}).get('ancestry'))]
    age = [float((npcs[i].get('look') or {}).get('age') or 35) - L[best[i]]['age'] for i in who]
    print(f'{len(who)} people, {len(by)} bodies, {len({one(b) for b in by})} faces, the most used {max(collections.Counter(map(one, best.values())).values())} times; pairs alike: {dict(n)}; of the {PRINCIPALS} who say most, {near} have somebody alike within three levels; the {len(beside)} companions have {sum(others)} doubles, the most {max(others, default=0)}')
    print(f'of their own people {sum(k == 1 for k in anc) / len(anc):.0%}, kin {sum(k == .6 for k in anc) / len(anc):.0%}; clothes of their trade {sum(npcs[i].get("role") is None or npcs[i]["role"] in L[best[i]]["roles"] for i in who) / len(who):.0%}; '
          f'years off {sum(map(abs, age)) / len(age):.1f}, a face eight years too old or more {sum(a <= -8 for a in age)}')
    text = ('// Generated by tools/unity/people/cast_faces.py from the content. Do not edit.\nusing System.Collections.Generic;\n\nnamespace SecondFace.Core.Npc\n{\n'
            '    /// <summary>The library\'s person who stands for each named person, worked out for the whole cast at once so that two who look alike are\n    /// far from one another in the story (<see cref="RbPeople.Named"/>).</summary>\n'
            '    public static class RbCastData\n    {\n        public static readonly Dictionary<string, string> Face = new()\n        {\n'
            + ''.join(f'            ["{i}"] = "{b}",\n' for i, b in sorted({**best, **made}.items())) + '        };\n\n'
            '        /// <summary>The bodies that are one man or one woman in other clothes, by whose face they have (a body that is not here has its own).</summary>\n'
            '        public static readonly Dictionary<string, string> One = new()\n        {\n'
            + ''.join(f'            ["{b}"] = "{f}",\n' for b, f in sorted(ONE.items())) + '        };\n\n'
            '        /// <summary>Whose face a body has.</summary>\n'
            '        public static string FaceOf(string body) => body != null && One.TryGetValue(body, out var face) ? face : body;\n    }\n}\n')
    open(OUT + '.tmp', 'w', encoding='utf-8').write(text); os.replace(OUT + '.tmp', OUT)

if __name__ == '__main__': main()
