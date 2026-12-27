import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';

const root = resolve(__dirname, '..');
const of = (path: string) => createHash('sha256').update(readFileSync(resolve(root, path))).digest('hex').slice(0, 16);

describe("the notebook's map", () => {
  it('is drawn from the world as it is (tools/unity/map_sheet.py after tools/unity/world.py)', () => {
    const drawn = JSON.parse(readFileSync(resolve(root, 'tools/unity/map_sheet.json'), 'utf8')) as { sheet: string; drawn_from: Record<string, string> };
    expect(of('unity/Assets/SecondFace/UI/Map/world.jpg')).toBe(drawn.sheet);
    for (const [file, hash] of Object.entries(drawn.drawn_from)) expect(of(`unity/Assets/StreamingAssets/world/${file}`), file).toBe(hash);
  });
});
