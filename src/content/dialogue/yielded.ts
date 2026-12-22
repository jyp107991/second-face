import type { Cond } from '../../engine/world/logic';

/**
 * The fight has been and they are out of it alive: they gave up, were let go, or got away. From then on their first line is the
 * `yielded` node, ahead of the one they had while it went on. (More than one id where several people share a talk.)
 */
export const yielded = (fight: Cond, ...ids: string[]): Cond => ({ all: [fight, ids.length === 1 ? { out: ids[0] } : { any: ids.map((id) => ({ out: id })) }] });
