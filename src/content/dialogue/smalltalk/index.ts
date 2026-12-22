import type { DialogueDef } from '../../../engine/dialogue/dialogue';
import { NINEBRIDGE, OPENFIELD, SUMP } from './glass';
import { KNOCK } from './knock';
import { MARKET, PRECINCT, SINK } from './meridian';
import { LANTERN, NINE, ROOFTOP, STACKS } from './meridian_ii';
import { OVERPASS, ORCHARD, SALTPAN, TOLLHOUSE, WHEEL, WINDPUMPS } from './sallow';
import { BRIDGEWARD, CROWN, RING, SPIRE, SPIRE_TOP } from './meridian_iii';
import { FOURWAYS, HALT_E, HALT_W, YARD } from './corridor';
import { RIGS, STILTS } from './shore';
import { DOCKS } from './docks';
import { PIT, SKIRTS } from './skirts';
import { BOARD, CLINIC, TERRACE, WORKS } from './halcyon';
import { LANDING, SAWTOWN } from './wet';
import { SPINDLE } from './ashlands';
import { SHALE } from './shale';

/** What the ordinary people of each place say, a conversation each (see lib.ts). */
export const SMALLTALK_DIALOGUES: DialogueDef[] = [
  ...KNOCK, ...SHALE, ...OVERPASS, ...TOLLHOUSE, ...WINDPUMPS, ...SALTPAN, ...ORCHARD, ...WHEEL,
  ...NINEBRIDGE, ...OPENFIELD, ...SUMP,
  ...PRECINCT, ...MARKET, ...SINK, ...LANTERN, ...STACKS, ...NINE, ...ROOFTOP,
  ...BRIDGEWARD, ...CROWN, ...SPIRE, ...SPIRE_TOP, ...RING,
  ...FOURWAYS, ...HALT_W, ...HALT_E, ...YARD,
  ...STILTS, ...RIGS,
  ...DOCKS,
  ...SKIRTS, ...PIT,
  ...TERRACE, ...CLINIC, ...BOARD, ...WORKS,
  ...SAWTOWN, ...LANDING,
  ...SPINDLE,
];
