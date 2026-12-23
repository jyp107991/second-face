"""ear_rule.py : the rule by which the library's files are judged by ear.py's two models. Written before any of the game's files was run.

1. Each file is used for something (sounds.json); USES says which kinds of sound (ear_kinds.py) count as right for that use.
2. For a kind, a file has two scores: the tagger's highest score among the kind's AudioSet tags (log10), and the audio-text model's match
   with the kind's best phrase against all kinds' phrases (log-softmax, scale SCALE). Each is put in units of its spread over labelled
   clips of OTHER kinds, and the two are added: the kind's score.
3. The threshold is not chosen by us: it is the score that only FALSE of the labelled clips of other kinds reach (kinds that sound
   alike, NEAR, are left out), shared out between the kinds of a use (three kinds: a third of FALSE each). It is measured on labelled
   recordings that are not the game's (calibrate.py), cut to the length our files of the kind have.
4. A file PASSES when it reaches the threshold for any kind of its use.
5. A file that does not is a SUSPECT only if the ear can tell every kind of its use: at least TELL of that kind's own labelled clips
   pass at that threshold. Otherwise it is NOT JUDGED: the ear misses too many good ones for its silence to mean anything.
6. A replacement is taken only when, by the same scores, it is clearly better (it passes where the old file did not, or its score is
   higher by 0.5 or more), or when it mends a fault in the numbers below without scoring lower; its numbers must be no worse.
(First form of 2-5, committed before the calibration: either score alone at 5 per cent. On the calibration clips the sum of the two told
39 of 67 kinds, that form 35; changed before any of the game's files was run.)
Numbers, for every file: silence before a one-shot over 30 ms (35 dB under its peak); a first or last millisecond within 20 dB of the
peak where the sound does not itself begin at once; 4 or more samples in a row at the peak where the wave is cut flat (clipping: the first
form of this count took the round tops of low notes for clipping, and was mended after the first run); a
loop's join over 1.0 (lib.seam); mains hum over 10 dB above its neighbours where no hum is wanted; loudness more than 6 LU from the
median of its family; and, for shots, rounds per file (the game plays one file for every round of a burst: AnimatedUnitView.OnFire)."""
FALSE=.10; TELL=.75; SCALE=15.
GENERIC=('Inside, small room','Inside, large room or hall','Inside, public space','Outside, urban or manmade','Outside, rural or natural','Sound effect','Silence','Environmental noise','Noise','Field recording','Reverberation','Echo','Animal','Domestic animals, pets','Wild animals','Mechanisms','Tools','Vehicle','Water','Liquid','Musical instrument','Percussion')
NEAR=[set(s.split()) for s in ('gunshot gunburst explosion ricochet','gunmech lock container ratchet click door tap','smallmetal metalhit metalcrash hammer bell rattle','smallmetal lock rattle container','whoosh flame','punch thud stab woodhit door hammer tap','cloth page tear writing','spark static hum','gas static flame','flame fire explosion','explosion thunder','bark farbark growl whimper howl','crow gull hawk','marsh frog cricket village','rain stream waves drip drink','engine fan hum works city servo','murmur city','rocks metalcrash step explosion','creak door container','hum fan static room','wind room village','metalhit metalcrash works hammer door container','alarm trainhorn','click tap writing','whimper goat','saw writing','eat step')]
def near(a,b): return a==b or any(a in s and b in s for s in NEAR)
def u(s): return s.split()
USES={ # a file's name begins with -> kinds that count as right
 'shot_pistol':u('gunshot'),'shot_revolver':u('gunshot'),'shot_smg':u('gunshot gunburst'),'shot_rifle':u('gunshot'),'shot_shotgun':u('gunshot'),'shot_heavy':u('gunshot explosion'),'shot_arc':u('spark'),
 'dry_fire':u('gunmech click'),'reload':u('gunmech'),'shell':u('smallmetal'),'draw_weapon':u('gunmech cloth'),
 'swing':u('whoosh'),'throw':u('whoosh cloth'),'whizz':u('whoosh ricochet'),'ricochet':u('ricochet'),
 'hit_blade':u('stab punch'),'hit_blunt':u('punch thud'),'hit_fist':u('punch'),'hit_flesh':u('punch stab thud'),'hit_metal':u('metalhit'),'hit_dirt':u('thud rocks step'),'hit_wood':u('woodhit'),'armour_hit':u('metalhit'),
 'explosion':u('explosion'),'fire_burst':u('flame'),'body_fall':u('thud'),'gas_release':u('gas'),
 'door':u('door creak'),'lock':u('lock door gunmech'),'crate':u('container lock door'),'pickup':u('metalhit smallmetal container'),'coins':u('smallmetal'),'cloth':u('cloth'),'page':u('page'),'pen':u('writing'),
 'eat':u('eat'),'drink':u('drink'),'bandage':u('tear cloth'),'pills':u('rattle'),'tool_ratchet':u('ratchet'),'switch':u('click'),'spark':u('spark'),
 'dog_growl':u('growl'),'dog_bark':u('bark'),'dog_hurt':u('whimper'),
 'machine_step':u('metalhit metalcrash servo'),'machine_hurt':u('metalhit metalcrash spark'),'machine_down':u('metalcrash servo'),'machine_alert':u('alarm'),'trap_snap':u('metalhit container'),
 'spot_crow':u('crow'),'spot_gull':u('gull'),'spot_hawk':u('hawk'),'spot_owl':u('owl'),'spot_goat':u('goat'),'spot_coyote':u('howl'),'spot_dog_far':u('farbark bark'),'spot_thunder':u('thunder'),'spot_gust':u('wind'),
 'spot_creak':u('creak'),'spot_train_far':u('trainhorn'),'spot_hammer_far':u('hammer'),'spot_bell_far':u('bell'),'spot_drip':u('drip'),'spot_rockfall':u('rocks'),
 'bed_wind':u('wind'),'bed_snow_wind':u('wind'),'bed_dust_storm':u('wind'),'bed_pines':u('wind'),'bed_shore':u('waves'),'bed_marsh':u('marsh'),'bed_river':u('stream'),'bed_dam':u('stream'),'bed_rain':u('rain'),
 'bed_insects_night':u('cricket'),'bed_frogs_night':u('frog'),'bed_city':u('city'),'bed_town_day':u('hammer murmur works'),'bed_town_night':u('village'),'bed_yard':u('works'),
 'bed_room_people':u('murmur'),'bed_room_wood':u('room creak wind'),'bed_room_deep':u('drip'),'bed_room_machines':u('fan'),
 'loop_fire':u('fire'),'loop_generator':u('engine'),'loop_engine':u('engine'),'loop_stream':u('stream'),'loop_neon':u('hum'),'loop_fan':u('fan'),'loop_saw':u('saw'),'loop_steam':u('gas'),'loop_radio_static':u('static'),
 'step':u('step'),
 'ui_tap':u('tap click'),'ui_back':u('page whoosh cloth'),'ui_confirm':u('tap thud click'),'ui_deny':u('tap thud'),'ui_open':u('page'),'ui_close':u('page thud'),'ui_quest':u('writing'),'ui_lead':u('page click'),'ui_level':u('bell smallmetal'),'ui_save':u('container tap click'),
 'mus':u('music'),'sting':u('music')}                # music: the tagger's Music score itself, 0.5 or more, and no speech tag over 0.3
def use(name):
    k=max((p for p in USES if name.startswith(p)),key=len); return k,USES[k]
FAMILY=(('shots','shot_'),('reloads and mechanism','reload dry_fire shell draw_weapon'),('blows','hit_ swing throw armour_hit body_fall trap_snap'),('rounds past','whizz ricochet'),('blasts and gas','explosion fire_burst gas_release spark'),
 ('steps','step_'),('beds','bed_'),('loops','loop_'),('spots','spot_'),('dogs and machines','dog_ machine_'),('doors and things','door lock crate pickup coins cloth page pen eat drink bandage pills tool switch'),('ui','ui_'),('music','mus_ sting_'))
def family(n): return next(f for f,p in FAMILY if n.startswith(tuple(p.split())))
