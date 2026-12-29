// The painted hair of every head is lit as hair (V222, 2026-12-29: 91 new heads went into the game without the switch and showed as smooth black caps; the workshop's
// pictures could not tell). Every head material of a Rocketbox body has _PaintedHair on and its own mask from Game/Resources/Ageing: tools/unity/people/hair/switches.py.
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

const at = (p: string) => new URL('../unity/Assets/SecondFace/' + p, import.meta.url);
const people = 'People/Rocketbox/';
const bodies = readdirSync(at(people), { withFileTypes: true }).filter((d) => d.isDirectory() && existsSync(at(`Game/Resources/Ageing/${d.name}.png.meta`))).map((d) => d.name);

describe('hair painted on a head is lit as hair', () => {
  it('there are heads to look at', () => expect(bodies.length).toBeGreaterThan(80));
  it('on every one', () => {
    const wrong: string[] = [];
    for (const id of bodies)
      for (const f of readdirSync(at(people + id)).filter((n) => n.endsWith('_head.mat'))) {
        const mat = readFileSync(at(`${people}${id}/${f}`), 'utf8');
        const mask = /^guid: (\w{32})/m.exec(readFileSync(at(`Game/Resources/Ageing/${id}.png.meta`), 'utf8'))![1];
        if (!/- _PaintedHair: 1\b/.test(mat)) wrong.push(`${id}/${f}: _PaintedHair is off`);
        if (/- _DyeMask:\s+m_Texture: \{fileID: \d+(?:, guid: (\w{32}))?/.exec(mat)?.[1] !== mask) wrong.push(`${id}/${f}: not its own mask`);
      }
    expect(wrong).toEqual([]);
  });
});
