import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS } from '../src/content';

/* eslint-disable @typescript-eslint/no-explicit-any */

/**
 * A door one is told is locked is a door. A place opens some talks at a door that is got through by its lock or by force; where
 * the map had only the opening, the player stood before an open gap and read of the steel door in it (2026-12-28, V169).
 */
const flat = (options: any[]): any[] => options.flatMap((o) => [o, ...(o.options ? flat(o.options) : [])]);

/** The flag that both the lock picked and the door forced set, in one talk. */
function opened(tree: any): string | undefined {
  const all = Object.values(tree.nodes as Record<string, any>).flatMap((n) => flat(n.options ?? []));
  const sets = (o: any) => (o.effects ?? []).map((e: any) => e.set).filter(Boolean) as string[];
  const picked = all.filter((o) => o.check?.skill === 'security').flatMap(sets);
  const forced = all.filter((o) => o.check?.attr === 'brawn').flatMap(sets);
  return picked.find((f) => forced.includes(f));
}

describe('a door of the map\'s own', () => {
  it('stands where a place speaks of one picked or forced', () => {
    const none: string[] = [];
    let looked = 0;
    for (const m of Object.values(MAPS) as any[]) {
      for (const t of m.triggers ?? []) {
        for (const e of t.effects ?? []) {
          if (e.event !== 'dialogue') continue;
          const flag = opened((DIALOGUES as any)[e.data.tree]);
          if (!flag) continue;
          looked++;
          const near = (p: any) => Math.abs(p.x - t.x) <= 3 + (t.w ?? 1) && Math.abs(p.y - t.y) <= 3 + (t.h ?? 1);
          const door = (m.doors ?? []).some((d: any) => near(d) && m.talk[d.id].dialogue === e.data.tree && JSON.stringify(d.shut).includes(flag));
          const vault = (m.props ?? []).some((p: any) => p.kind === 'vault_door' && near(p));
          if (!door && !vault) none.push(`${m.id} ${t.id}`);
        }
      }
    }
    expect(none).toEqual([]);
    expect(looked).toBeGreaterThan(0);
  });

  it('closes the one way through its wall', () => {
    for (const m of Object.values(MAPS) as any[]) {
      for (const d of m.doors ?? []) {
        const wall = (x: number, y: number) => !!m.legend[m.layout[y]?.[x]]?.wall;
        const along = d.rot % 2 === 0;
        expect(wall(d.x, d.y), `${m.id} ${d.id}`).toBe(false);
        expect(along ? wall(d.x - 1, d.y) && wall(d.x + 1, d.y) : wall(d.x, d.y - 1) && wall(d.x, d.y + 1), `${m.id} ${d.id}`).toBe(true);
        // from in front of it nobody walks round to the other side but over the map's own doors
        const shut = new Set((m.doors as any[]).map((o) => `${o.x},${o.y}`));
        const [fx, fy] = [[0, 1], [1, 0], [0, -1], [-1, 0]][d.rot % 4];
        const seen = new Set<string>([`${d.x + fx},${d.y + fy}`]); const next = [[d.x + fx, d.y + fy]];
        while (next.length) {
          const [x, y] = next.pop()!;
          for (const [i, j] of [[x + 1, y], [x - 1, y], [x, y + 1], [x, y - 1]]) {
            const k = `${i},${j}`;
            if (seen.has(k) || shut.has(k) || !m.layout[j]?.[i] || wall(i, j)) continue;
            seen.add(k); next.push([i, j]);
          }
        }
        expect(seen.has(`${d.x - fx},${d.y - fy}`), `${m.id} ${d.id}: a way round it`).toBe(false);
      }
    }
  });
});
