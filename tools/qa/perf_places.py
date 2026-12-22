#!/usr/bin/env python3
"""What the places cost to draw, for docs/PERF.md: reads the table PlacesPlayTests writes (test-results/places.csv) and prints it as
Markdown, one row a place, its dearest view of each kind. Run: python3 tools/qa/perf_places.py <places.csv> [<places_ruins.csv>]"""
import csv, statistics, sys

BUDGET = {'draws': 150, 'triangles': 1_000_000, 'seen_lights': 4}


def main(paths):
    rows = [r for p in paths for r in csv.DictReader(open(p, newline=''))]
    if not rows:
        sys.exit('no rows')
    n = lambda r, k: float(r[k] or 0)
    places = {}
    for r in rows:
        places.setdefault(r['place'], []).append(r)
    print(f"{len(rows)} views of {len(places)} places. Middle and dearest view: "
          + '; '.join(f"{k} {statistics.median(n(r, k) for r in rows):,.0f} and {max(n(r, k) for r in rows):,.0f}" for k in ('draws', 'setpass', 'triangles')) + '.')
    print(f"Views over the budget: draws {sum(n(r, 'draws') > BUDGET['draws'] for r in rows)}, lights {sum(n(r, 'seen_lights') > BUDGET['seen_lights'] for r in rows)}.\n")
    print('| place | draws, dearest view | triangles | lights | file, MB | ways ready, s |\n|---|---|---|---|---|---|')
    for p, rs in sorted(places.items(), key=lambda kv: -max(n(r, 'draws') for r in kv[1])):
        d = max(rs, key=lambda r: n(r, 'draws'))
        print(f"| {p} | {n(d, 'draws'):.0f} ({d['view']}, {d['hour']}) | {max(n(r, 'triangles') for r in rs):,.0f} | {max(n(r, 'seen_lights') for r in rs):.0f} | {n(d, 'prefab_mb'):.1f} | {n(d, 'nav_s'):.1f} |")


if __name__ == '__main__':
    main(sys.argv[1:] or sys.exit(__doc__))
