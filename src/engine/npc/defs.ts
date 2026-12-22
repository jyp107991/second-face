import type { Outfit } from '../assets/humanoid';
import type { RandomLookOptions } from '../data/appearance';
import type { OutfitRole } from '../data/outfits';
import type { MerchantDef } from '../inventory/barter';
import type { ScheduleEntry } from './schedule';
import type { WeaponDef } from '../inventory/items';
import type { AttributeId, SkillId } from '../stats/rules';
import type { Cond, Effect } from '../world/logic';

/**
 * NPC definition (content). Personality, memory, schedules and dialogue are added in M2;
 * this is the physical + combat core.
 */
/** A surgeon's table: the pieces they have to sell and fit (each once per game), and the fee their work costs. */
export interface SurgeonDef {
  stock: string[];
  /** Base fee for an operation in Tolls (plus the piece's difficulty). Default 40. */
  fee?: number;
}

/** How a companion grows with the player: where their skill points go (shares), and their perks in the order they are taken. */
export interface GrowthDef { skills: Partial<Record<SkillId, number>>; perks: string[] }

export interface NpcDef {
  id: string;
  name: string;
  /** Appearance: a generator seed plus explicit overrides. */
  look: { seed: number; frame?: 'broad' | 'narrow'; age?: number; ancestry?: string; over?: RandomLookOptions['over'] };
  /** Who they are, for generated clothing, build and grime (data/outfits.ts). Default 'settler'. */
  role?: OutfitRole;
  /** Explicit outfit; generated from the role when absent. */
  outfit?: Outfit;
  level: number;
  attrs?: Partial<Record<AttributeId, number>>;
  /** Percentage points added on top of attribute-derived skill bases. */
  skills?: Partial<Record<SkillId, number>>;
  tagged?: SkillId[];
  traits?: string[];
  perks?: Record<string, number>;
  /** Someone who can travel with the player: how they keep pace with them. */
  grows?: GrowthDef;
  inventory?: [string, number][];
  /** Item ids to equip (weapon → primary, then secondary; armour to its slot). */
  equip?: string[];
  tolls?: number;
  /** Combat side. Same team = allies. 'player' is the player's side. */
  team: string;
  hostile?: boolean;
  /** Hostile while this holds (a camp that turns on you once a flag is set). */
  hostileIf?: Cond;
  /** When they beat the player in a fight, these effects apply and the game goes on, the player left hurt (losing forward:
   *  a fight the story survives, never a return to the title). Without it a lost fight ends the game. */
  beaten?: Effect[];
  /** Fights on your side in encounters on their map while this holds (a town's militia on the day). */
  ally?: Cond;
  /** Has a name and yet turns out like rank and file for a player who gives the orders in their faction (a rank's command flag):
   *  somebody the story can do without (Unity runtime). */
  musters?: boolean;
  /** The implants in them (catalogue ids), whole; they fight with what those do (Unity). A list, not a look. */
  chrome?: string[];
  /** The Drift they live with, where it is more than their implants weigh. */
  drift?: number;
  /** 0..100 */
  courage?: number;
  /** Fights to the end: never gives up, never runs, hears no parley (somebody whose end the story tells as a death). */
  noQuarter?: boolean;
  /** Creature attack when unarmed. */
  natural?: WeaponDef;
  /** Leader of their team (morale hit when they fall). */
  leader?: boolean;
  /** Dialogue tree id (talk on tap when not hostile). */
  dialogue?: string;
  /** Faction id for reputation effects. */
  faction?: string;
  /** Sells and buys (opens the barter screen from dialogue or directly). */
  merchant?: MerchantDef;
  /** Fits, repairs and removes chrome (the surgery screen, from dialogue). */
  surgeon?: SurgeonDef;
  /** Daily routine (spots on the map they are placed on). */
  schedule?: ScheduleEntry[];
  /** Background person: not noted in the notebook, no sketch, generated rather than written. */
  minor?: boolean;
  /** Lines muttered when the player is near. */
  barks?: string[];
  /** Settlement whose standing sets their prices (defaults to the map's settlement). */
  settlement?: string;
}

/** Placement of an NPC on a map. */
export interface NpcPlacement {
  def: string;
  x: number;
  y: number;
  facing?: number;
  /** Instance id (defaults to def id; must be unique on the map). */
  id?: string;
  /** Present only while this holds (a prisoner until freed, visitors on a certain day). */
  if?: Cond;
  /** Conversation for this placement (the same person says different things in a different place). */
  dialogue?: string;
  /** Routine for this placement (empty = stays put; overrides the def's). */
  schedule?: ScheduleEntry[];
}
