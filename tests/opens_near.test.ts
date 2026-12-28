import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS } from '../src/content';

/* eslint-disable @typescript-eslint/no-explicit-any */

/**
 * Who speaks first when a place opens a talk is in the picture. The game takes the speaker into the view, and has the two turn
 * to each other, when they stand within 12 metres of the player (Walkabout.OpenTree; the farthest the talk's camera holds two
 * people). At the city's gate the sergeant's post lay 13 metres from where her talk opens, so she was never seen while she spoke
 * (2026-12-28, V155).
 */
const REACH = 12;
const CELL = 2;
/** A place's talk that opens over a whole square is not opened at a post: whoever speaks comes to it, or it is told. */
const WHOLE_SQUARE = 100;

describe('a talk a place opens', () => {
  it('is opened within reach of whoever speaks first', () => {
    const far: string[] = [];
    let looked = 0;
    for (const m of Object.values(MAPS) as any[]) {
      for (const t of m.triggers ?? []) {
        if (t.w * t.h > WHOLE_SQUARE) continue;
        for (const e of t.effects ?? []) {
          if (e.event !== 'dialogue') continue;
          const d = (DIALOGUES as any)[e.data.tree];
          const starts = Array.isArray(d.start) ? d.start.map((s: any) => s.node) : [d.start];
          for (const who of new Set<string>(starts.map((n: string) => d.nodes[n].speaker ?? d.owner))) {
            const posts: { x: number; y: number }[] = [];
            for (const n of (m.npcs ?? []).filter((x: any) => x.def === who)) {
              const day = (n.schedule ?? (NPCS as any)[who]?.schedule ?? []).filter((q: any) => q.activity !== 'sleep' && q.activity !== 'away' && m.spots?.[q.spot]);
              if (day.length) posts.push(...day.map((q: any) => m.spots[q.spot]));
              else posts.push({ x: n.x, y: n.y });
            }
            if (!posts.length) continue; // the narrator, or somebody who is not of this place
            looked++;
            const off = (p: { x: number; y: number }) => Math.max(...[t.x, t.x + t.w - 1].flatMap((x) => [t.y, t.y + t.h - 1].map((y) => Math.hypot(x - p.x, y - p.y)))) * CELL;
            const least = Math.min(...posts.map(off));
            if (least > REACH) far.push(`${m.id}.${t.id}: ${who} stands up to ${least.toFixed(1)} m from where ${d.id} opens`);
          }
        }
      }
    }
    expect(looked).toBeGreaterThan(8);
    expect(far).toEqual([]);
  });
});
