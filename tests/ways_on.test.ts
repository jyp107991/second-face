import { describe, expect, it } from 'vitest';
import { DIALOGUES, QUESTS } from '../src/content';
import { newGameState } from '../src/engine/core/state';
import { DialogueRunner } from '../src/engine/dialogue/dialogue';
import { addItem, countItem, makeItem } from '../src/engine/inventory/inventory';
import { QuestEngine } from '../src/engine/quest/quest';

/**
 * A second way. Where one end of a side quest was the only one most players would come to, because the others were not
 * told of, asked for a skill nobody has yet, or closed for good on a first try: what now leads on, each walked once.
 */
type G = ReturnType<typeof newGameState>;
const fresh = () => { const g = newGameState('c9', 0, 0), q = new QuestEngine(QUESTS, g); g.minutes = 10 * 60; return { g, q }; };
const skills = (g: G, s: Record<string, number>) => Object.assign(g.pc.sheet.skillBought, s);
const count = (g: G, item: string) => countItem(g.pc.inventory, item);
const give = (g: G, item: string, n = 1) => { addItem(g.pc.inventory, makeItem(item, n)); };
const view = (id: string, g: G, q: QuestEngine) => new DialogueRunner(DIALOGUES[id], g, q).view()!;
const dc = (o: { checkLabel: string }) => Number(/\d+/.exec(o.checkLabel)![0]);
const ids = (id: string, g: G, q: QuestEngine) => view(id, g, q).options.filter((o) => !o.locked).map((o) => o.id);
/** Say these answers, by id, one after the other. */
function say(tree: string, g: G, q: QuestEngine, ...picks: string[]): void {
  const r = new DialogueRunner(DIALOGUES[tree], g, q);
  for (const p of picks) {
    const v = r.view(); q.update();
    if (!v?.options.some((o) => o.id === p && !o.locked)) throw new Error(`${tree}: "${p}" is not open; [${v?.options.map((o) => o.id + (o.locked ? ' (locked)' : '')).join(', ')}]`);
    r.choose(p);
  }
  r.view(); q.update();
}

describe('a second way', () => {
  it('the courier\'s packet is still to be had once the toll is paid, and not twice', () => {
    const { g, q } = fresh(); g.flags.th_passed = true; g.flags.th_clerk_met = true;
    say('d_th_clerk', g, q, 'clerk.contract.again', 'clerk.contract.yes.passed');
    expect(count(g, 'k_packet')).toBe(1); expect(count(g, 'k_pass_stamped')).toBe(0); expect(g.flags.th_contract).toBe(true);
    expect(ids('d_th_clerk', g, q)).not.toContain('clerk.take.passed');
  });

  it('a door that would not open for a word opens for its price', () => {
    const { g, q } = fresh(); skills(g, { speech: 0 }); g.pc.inventory.tolls = 45;
    expect(ids('d_nb_office_door', g, q)).not.toContain('office.pay');
    say('d_nb_office_door', g, q, 'office.talk'); expect(g.flags.nb_office_ok).toBeFalsy();
    say('d_nb_office_door', g, q, 'office.pay'); expect(g.flags.nb_office_ok).toBe(true); expect(g.pc.inventory.tolls).toBe(5);
  });

  it('the crank at Kelso gives a little every time, and there is powder for whoever will not wait', () => {
    for (const powder of [false, true]) {
      const { g, q } = fresh(); g.flags.an_apron_ok = true; skills(g, { mechanics: 0 });
      const before = view('d_an_hall_door', g, q).options.find((o) => o.id === 'door.crank')!;
      say('d_an_hall_door', g, q, 'door.crank'); expect(g.flags.an_hall_open).toBeFalsy(); expect(g.flags.an_crank_moved).toBe(true);
      const after = view('d_an_hall_door', g, q).options.find((o) => o.id === 'door.crank')!;
      expect(dc(after)).toBe(dc(before) - 10);
      if (!powder) continue;
      expect(view('d_an_hall_door', g, q).options.find((o) => o.id === 'door.powder')?.locked).toBeTruthy();
      give(g, 'j_powder', 2); say('d_an_hall_door', g, q, 'door.powder');
      expect(g.flags.an_hall_open).toBe(true); expect(g.flags.an_kelso_alert).toBe(true); expect(count(g, 'j_powder')).toBe(0);
    }
  });

  it('a signed contract is not the last word on Dorcas', () => {
    const { g, q } = fresh(); g.flags.rc_engine = 'contract'; g.flags.rc_concern_paths = true;
    expect(ids('d_rc_dorcas', g, q)).not.toContain('dorcas.swap');
    give(g, 'k_an_board'); say('d_rc_dorcas', g, q, 'dorcas.swap', 'dorcas.swap.yes');
    expect(g.flags.rc_engine).toBe('ashlands'); expect(g.flags.rc_concern_paths).toBeFalsy(); expect(g.flags.an_board).toBe('ida');
    expect(count(g, 'k_an_board')).toBe(0); expect(g.world.quests.q_an_board?.status).toBe('done');
  });

  it('the changer\'s cut is offered to those who know whose money it is', () => {
    const { g, q } = fresh(); g.world.knowledge.hs_par = true; g.flags.hs_vulpe_met = true;
    expect(ids('d_hs_vulpe', g, q)).not.toContain('vulpe.cut');
    g.world.knowledge.hs_ama_story = true; expect(ids('d_hs_vulpe', g, q)).toEqual(expect.arrayContaining(['vulpe.cut', 'vulpe.threat']));
    // (his own rate book says as much as he does)
    delete g.world.knowledge.hs_par; give(g, 'k_hs_ratebook'); expect(ids('d_hs_vulpe', g, q)).toContain('vulpe.cut');
  });

  it('what is only done by night is shown by day, and says so', () => {
    const { g, q } = fresh();
    for (const [tree, id] of [['d_rd_truck', 'truck.mech'], ['d_rd_truck', 'truck.locks'], ['d_rd_cage', 'cage.pick']]) {
      const o = view(tree, g, q).options.find((x) => x.id === id);
      expect(o?.locked, id).toBeTruthy(); expect(o!.text).toMatch(/night|dark/);
    }
  });

  it('a letter in the city\'s hand can be laid on the city\'s own desk, and is talked over at the fire', () => {
    const { g, q } = fresh(); g.flags.nine_met = true; g.world.knowledge.ilya_letter_seen = true;
    expect(ids('d_md_nine', g, q)).not.toContain('nine.strand');
    g.world.party.push('npc_sh_17');
    say('d_md_nine', g, q, 'nine.strand', 'nine.strand.out'); expect(g.flags.ilya_letter_read).toBe(true);
    g.flags.at_camp = true;
    say('d_sh_ilya', g, q, 'ilya.c.s3desk', 'ilya.s3.now', 'ilya.s3.with'); expect(g.flags.ilya_vasha_intent).toBe('why');
    expect(ids('d_sh_ilya', g, q)).not.toContain('ilya.c.s3desk');
  });

  it('a reel come by some other way still begins its quest', () => {
    const { g, q } = fresh(); view('d_lr_reverie', g, q); q.update();
    expect(g.world.quests.q_lr_reverie?.status).toBe('active');
  });
});
