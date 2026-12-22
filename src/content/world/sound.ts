/**
 * What the world sounds like (B7): the beds, passing sounds and music of each region by day and by night, the rooms, the
 * weather laid over them, the moods that turn them up and down, and the sound of each thing that happens. Core
 * Sound/Soundscape.cs reads it; the recordings are the files of the same names (docs/CREDITS.md). A name ending in `_`
 * stands for all its numbered takes.
 */

/** A bed: which, and how loud (0..1). */
export type Bed = [clip: string, gain: number];
/** A passing sound: which, and how often a minute on average. */
export type Spot = [clip: string, perMinute: number];
export interface SoundScene { beds: Bed[]; spots?: Spot[]; music?: string[] }
export interface SoundRegion { day: SoundScene; night: SoundScene }
/** How a mood sets the mix: each bus's gain, and how dull the world gets behind it (Hz; none: open). */
export interface SoundMood { music: number; ambience: number; effects: number; dull?: number }

export interface SoundsDef {
  regions: Record<string, SoundRegion>;
  /** Added in a settlement, by its type. */
  settlements: Record<string, SoundRegion>;
  /** Places with a sound of their own (their music, or a bed no region has); by map. */
  places: Record<string, Partial<SoundRegion>>;
  /** Indoors nothing of the region is heard but its weather, dulled. */
  rooms: Record<string, SoundScene & { echo: 'none' | 'room' | 'hall' | 'cave' }>;
  /** Which room a map's indoor is, by map; any other building is `wood`. */
  indoors: Record<string, string>;
  weather: Record<string, Bed[]>;
  moods: Record<'title' | 'explore' | 'talk' | 'tense' | 'fight' | 'menu', SoundMood>;
  music: { title: string; tense: string[]; fight: string[]; loss: string; dawn: string; credits: string; won: string; lost: string; found: string };
  /** The sound a prop makes where it stands: the loop, how loud, how far it carries (m), and only lit after dark. */
  props: Record<string, { loop: string; gain: number; reach: number; night?: boolean }>;
  /** The step on a ground layer or a floor. */
  steps: Record<string, string>;
  /** The shot, reload and blow of each weapon; `blow` for what is swung. */
  weapons: Record<string, { shot?: string; reload?: string; blow?: string }>;
  /** What a blow or a round strikes. */
  struck: Record<string, string>;
  /** Everything else that happens, by name. */
  moments: Record<string, string>;
}

const scene = (beds: Bed[], spots: Spot[] = [], music: string[] = []): SoundScene => ({ beds, spots, music });
const all = (s: SoundScene): SoundRegion => ({ day: s, night: s });

export const SOUNDS: SoundsDef = {
  regions: {
    sallow: {
      day: scene([['bed_wind_salt', 0.8]], [['spot_crow_', 0.4], ['spot_hawk_', 0.25], ['spot_gust_', 0.8], ['spot_creak_', 0.3]], ['mus_sallow_day']),
      night: scene([['bed_wind_salt', 0.45], ['bed_insects_night', 0.5]], [['spot_coyote_', 0.3], ['spot_owl_', 0.2], ['spot_gust_', 0.4]], ['mus_sallow_night']),
    },
    glass_flats: {
      day: scene([['bed_wind_grass', 0.6], ['bed_wind_salt', 0.35]], [['spot_crow_', 0.5], ['spot_gust_', 0.6], ['spot_goat_', 0.15]], ['mus_flats']),
      night: scene([['bed_wind_grass', 0.4], ['bed_insects_night', 0.6]], [['spot_owl_', 0.25], ['spot_dog_far_', 0.3]], ['mus_flats', 'mus_sallow_night']),
    },
    rail_corridor: {
      day: scene([['bed_wind_grass', 0.8]], [['spot_hawk_', 0.3], ['spot_crow_', 0.3], ['spot_train_far_', 0.2], ['spot_creak_', 0.3]], ['mus_corridor']),
      night: scene([['bed_wind_grass', 0.4], ['bed_insects_night', 0.7]], [['spot_owl_', 0.3], ['spot_train_far_', 0.3], ['spot_coyote_', 0.15]], ['mus_corridor', 'mus_sallow_night']),
    },
    drowned_shore: {
      day: scene([['bed_shore', 0.6], ['bed_marsh', 0.4]], [['spot_gull_', 1.2], ['spot_bell_far_', 0.2], ['spot_gust_', 0.4]], ['mus_shore']),
      night: scene([['bed_shore', 0.5], ['bed_frogs_night', 0.5]], [['spot_bell_far_', 0.3], ['spot_owl_', 0.1]], ['mus_shore']),
    },
    meridian: {
      day: scene([['bed_city_day', 0.8]], [['spot_hammer_far_', 0.5], ['spot_creak_', 0.4], ['spot_dog_far_', 0.2]], ['mus_meridian_day']),
      night: scene([['bed_city_night', 0.8]], [['spot_dog_far_', 0.4], ['spot_creak_', 0.3], ['spot_train_far_', 0.15]], ['mus_meridian_night']),
    },
    teeth: {
      day: scene([['bed_wind_high', 0.7], ['bed_pines', 0.35]], [['spot_hawk_', 0.3], ['spot_rockfall_', 0.25], ['spot_gust_', 0.8]], ['mus_teeth']),
      night: scene([['bed_wind_high', 0.7]], [['spot_owl_', 0.2], ['spot_coyote_', 0.25], ['spot_gust_', 0.6]], ['mus_teeth']),
    },
    northern_wet: {
      day: scene([['bed_pines', 0.7], ['bed_river', 0.25]], [['spot_crow_', 0.4], ['spot_drip_', 1], ['spot_creak_', 0.4]], ['mus_wet']),
      night: scene([['bed_pines', 0.45], ['bed_frogs_night', 0.5]], [['spot_owl_', 0.4], ['spot_drip_', 1]], ['mus_wet']),
    },
    ashlands: {
      day: scene([['bed_wind_salt', 0.6], ['bed_wind_high', 0.3]], [['spot_gust_', 1], ['spot_creak_', 0.5]], ['mus_ashlands']),
      night: scene([['bed_wind_salt', 0.5]], [['spot_gust_', 0.8], ['spot_creak_', 0.3]], ['mus_ashlands']),
    },
  },
  settlements: {
    well_town: { day: scene([['bed_town_day', 0.55]], [['spot_hammer_far_', 0.6], ['spot_dog_far_', 0.4], ['spot_goat_', 0.3]], ['mus_town_1', 'mus_town_2']), night: scene([['bed_town_night', 0.5]], [['spot_dog_far_', 0.4]], ['mus_town_2']) },
    trade_town: { day: scene([['bed_town_day', 0.75]], [['spot_hammer_far_', 0.6], ['spot_bell_far_', 0.2]], ['mus_town_1', 'mus_town_2']), night: scene([['bed_town_night', 0.6]], [['spot_dog_far_', 0.3]], ['mus_town_2']) },
    commune: { day: scene([['bed_town_day', 0.4]], [['spot_goat_', 0.8], ['spot_bell_far_', 0.3]], ['mus_town_2']), night: scene([['bed_town_night', 0.35]], [['spot_bell_far_', 0.1]], ['mus_town_2']) },
    nomad_camp: { day: scene([['bed_town_day', 0.45]], [['spot_dog_far_', 0.5], ['spot_goat_', 0.6]], ['mus_town_1']), night: scene([['bed_town_night', 0.5]], [['spot_dog_far_', 0.4]], ['mus_town_2']) },
    raider_camp: { day: scene([['bed_town_day', 0.35]], [['spot_dog_far_', 1], ['spot_hammer_far_', 0.3]], ['mus_tense_1']), night: scene([['bed_town_night', 0.4]], [['spot_dog_far_', 1]], ['mus_tense_1']) },
    toll_fort: { day: scene([['bed_town_day', 0.4]], [['spot_creak_', 0.5], ['spot_hammer_far_', 0.4]], ['mus_town_1']), night: scene([['bed_town_night', 0.4]], [['spot_creak_', 0.4]], ['mus_town_2']) },
    salvage_camp: { day: scene([['bed_town_day', 0.4], ['bed_yard', 0.4]], [['spot_hammer_far_', 1], ['spot_creak_', 0.5]], ['mus_town_1']), night: scene([['bed_town_night', 0.4], ['bed_yard', 0.25]], [['spot_creak_', 0.5]], ['mus_town_2']) },
    rail_halt: { day: scene([['bed_town_day', 0.35], ['bed_yard', 0.45]], [['spot_train_far_', 0.5], ['spot_creak_', 0.4]], ['mus_corridor', 'mus_town_1']), night: scene([['bed_town_night', 0.35], ['bed_yard', 0.25]], [['spot_train_far_', 0.4]], ['mus_corridor']) },
    stilt_village: { day: scene([['bed_town_day', 0.4]], [['spot_gull_', 1], ['spot_creak_', 0.8]], ['mus_shore', 'mus_town_2']), night: scene([['bed_town_night', 0.4]], [['spot_creak_', 0.8]], ['mus_shore']) },
    bastion: { day: scene([['bed_town_day', 0.5]], [], []), night: scene([['bed_town_night', 0.5]], [], []) },
    shelter: all(scene([], [], ['mus_deep'])),
  },
  places: {
    rc_yard: all(scene([['bed_yard', 0.8]], [['spot_train_far_', 0.4]], ['mus_corridor'])),
    nw_dam: all(scene([['bed_dam', 0.9]], [], ['mus_wet'])),
    nw_landing: all(scene([['bed_river', 0.7]], [], ['mus_wet'])),
    nw_bank: all(scene([['bed_river', 0.8]], [], ['mus_wet'])),
    md_spire: all(scene([['bed_wind_high', 0.4]], [], ['mus_rich'])),
    md_stacks_roof: all(scene([['bed_wind_high', 0.5]], [], ['mus_meridian_night'])),
    tm_pit: all(scene([['bed_yard', 0.3]], [['spot_hammer_far_', 1]], ['mus_teeth'])),
    an_kelso: all(scene([['bed_room_machines', 0.15]], [], ['mus_tense_2'])),
  },
  rooms: {
    wood: { ...scene([['bed_room_wood', 0.6]]), echo: 'room' },
    people: { ...scene([['bed_room_people', 0.7], ['bed_room_wood', 0.3]], [], ['mus_town_2']), echo: 'room' },
    deep: { ...scene([['bed_room_deep', 0.8]], [['spot_drip_', 3], ['spot_creak_', 0.5]], ['mus_deep']), echo: 'cave' },
    machines: { ...scene([['bed_room_machines', 0.7]], [['spot_creak_', 0.2]], ['mus_deep']), echo: 'hall' },
    rich: { ...scene([['bed_room_machines', 0.15]], [], ['mus_rich']), echo: 'hall' },
  },
  indoors: {
    cistern9: 'machines', cistern4: 'deep', dev_bunker: 'machines', md_spire_top: 'rich', hs_six: 'deep', ds_rig_leg: 'deep',
    tm_level: 'deep', nw_gallery: 'deep', an_hall: 'machines', hc_clinic: 'rich', hc_board: 'rich', hc_works: 'machines', md_vault: 'deep',
    md_sink: 'deep', md_stacks_9: 'people', md_crown: 'rich', hc_terrace: 'rich',
  },
  weather: {
    Clear: [], Haze: [], Fog: [],
    Dust: [['bed_dust_storm', 0.35]],
    Storm: [['bed_dust_storm', 0.95]],
    Rain: [['bed_rain_light', 0.5], ['bed_rain_heavy', 0.5]],
    Snow: [['bed_snow_wind', 0.7]],
  },
  moods: {
    title: { music: 1, ambience: 0.5, effects: 1 },
    explore: { music: 0.7, ambience: 1, effects: 1 },
    talk: { music: 0.35, ambience: 0.55, effects: 0.7 },
    tense: { music: 0.8, ambience: 0.6, effects: 1 },
    fight: { music: 0.9, ambience: 0.35, effects: 1 },
    menu: { music: 0.6, ambience: 0.35, effects: 0.4, dull: 1200 },
  },
  music: {
    title: 'mus_title', tense: ['mus_tense_1', 'mus_tense_2'], fight: ['mus_combat_1', 'mus_combat_2', 'mus_combat_3', 'mus_combat_4'],
    loss: 'mus_loss', dawn: 'mus_dawn', credits: 'mus_credits', won: 'sting_won', lost: 'sting_lost', found: 'sting_found',
  },
  props: {
    campfire: { loop: 'loop_fire', gain: 0.8, reach: 12 },
    fire_barrel: { loop: 'loop_fire', gain: 0.6, reach: 9, night: true },
    stove: { loop: 'loop_fire', gain: 0.3, reach: 5 },
    machine: { loop: 'loop_generator', gain: 0.35, reach: 9 },
    terminal: { loop: 'loop_fan', gain: 0.2, reach: 5 },
    pump: { loop: 'loop_engine', gain: 0.5, reach: 14 },
    lamp_post: { loop: 'loop_neon', gain: 0.18, reach: 5, night: true },
    windpump: { loop: 'loop_fan', gain: 0.4, reach: 18 },
  },
  steps: {
    scrub_soil: 'step_dirt_', cracked: 'step_dirt_', burned: 'step_dirt_', dirt: 'step_dirt_', mud: 'step_dirt_', stony_ground: 'step_gravel_',
    sand: 'step_dirt_', coast: 'step_gravel_', gravel: 'step_gravel_', rubble: 'step_gravel_', glass: 'step_glass_',
    grass: 'step_grass_', grass_dry: 'step_grass_', forest: 'step_grass_', snow: 'step_snow_',
    rock: 'step_concrete_', asphalt: 'step_concrete_', concrete: 'step_concrete_', tile: 'step_concrete_',
    wood: 'step_wood_', metal: 'step_metal_', grate: 'step_metal_', water: 'step_water_',
  },
  weapons: {
    w_zip38: { shot: 'shot_pistol_', reload: 'reload_pistol' }, w_revolver38: { shot: 'shot_revolver_', reload: 'reload_pistol' },
    w_pistol9: { shot: 'shot_pistol_', reload: 'reload_pistol' }, w_hand44: { shot: 'shot_revolver_', reload: 'reload_pistol' },
    w_smg9: { shot: 'shot_smg_', reload: 'reload_rifle' }, w_sawnoff: { shot: 'shot_shotgun_', reload: 'reload_shotgun' },
    w_pump: { shot: 'shot_shotgun_', reload: 'reload_shotgun' }, w_bolt308: { shot: 'shot_rifle_', reload: 'reload_rifle' },
    w_carbine556: { shot: 'shot_rifle_', reload: 'reload_rifle' }, w_arc_pistol: { shot: 'shot_arc_', reload: 'switch_' },
    w_shiv: { blow: 'hit_blade_' }, w_machete: { blow: 'hit_blade_' }, w_sabre: { blow: 'hit_blade_' }, w_filament: { blow: 'hit_blade_' }, w_ram: { blow: 'hit_blunt_' }, w_spear: { blow: 'hit_blade_' },
    w_knife_throw: { blow: 'hit_blade_' }, w_pipe: { blow: 'hit_blunt_' }, w_sledge: { blow: 'hit_blunt_' }, w_knuckles: { blow: 'hit_fist_' },
    w_molotov: { blow: 'fire_burst' }, w_frag: { blow: 'explosion_' },
  },
  struck: { flesh: 'hit_flesh_', armour: 'armour_hit_', machine: 'hit_metal_', metal: 'hit_metal_', wood: 'hit_wood_', ground: 'hit_dirt_', ricochet: 'ricochet_', past: 'whizz_' },
  moments: {
    tap: 'ui_tap_', back: 'ui_back', confirm: 'ui_confirm', deny: 'ui_deny', open: 'ui_open', close: 'ui_close', quest: 'ui_quest', lead: 'ui_lead',
    level: 'ui_level', save: 'ui_save', page: 'page_', write: 'pen_',
    door_open: 'door_wood_open', door_close: 'door_wood_close', gate_open: 'door_metal_open', gate_close: 'door_metal_close',
    lock_try: 'lock_pick', lock_open: 'lock_open', lock_fail: 'lock_fail', crate_open: 'crate_open', crate_close: 'crate_close',
    pickup: 'pickup_', coins: 'coins_', wear: 'cloth_', eat: 'eat', drink: 'drink', bandage: 'bandage', pills: 'pills', mend: 'tool_ratchet',
    switch: 'switch_', spark: 'spark_', trap: 'trap_snap',
    draw: 'draw_weapon', swing: 'swing_', throw: 'throw', dry: 'dry_fire', shell: 'shell_', fall: 'body_fall_', fists: 'hit_fist_',
    blast: 'explosion_', burn: 'fire_burst', gas: 'gas_release_', heavy: 'shot_heavy_',
    dog_near: 'dog_growl_', dog_attack: 'dog_bark_', dog_hurt: 'dog_hurt_', machine_step: 'machine_step_', machine_alert: 'machine_alert', machine_hurt: 'machine_hurt_', machine_down: 'machine_down',
    thunder: 'spot_thunder_', radio: 'loop_radio_static', steam: 'loop_steam', stream: 'loop_stream', saw: 'loop_saw',
  },
};
