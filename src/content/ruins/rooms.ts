import type { RoomDef, RuinStyle, SalvageRow } from '../../engine/world/ruins';

/** What the walls are: by what was built there, and what was to hand. */
export const STYLES: Record<string, RuinStyle> = {
  brick: { wall: 'brick', height: 3.2, roof: 'flat', floor: 'tile', ground: 'dirt', yard: 'asphalt' },
  concrete: { wall: 'concrete', height: 3.4, roof: 'flat', floor: 'concrete', ground: 'rubble', yard: 'asphalt' },
  bunker: { wall: 'concrete', height: 4, roof: 'flat', floor: 'concrete', ground: 'rubble', yard: 'concrete' },
  wood: { wall: 'wood', height: 3.1, roof: 'pitched', floor: 'wood', ground: 'dirt', yard: 'dirt' },
  tin: { wall: 'metal', height: 3.4, roof: 'tin', floor: 'concrete', ground: 'dirt', yard: 'rubble' },
  adobe: { wall: 'adobe', height: 3.1, roof: 'flat', floor: 'dirt', ground: 'sand', yard: 'dirt' },
};

/** The rooms every ruin is put together from. Places count from the west and north walls; below nought, from the others. */
export const ROOMS: Record<string, RoomDef> = Object.fromEntries(([
  { id: 'shop', w: 7, d: 5, grow: 2, props: [
    { kind: 'counter', x: 1, y: 1 }, { kind: 'counter', x: 2, y: 1 }, { kind: 'shelf', x: 0, y: 3, rot: 1 }, { kind: 'shelf', x: -1, y: 3, rot: 3 },
    { kind: 'locker', x: 0, y: 0, hold: 'shelf', name: 'Under the Counter' }] },
  { id: 'store', w: 5, d: 4, grow: 1, props: [
    { kind: 'shelf', x: 0, y: 1, rot: 1 }, { kind: 'shelf', x: -1, y: 1, rot: 3 }, { kind: 'crate', x: -2, y: 0 }, { kind: 'crate', x: 0, y: 0, hold: 'shelf', name: 'Stock Crate' }] },
  { id: 'office', w: 4, d: 4, grow: 2, props: [
    { kind: 'table', x: 1, y: 1 }, { kind: 'chair', x: 1, y: 0 }, { kind: 'terminal', x: -1, y: -1, rot: 2 }, { kind: 'locker', x: -1, y: 0, hold: 'desk', name: 'Filing Drawer', lock: true }] },
  { id: 'kitchen', w: 5, d: 4, grow: 1, floor: 'tile', props: [
    { kind: 'stove', x: 0, y: 0 }, { kind: 'counter', x: 1, y: 0 }, { kind: 'table', x: -2, y: 2 }, { kind: 'chair', x: -1, y: 2 }, { kind: 'shelf', x: -1, y: 0, hold: 'kitchen', name: 'Larder Shelf' }] },
  { id: 'bedroom', w: 4, d: 4, grow: 1, props: [
    { kind: 'bed', x: 0, y: 0 }, { kind: 'chair', x: -1, y: -1 }, { kind: 'locker', x: -1, y: 0, hold: 'clothes', name: 'Wardrobe' }] },
  { id: 'bunkroom', w: 6, d: 4, grow: 2, props: [
    { kind: 'cot', x: 0, y: 0 }, { kind: 'cot', x: 2, y: 0 }, { kind: 'cot', x: 4, y: 0 }, { kind: 'blanket', x: 1, y: 2 }, { kind: 'locker', x: 0, y: -1, hold: 'clothes', name: 'Foot Locker' }] },
  { id: 'ward', w: 7, d: 5, grow: 2, floor: 'tile', props: [
    { kind: 'cot', x: 0, y: 0 }, { kind: 'cot', x: 2, y: 0 }, { kind: 'cot', x: 4, y: 0 }, { kind: 'cot', x: 0, y: -1 }, { kind: 'chair', x: 3, y: -1 }, { kind: 'table', x: -1, y: 2 }] },
  { id: 'dispensary', w: 4, d: 4, grow: 1, floor: 'tile', props: [
    { kind: 'counter', x: 1, y: 2 }, { kind: 'shelf', x: 1, y: 0 }, { kind: 'locker', x: 0, y: 0, hold: 'medicine', name: 'Medicine Cabinet', lock: true }] },
  { id: 'workshop', w: 6, d: 5, grow: 2, floor: 'concrete', props: [
    { kind: 'table', x: 1, y: 0 }, { kind: 'machine', x: -1, y: 1, rot: 3 }, { kind: 'barrel', x: 0, y: -1 }, { kind: 'pipe_h', x: 3, y: 0 }, { kind: 'locker', x: 0, y: 0, hold: 'tools', name: 'Tool Locker' }] },
  { id: 'bay', w: 7, d: 6, grow: 2, floor: 'concrete', door: 'bay', props: [
    { kind: 'car_wreck', x: 1, y: 2, rot: 1 }, { kind: 'tire_pile', x: -1, y: -1 }, { kind: 'barrel_rust', x: -1, y: 1 }, { kind: 'crate', x: -1, y: 0, hold: 'tools', name: 'Parts Crate' }] },
  { id: 'pumproom', w: 6, d: 5, grow: 1, floor: 'metal', props: [
    { kind: 'pump', x: 1, y: 1 }, { kind: 'pump', x: 3, y: 1 }, { kind: 'pipe_h', x: 2, y: 1 }, { kind: 'tank', x: -1, y: 3 }, { kind: 'locker', x: 0, y: 0, hold: 'tools', name: 'Pumpman\'s Locker' }] },
  { id: 'control', w: 5, d: 4, grow: 1, props: [
    { kind: 'terminal', x: 1, y: 0, rot: 2 }, { kind: 'terminal', x: 2, y: 0, rot: 2 }, { kind: 'chair', x: 1, y: 1 }, { kind: 'locker', x: -1, y: 0, hold: 'power', name: 'Relay Cabinet', lock: true }] },
  { id: 'classroom', w: 7, d: 5, grow: 2, door: 'open', floor: 'wood', props: [
    { kind: 'table', x: 1, y: 1 }, { kind: 'table', x: 3, y: 1 }, { kind: 'table', x: 5, y: 1 }, { kind: 'chair', x: 1, y: 2 }, { kind: 'chair', x: 3, y: 2 }, { kind: 'chair', x: 5, y: 2 }, { kind: 'shelf', x: 0, y: -1, hold: 'desk', name: 'Cupboard' }] },
  { id: 'barn', w: 8, d: 6, grow: 2, floor: 'dirt', door: 'bay', props: [
    { kind: 'wagon', x: 1, y: 1 }, { kind: 'barrel', x: -1, y: 0 }, { kind: 'planter', x: -2, y: -1 }, { kind: 'crate', x: 0, y: -1 }, { kind: 'crate', x: 0, y: 0, hold: 'farm', name: 'Feed Bin' }] },
  { id: 'guardroom', w: 5, d: 4, grow: 1, props: [
    { kind: 'table', x: 2, y: 1 }, { kind: 'chair', x: 2, y: 0 }, { kind: 'cot', x: 0, y: -1 }, { kind: 'locker', x: -1, y: 0, hold: 'arms', name: 'Arms Locker', lock: true }] },
  { id: 'cells', w: 6, d: 4, grow: 1, door: 'shut', props: [
    { kind: 'cot', x: 0, y: 0 }, { kind: 'cot', x: 2, y: 0 }, { kind: 'cot', x: 4, y: 0 }, { kind: 'blanket', x: 0, y: 2 }] },
  { id: 'canteen', w: 7, d: 5, grow: 2, floor: 'tile', props: [
    { kind: 'counter', x: 0, y: 0 }, { kind: 'counter', x: 1, y: 0 }, { kind: 'stove', x: 2, y: 0 }, { kind: 'table', x: 2, y: 3 }, { kind: 'chair', x: 1, y: 3 }, { kind: 'chair', x: 3, y: 3 }, { kind: 'shelf', x: -1, y: 0, hold: 'kitchen', name: 'Canteen Shelf' }] },
  { id: 'washroom', w: 3, d: 4, floor: 'tile', props: [{ kind: 'pipe_h', x: 0, y: 0 }, { kind: 'tank', x: -1, y: 0 }] },
  { id: 'hall', w: 7, d: 5, grow: 3, props: [
    { kind: 'chair', x: 0, y: 1, rot: 1 }, { kind: 'chair', x: 0, y: 2, rot: 1 }, { kind: 'counter', x: -2, y: 1 }, { kind: 'counter', x: -1, y: 1 }, { kind: 'planter', x: 0, y: 0 }] },
  { id: 'waiting', w: 7, d: 5, grow: 2, floor: 'tile', props: [
    { kind: 'chair', x: 1, y: 1 }, { kind: 'chair', x: 2, y: 1 }, { kind: 'chair', x: 4, y: 1 }, { kind: 'stove', x: -1, y: 0 }, { kind: 'counter', x: 0, y: -1 }] },
  { id: 'signals', w: 5, d: 4, grow: 1, props: [
    { kind: 'machine', x: 1, y: 0 }, { kind: 'machine', x: 2, y: 0 }, { kind: 'chair', x: 1, y: 2 }, { kind: 'locker', x: -1, y: -1, hold: 'power', name: 'Signal Locker', lock: true }] },
  { id: 'netroom', w: 7, d: 5, grow: 2, floor: 'wood', door: 'bay', props: [
    { kind: 'wagon', x: 1, y: 1 }, { kind: 'barrel', x: -1, y: 0 }, { kind: 'barrel', x: -1, y: 1 }, { kind: 'crate', x: 0, y: -1, hold: 'farm', name: 'Net Box' }] },
  { id: 'sawfloor', w: 8, d: 6, grow: 2, floor: 'wood', door: 'bay', props: [
    { kind: 'machine', x: 3, y: 1 }, { kind: 'table', x: 4, y: 1 }, { kind: 'table', x: 2, y: 1 }, { kind: 'crate', x: 0, y: 0, hold: 'tools', name: 'Blade Crate' }, { kind: 'barrel', x: -1, y: -1 }] },
  { id: 'coldroom', w: 6, d: 5, grow: 2, floor: 'metal', props: [
    { kind: 'shelf', x: 0, y: 1, rot: 1 }, { kind: 'shelf', x: 0, y: 2, rot: 1 }, { kind: 'shelf', x: -1, y: 1, rot: 3 }, { kind: 'tank', x: -1, y: -1 }, { kind: 'crate', x: 2, y: 0, hold: 'kitchen', name: 'Cold Crate' }] },
  { id: 'winding', w: 7, d: 6, grow: 1, floor: 'metal', door: 'bay', props: [
    { kind: 'machine', x: 2, y: 1 }, { kind: 'machine', x: 3, y: 1 }, { kind: 'tank', x: -1, y: 0 }, { kind: 'pipe_h', x: 4, y: 1 }, { kind: 'crate', x: 0, y: 0, hold: 'tools', name: 'Rigger\'s Crate' }] },
  { id: 'flat', w: 6, d: 5, grow: 2, floor: 'wood', props: [
    { kind: 'bed', x: 0, y: 0 }, { kind: 'table', x: 3, y: 2 }, { kind: 'chair', x: 4, y: 2 }, { kind: 'stove', x: -1, y: 0 }, { kind: 'locker', x: 2, y: 0, hold: 'clothes', name: 'Wardrobe' }] },
  { id: 'larder', w: 4, d: 4, grow: 1, props: [
    { kind: 'shelf', x: 1, y: 0 }, { kind: 'barrel', x: -1, y: -1 }, { kind: 'shelf', x: 0, y: 0, hold: 'kitchen', name: 'Larder Shelf' }] },
] as RoomDef[]).map((r) => [r.id, r]));

/** What is left in things, by what they were for: item, relative chance, how many, and the least tier of region. */
export const TABLES: Record<string, SalvageRow[]> = {
  shelf: [['c_tin', 10, 1, 2], ['c_water', 6, 1, 1], ['j_cloth', 8, 1, 3], ['j_glass', 8, 1, 3], ['c_bitters', 4, 1, 1], ['a_38', 5, 3, 8], ['a_12ga', 4, 2, 5, 2], ['j_fuel', 4, 1, 1], ['t_lamp', 1, 1, 1], ['c_jerky', 3, 1, 2]],
  kitchen: [['c_tin', 10, 1, 3], ['c_dirtywater', 8, 1, 2], ['c_water', 4, 1, 1], ['j_glass', 7, 1, 3], ['c_bitters', 4, 1, 1], ['w_shiv', 2, 1, 1], ['j_fuel', 2, 1, 1], ['c_algae', 3, 1, 2]],
  desk: [['j_electronics', 8, 1, 1], ['j_wiring', 8, 1, 2], ['tolls', 6, 4, 14], ['c_kick', 3, 1, 1], ['t_picks', 2, 1, 1], ['u_powercell', 3, 1, 1, 3], ['c_bitters', 4, 1, 1], ['a_9mm', 4, 3, 8, 2]],
  clothes: [['j_cloth', 10, 1, 4], ['r_hood', 4, 1, 1], ['r_jumpsuit', 3, 1, 1], ['c_bandage', 5, 1, 2], ['w_shiv', 2, 1, 1], ['tolls', 4, 2, 9], ['c_knitkit', 2, 1, 1], ['r_duster', 1, 1, 1, 3], ['r_helmet', 1, 1, 1, 2]],
  medicine: [['c_bandage', 10, 1, 3], ['c_iodine', 6, 1, 1], ['c_knitkit', 4, 1, 1], ['c_splint', 3, 1, 1], ['c_kick', 4, 1, 1], ['c_stillwater', 3, 1, 1], ['c_radflush', 4, 1, 1, 2], ['t_docbag', 1, 1, 1, 4]],
  tools: [['j_scrap', 10, 1, 4], ['j_wiring', 8, 1, 3], ['j_fuel', 5, 1, 1], ['j_electronics', 5, 1, 1], ['j_powder', 3, 1, 2], ['w_pipe', 3, 1, 1], ['t_repair', 1, 1, 1], ['w_sledge', 1, 1, 1, 3], ['j_tin', 3, 1, 2, 4]],
  power: [['j_wiring', 9, 1, 4], ['j_electronics', 9, 1, 2], ['u_powercell', 5, 1, 1, 2], ['a_cell', 3, 1, 3, 3], ['j_controller', 1, 1, 1, 5]],
  farm: [['c_fruit', 8, 1, 3], ['c_jerky', 6, 1, 2], ['j_hide', 6, 1, 2], ['j_fuel', 4, 1, 1], ['w_spear', 2, 1, 1], ['w_machete', 1, 1, 1], ['j_cloth', 6, 1, 3], ['c_dirtywater', 5, 1, 2], ['j_pelt', 3, 1, 2, 5]],
  arms: [['a_38', 8, 4, 12], ['a_12ga', 7, 3, 8], ['a_9mm', 7, 4, 12, 2], ['a_308', 4, 2, 6, 3], ['a_556', 4, 3, 8, 4], ['w_zip38', 2, 1, 1], ['w_revolver38', 1, 1, 1, 3], ['w_molotov', 3, 1, 1], ['w_frag', 2, 1, 1, 3], ['r_helmet', 3, 1, 1], ['c_bandage', 4, 1, 2]],
};
