import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { FACTIONS } from '../src/content/factions/index';
import { PERKS } from '../src/content/rules/perks';
import { TRAITS } from '../src/content/rules/traits';

// docs/TERMS.md: menus, item categories and rules speak the genre's standard words, one word for one thing (the owner, 2026-12-28).
const ui = new Map(
  readFileSync('unity/Assets/SecondFace/UI/Strings/ui.tsv', 'utf8').split('\n').filter((l) => l.includes('\t') && !l.startsWith('#')).map((l) => l.split('\t') as [string, string]),
);
const rules = readFileSync('unity/Assets/SecondFace/Core/Stats/Rules.cs', 'utf8');
// (what the people on the road say is theirs)
const spoken = (key: string) => key.startsWith('debt.');
const terms: [string, string][] = [
  ...[...ui].filter(([k]) => !spoken(k)),
  ...Object.values(PERKS).flatMap((p) => [[`perk ${p.id}`, p.name], [`perk ${p.id}`, p.desc]] as [string, string][]),
  ...Object.values(TRAITS).flatMap((t) => [[`trait ${t.id}`, t.name], [`trait ${t.id}`, t.desc]] as [string, string][]),
  ...Object.values(FACTIONS).flatMap((f) => (f.ranks ?? []).flatMap((r) => [[`rank ${f.id}.${r.id}`, r.gives ?? ''], [`rank ${f.id}.${r.id}`, r.how ?? '']] as [string, string][])),
  ...[...rules.matchAll(/(?:Name|Desc) = "([^"]*)"/g)].map((m) => ['Rules.cs', m[1]!] as [string, string]),
];

describe('the words of the menus, the items and the rules', () => {
  it('are the standard ones (docs/TERMS.md)', () => {
    const never = /\b(chrome|notebook|tagged|brawn|senses|grit|presence|wits|reflex|fortune|slung|health back|threshold|parley|patch up|arc weapons?|laden|your pack|leads)\b|—/i;
    expect(terms.length).toBeGreaterThan(1400);
    expect(terms.filter(([, t]) => never.test(t)).map(([k, t]) => `${k}: ${t}`)).toEqual([]);
  });

  it('call an attribute the same on every page', () => {
    for (const [, id, name] of rules.matchAll(/\["(\w+)"\] = new AttributeInfo \{ Name = "(\w+)"/g)) expect(ui.get(`attr.${id}`), id).toBe(name);
    for (const [, id, name] of rules.matchAll(/\["(\w+)"\] = new SkillInfo \{ Name = "([^"]+)"/g)) expect(ui.get(`skill.${id}`), id).toBe(name);
  });

  it('give every item category a tab and a name', () => {
    const pack = readFileSync('unity/Assets/SecondFace/Core/Inventory/Pack.cs', 'utf8');
    const filters = [.../Filters = \{([^}]*)\}/.exec(pack)![1]!.matchAll(/"(\w+)"/g)].map((m) => m[1]);
    expect(filters.map((f) => ui.get(`pack.filter.${f}`))).toEqual(['All', 'Weapons', 'Apparel', 'Consumables', 'Ammo', 'Materials', 'Documents', 'Quest Items', 'Misc']);
    for (const c of ['weapon', 'armor', 'ammo', 'consumable', 'tool', 'implant', 'junk', 'note', 'key', 'misc']) expect(ui.get(`cat.${c}`), c).toBeTruthy();
  });
});
