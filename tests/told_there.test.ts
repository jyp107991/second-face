// A page that says somebody is there is only read while they are. The game does not draw a sleeper, nor who is away (Core/Npc/Routine.cs `Hidden`), so a desk
// whose clerk "has not looked up" lied from nine at night until seven, and a man told of in a cell stood at home on another map (2026-12-28, V176). Each page
// below tells of somebody by the words given; at every hour of the day its opening may hold those words only while that person is about.
import { describe, expect, it } from 'vitest';
import { DIALOGUES, MAPS, NPCS } from '../src/content';
import { newGameState } from '../src/engine/core/state';
import { test as cond, type Cond } from '../src/engine/world/logic';

/** The place, the thing, who is told of (any one of them will do), the words that say so, and what must have happened first. */
const TOLD: [map: string, thing: string, who: string[], words: RegExp, after?: Record<string, string | boolean>][] = [
  ['tollhouse', 'ledger_desk', ['npc_th_02'], /yard from the clerk/],
  ['tollhouse', 'gate_term', ['npc_th_02'], /clerk is a yard away/],
  ['sump', 'sp_runner_ledger', ['npc_sp_03'], /three feet from it/],
  ['ninebridge', 'nb_ledgers', ['npc_nb_06'], /under the clerk's hands/],
  ['ninebridge', 'nb_ledgers', ['npc_nb_12'], /under the new clerk's hands/, { nb_rook_reported: true }],
  ['md_spire', 'ar_acquisitions', ['npc_ar_03'], /stands between it and you/, { a3_open: true, prec_register: 'catalogued' }],
  ['md_spire', 'ar_stair', ['npc_ar_05'], /big man with lamp-black/],
  ['md_spire', 'ar_stair_lens', ['npc_ar_05'], /big man with lamp-black/],
  ['md_spire', 'ar_lift', ['npc_ar_05'], /big man with lamp-black/],
  ['md_sink', 'sk_dial', ['npc_sk_03'], /Dagny Roos, at the panel/],
  ['md_sink', 'sk_dial', ['npc_sk_w1', 'npc_sk_w2'], /wardens on the walk/],
  ['rc_fourways', 'rc_fw_window', ['npc_rc_06'], /behind it a young woman/],
  ['rc_fourways', 'rc_fw_register', ['npc_rc_05'], /under Halina's hand/],
  ['rc_fourways', 'rc_fw_watch', ['npc_rc_03'], /Abe Mutasa stands inside/, { rc_abe_sentenced: true }],
  ['hc_terrace', 'hc_registry', ['npc_hc_c1'], /a clerk behind it/],
  ['overpass', 'water_tank', ['npc_rd_g1'], /A Dog with a revolver goes round it/],
  ['nw_landing', 'nw_ll_body', ['npc_sq_03'], /young woman stands over it/],
  ['ds_stilts', 'ds_dive_stage', ['npc_ds_03'], /Yewande at the pump/],
  ['ds_stilts', 'ds_sow', ['npc_ds_03'], /Yewande at the pump/],
  ['ds_stilts', 'ds_dive_stage', ['npc_ds_15'], /Ade Bankole at the pump/, { ds_coker_off: true }],
  ['md_docks', 'dk_crane1', ['npc_dk_07'], /Kobby Ofori at the drum/],
  ['md_docks', 'dk_bond_desk', ['npc_dk_05'], /Roux behind it/],
  ['md_docks', 'dk_bond_desk', ['npc_dk_c2'], /his guard in front of it/],
  ['md_docks', 'dk_crane6', ['npc_dk_g2'], /guard on the quay/],
];

/** The same for people's own talks that tell of a third: the place, the talk, who is told of (a person, or a crowd by its talk), the words, what must have happened. */
const TALKS: [map: string, talk: string, who: string[], words: RegExp, after?: Record<string, string | boolean>, quest?: string][] = [
  ['hs_skirts', 'd_hs_mercy', ['npc_sq_10'], /neat grey woman with her sleeves/, { an_keep: 'bill', hs_mercy_met: true }],
  ['hs_skirts', 'd_hs_mercy', ['npc_sq_10'], /neat grey woman with her sleeves/, { an_keep: 'walk', hs_mercy_met: true }],
  ['tollhouse', 'd_sq_iskra', ['npc_th_g1', 'npc_th_g2'], /two guards in the guild's red scarf/],
  ['md_docks', 'd_dk_espe', ['npc_dk_09'], /At the back of the box a girl/],
  ['md_spire', 'd_a3_keziah', ['d_x_vigil'], /four more behind her/, { a3_summoned: true, a3_ally_choir: true }],
  ['md_market', 'd_mk_vell', ['d_x_queue'], /the queue behind him/, {}, 'q_md_riot'],
  ['md_market', 'd_mk_vell', ['npc_md_g6', 'd_x_guard'], /Two wardens over there counting us/, {}, 'q_md_riot'],
];

describe('the pages that tell of people', () => {
  it('say somebody is there only while they are', () => {
    const wrong: string[] = [];
    for (const [map, thing, who, words, after] of TOLD) {
      const m = MAPS[map], t = m?.talk?.[thing], d = t && DIALOGUES[t.dialogue];
      expect(d, `${map}/${thing}`).toBeTruthy();
      let told = 0;
      for (let h = 0; h < 24; h++) {
        const g = newGameState(map, 0, 0);
        g.minutes = h * 60 + 30;
        Object.assign(g.flags, after ?? {});
        const start = typeof d!.start === 'string' ? d!.start : (d!.start as { if?: Cond; node: string }[]).find((s) => cond(s.if, g))!.node;
        const text = d!.nodes[start].text;
        const said = typeof text === 'string' ? text : (text as { if?: Cond; text: string }[]).find((v) => cond(v.if, g))!.text;
        if (!words.test(said)) continue;
        told++;
        const there = (m.npcs ?? []).filter((p) => who.includes(p.def) && cond(p.if, g)).some((p) => {
          const now = (p.schedule ?? NPCS[p.def].schedule ?? []).find((e) => (e.from <= e.to ? h >= e.from && h < e.to : h >= e.from || h < e.to));
          return !now || (now.activity !== 'sleep' && now.activity !== 'away');
        });
        if (!there) wrong.push(`${map}/${thing} at ${h}: ${who.join(' or ')}`);
      }
      expect(told, `${map}/${thing} never says ${words}`).toBeGreaterThan(0);
    }
    expect(wrong).toEqual([]);
  });

  it('and so do the talks that tell of a third', () => {
    const wrong: string[] = [];
    for (const [map, talk, who, words, after, quest] of TALKS) {
      const m = MAPS[map], d = DIALOGUES[talk], g = newGameState(map, 0, 0);
      Object.assign(g.flags, after ?? {});
      if (quest) g.world.quests[quest] = { status: 'active', stage: 'x', done: [] } as never;
      const said = [...Object.values(d.nodes)].flatMap((n) => (typeof n.text === 'string' ? [n.text] : (n.text as { if?: Cond; text: string }[]).filter((v) => cond(v.if, g)).slice(0, 1).map((v) => v.text)));
      expect(said.some((t) => words.test(t)), `${map}/${talk} never says ${words}`).toBe(true);
      const there = (m.npcs ?? []).some((p) => who.includes(p.def) && cond(p.if, g)) || (m.extras ?? []).some((e) => !!e.talk && who.includes(e.talk) && cond(e.if, g));
      if (!there) wrong.push(`${map}/${talk}: ${who.join(' or ')}`);
    }
    expect(wrong).toEqual([]);
  });

  it('and nobody is told of at the back of the cookshop once she is gone', () => {
    for (const v of ['returned', 'shore', 'choir']) {
      const g = newGameState('md_docks', 0, 0);
      g.flags.dk_girl = v;
      const said = (DIALOGUES.d_dk_espe.nodes.intro.text as { if?: Cond; text: string }[]).find((t) => cond(t.if, g))!.text;
      expect(said).not.toMatch(/girl/);
      expect((MAPS.md_docks.npcs ?? []).some((p) => p.def === 'npc_dk_09' && cond(p.if, g))).toBe(false);
    }
  });
});
