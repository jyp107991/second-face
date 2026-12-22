import { describe, expect, it } from 'vitest';
import { CONCLUSIONS, DIALOGUES, ITEMS, LEADS, LETTERS, MAPS, QUESTS, ROAD_ENCOUNTERS, SETTLEMENTS, WORLD_EVENTS, WORLD_MAP } from '../src/content';
import { compassFaults, compassPlaces, validateCompass } from '../src/engine/data/compass';

const spots = compassPlaces(WORLD_MAP);
const at = (...ids: string[]) => ids.map((i) => spots.find((s) => s.id === i)!);

describe('directions agree with the map', () => {
  it('nothing in the content sends the player the wrong way', () => {
    expect(validateCompass(WORLD_MAP, { maps: MAPS, dialogues: DIALOGUES, read: { quests: QUESTS, leads: LEADS, conclusions: CONCLUSIONS, letters: LETTERS, items: ITEMS, events: WORLD_EVENTS, roads: ROAD_ENCOUNTERS, settlements: SETTLEMENTS } })).toEqual([]);
  });

  it('two mapped places set the wrong way round are a fault, the right way round are not', () => {
    expect(compassFaults('Shale, a day east of Dry Wells, keeps two pumps.', spots)).toHaveLength(1);
    expect(compassFaults('Dry Wells, a day east of Shale on a track nobody uses.', spots)).toEqual([]);
    expect(compassFaults('Openfield is north of Four Ways.', spots)).toHaveLength(1);
    expect(compassFaults('Openfield is south of Four Ways.', spots)).toEqual([]);
  });

  it('a direction to a place is held to where it is said, or to the place just named', () => {
    expect(compassFaults('"Shale\'s north. A day, if your water holds."', spots, at('cistern9'))).toEqual([]);
    expect(compassFaults('"Shale\'s north. A day, if your water holds."', spots, at('tollhouse'))).toHaveLength(1);
    expect(compassFaults('Take the toll road north to Shale.', spots, at('cistern9'))).toEqual([]);
    expect(compassFaults('Go east, to a dead shelter and the city.', spots, at('openfield'))).toHaveLength(1);
    expect(compassFaults('The seven o\'clock goes east to West Halt, and it is a walk south to Openfield by night.', spots, at('meridian'))).toEqual([]);
    expect(compassFaults('You have the letter. The city is east.', spots)).toHaveLength(1);
    expect(compassFaults('You have the letter. The city is west, over the glass.', spots)).toEqual([]);
  });

  it('a road does not run where no road goes', () => {
    expect(compassFaults('She steps aside. The highway runs on east.', spots, at('tollhouse'))).toHaveLength(1);
    expect(compassFaults('She steps aside. The highway runs on west.', spots, at('tollhouse'))).toEqual([]);
  });

  it('what cannot be told is left alone: north-west passes for west, and a place\'s own corners are its own', () => {
    expect(compassFaults('He went west in the morning, toward the overpass.', spots, at('shale'))).toEqual([]);
    expect(compassFaults('Openfield\'s south beds, and the north trough.', spots, at('openfield'))).toEqual([]);
    expect(compassFaults('"Wind\'s from the east. Means nothing."', spots, at('shale'))).toEqual([]);
  });
});
