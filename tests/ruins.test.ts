import { describe, expect, it } from 'vitest';
import { RUINS } from '../src/content/ruins';

describe('the ruins by the roads', () => {
  it('nobody is put on a heap of rubble, and none lies in a doorway', () => {
    const bad: string[] = [];
    for (const [id, m] of Object.entries(RUINS.maps)) {
      const heaps = new Set((m.props ?? []).filter((p) => p.kind === 'debris').map((p) => `${p.x},${p.y}`));
      for (const [s, q] of Object.entries(m.spots ?? {})) if (heaps.has(`${q.x},${q.y}`)) bad.push(`${id}: ${s}`);
      // a doorway: floor with a wall either side
      m.layout.forEach((row, y) => [...row].forEach((c, x) => {
        if (c === 'W' || !heaps.has(`${x},${y}`)) return;
        const wall = (a: number, b: number): boolean => m.layout[y + b]?.[x + a] === 'W';
        if ((wall(1, 0) && wall(-1, 0)) || (wall(0, 1) && wall(0, -1))) bad.push(`${id}: a doorway at ${x},${y}`);
      }));
    }
    expect(bad).toEqual([]);
  });
});
