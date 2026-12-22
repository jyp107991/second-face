import type { OptionDef } from '../../engine/dialogue/dialogue';
import type { Cond, Effect } from '../../engine/world/logic';

/**
 * An option that stays open (a fare worked off, a cup handed over, a gun drawn), whose experience, regard or standing comes
 * with the first time only: that time sets `mark`, and from then on the same option is there without them.
 */
export const payFirst = (o: OptionDef & { id: string }, gains: Effect[], mark: string): OptionDef[] => {
  const when = (c: Cond): Cond => (o.if ? { all: [o.if, c] } : c), own = o.effects ?? [];
  const set: Effect[] = own.some((e) => 'set' in e && e.set === mark) ? [] : [{ set: mark }];
  return [
    { ...o, if: when({ not: { flag: mark } }), effects: [...set, ...gains, ...own] },
    { ...o, id: `${o.id}.again`, if: when({ flag: mark }), repeat: true },
  ];
};
