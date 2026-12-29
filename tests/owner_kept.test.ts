// What the owner keeps is in the game (CLAUDE.md 2, 2026-12-29: eleven faces kept on 2026-11-02 were never put in, and nothing said so). Every face on
// tools/unity/people/data/owner_kept.json has its finished files as they were kept, a body of its own in the Unity project with its textures, a row in the people's
// table, and somebody of the cast who wears it.
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const at = (p: string) => new URL('../' + p, import.meta.url);
const text = (p: string) => readFileSync(at(p), 'utf8');
type Kept = { id: string; sex: string; files: Record<string, string> };
type Own = { id: string; kept: string | null; sex: string; whose: string | null; hair?: string };
const kept: Kept[] = JSON.parse(text('tools/unity/people/data/owner_kept.json')).kept;
const own: Own[] = JSON.parse(text('tools/unity/people/data/principals.json')).principals;
const cast = [...text('unity/Assets/SecondFace/Core/Npc/RbCastData.cs').matchAll(/\["(npc_\w+)"\] = "(\w+)"/g)].map((m) => ({ who: m[1], body: m[2] }));
const table = text('unity/Assets/SecondFace/Core/Npc/RbPeopleData.cs');

describe('the faces the owner kept', () => {
  it('are at least the eleven of 2026-11-02', () => expect(kept.length).toBeGreaterThanOrEqual(11));
  for (const k of kept)
    it(`${k.id} is in the game`, () => {
      for (const [f, sum] of Object.entries(k.files)) {
        const p = `tools/unity/people/data/kept/${k.id}/${f}`;
        expect(existsSync(at(p)), p).toBe(true);
        expect(createHash('sha256').update(readFileSync(at(p))).digest('hex').slice(0, 16), p).toBe(sum);
      }
      const row = own.find((o) => o.kept === k.id);
      expect(row, 'a row in principals.json').toBeDefined();
      expect(row!.sex).toBe(k.sex);
      const dir = `unity/Assets/SecondFace/People/Rocketbox/${row!.id}/`;
      expect(existsSync(at(dir + row!.id + '.fbx')), dir).toBe(true);
      const files = readdirSync(at(dir));
      for (const part of ['_body_color.jpg', '_head_color.jpg', '_head_normal.jpg']) expect(files.some((f) => f.endsWith(part)), dir + '*' + part).toBe(true);
      // the hair is a library head's own photographed hair (tools/unity/people/hair/borrow.py; the row says whose), or hair grown for this head: one of the two, never what is left of the other
      const grown = files.some((f) => f.endsWith('_hair_color.png'));
      expect(grown, `${dir}: hair borrowed from ${row!.hair ?? 'nobody'}, grown hair ${grown ? 'there' : 'missing'}`).toBe(!row!.hair);
      if (row!.hair) expect(text('tools/unity/people/hair/borrowed.txt'), 'borrowed.txt').toMatch(new RegExp(`^${row!.id} ${row!.id} ${row!.hair}\\b`, 'm'));
      expect(files.filter((f) => f.endsWith('_head_color.jpg')).length, dir + ' one head').toBe(1);
      expect(table).toContain(`"${row!.id}"`);
      const by = cast.filter((c) => c.body === row!.id).map((c) => c.who);
      expect(by.length, 'somebody of the cast').toBeGreaterThan(0);
      if (row!.whose) expect(by).toEqual([row!.whose]);
      else expect(by.length).toBeLessThanOrEqual(5);
    });
});
