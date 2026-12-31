# THE SECOND FACE — instructions for Claude sessions

Original isometric turn-based post-apocalyptic RPG. Being ported to Unity 6 (URP, C#) from the TypeScript + three.js original (see `docs/PORT.md`).
The full brief is `docs/BRIEF.md`. Design: `docs/DESIGN.md`. Milestones: `docs/ROADMAP.md`.

## 0. RESUME FIRST (usage-limit safety)
Sessions can be cut off at any moment by usage limits. Work is structured so nothing is lost:

1. **On session start, read `docs/PROGRESS.md` before anything else.** It names the current
   milestone, the step in progress, what is done, and the exact next action. Then **`docs/BUILD_PLAN_V1.md`** (the
   binding, prescriptive plan to the v1 app: architecture, phases, the hard parts specified, the verification
   protocol, the pitfall log — follow it exactly), then **`docs/UNITY_PRACTICES.md`** (Unity's own rules for this
   project, with sources — follow them; they override older plan text), then `docs/PORT.md` (the Unity port: conventions, how to build
   and verify) and `docs/UPGRADE.md` (the owner's visual directive, still binding for the port's targets).
2. Work in **small steps** (≤ ~1 hour of work each). After each step:
   - run `npm run check` (typecheck + validate content + tests) when code exists,
   - update `docs/PROGRESS.md` (tick the step, write the next action),
   - `git commit` and `git push origin main` immediately.
3. If a step is large, commit **WIP checkpoints** (`wip: <area> — <what works so far>`) as you go,
   and note in PROGRESS.md what is half-done and how to continue. A WIP commit must still build
   (stub unfinished parts rather than leaving broken code).
4. Never keep important plans only in chat — write them into PROGRESS.md / DESIGN.md / story files.
5. Push retries on network failure: 2s, 4s, 8s, 16s.

6. **An interrupt means "read my message", never "stop the work"** (owner, 2026-11-17, binding). When the owner interrupts
   a turn: read the message, answer it, and carry on. Then, at once and every time, check every background agent
   and job (ListAgents, `ps`, Unity) and relaunch any the interrupt stopped, from where they stood. The owner
   authorises this in advance, for good: never ask first, never stop to wait. Never report a stopped job as running;
   every status report says what actually ran since the last one and the time of the last real progress.

## 1. SPOILER RULE (absolute)
The owner wants to play unspoiled.
- Story truth lives ONLY in `story/` (`STORY_SECRET.md` = owner's original; `STORY_PLAN_SECRET.md` =
  working plan) and in content data under `src/content/`.
- Never reveal plot twists, hidden truths, endings, secret identities, or the contents of those files
  in chat, commit messages, filenames, PROGRESS.md, DESIGN.md, ROADMAP.md, or engine code comments.
- Report story work vaguely ("added the Act 2 archive location and its quest").
- Content files get neutral IDs (`npc_shale_07`, not names that reveal roles/twists).
- Story-sensitive TODOs go in `story/STORY_PLAN_SECRET.md`, never in PROGRESS.md.
- If a decision touching story is needed from the owner, ask it in a spoiler-free way.
- Safe to discuss (owner knows): the Burn (90 years ago), Cistern 9, MOTHER the caretaker computer, the
  dying masked stranger with a photo of the player older in a ruined city dated 41 years ago, the town of
  Shale, Rust Dogs raiders, Tollmen merchant guild, Choir of the Open Sky (gentle-seeming religious
  community), the Ledger (pre-war city AI enforcing old laws). Chapter One ends when the player gets the
  stranger's map.

## 2. Owner decisions (binding)
- Fully original: no Fallout names/IP. Genre conventions only. Add best-practice fun from leading RPGs.
- **No time limits** (owner): no day limits or deadlines of any kind. Nothing fails, expires or resolves behind the
  player's back because days passed. Scheduled events wait for the player (`WorldEventDef.at: { hour, where }`),
  keystone outcomes resolve on story milestones, and only durations are allowed (drills take days, cooldowns, travel).
- **60+ hours = one single playthrough** (not completionist).
- Touch: tap-to-act (tap move, tap target → radial menu, pinch zoom); the camera turns with ONE finger (see the upgrade directive).
- Character creation: **fuller face sculptor** + several aesthetic options (body, skin, hair, scars,
  tattoos, clothing colours, voice-less). The photo in the story uses the player's own face, aged.
- Romance: full, following genre best practice (opt-in, consent-forward, companion-specific, can fail).
- Text only (no voice). No ironman mode, no permanent-companion-death mode toggles.
- Mature themes: full realism, no filter, as long as coherent with a real post-apocalyptic world.
- Economy: rewarding progression, scarcity early — no flood of resources (see DESIGN §Economy).
- Plot is road-tested against common traits of critically lauded RPGs; owner allows changes to the
  original story where it improves it (track them in STORY_PLAN_SECRET.md).
- Live AI dialogue (later): Claude API with the player's own key, browser-side, optional; dialogue trees
  must always work offline.
- Deploy: GitHub Pages via GitHub Actions on push to `main`.
- **Not a Fallout clone in mechanics** (owner, design pass 2): keep the post-apocalyptic, lawless frontier vibe, but
  prefer creative, coherent modern features over Fallout conventions. Avoid trite "who am I really / chosen one"
  story cores. Keep: XP levels + perks, classic turn-based combat. UI: field notebook & map (not a wrist computer).
  No global karma — reputation is local and travels with people.
- **Cyberpunk integration** (owner, design pass 3): fuse cyberpunk themes/tech into the post-apocalypse to be
  distinct from both Fallout and Cyberpunk — rare superhuman bionics (scarcity), a couple of deep surviving
  megacities (Night City-like bastions with lawlessness/corruption and extreme inequality: decadent ultra-rich vs
  destitute), coherent world history first, expansive content-dense map rewarding nonlinear exploration, clever
  transport + fast travel. NPCs need strong visual variance; settlement types must vary. Quality/depth over size.

- **The upgrade directive** (owner, pass 5, 2026-10-27; plan in `docs/UPGRADE.md`, binding): ONE OPEN WORLD, no
  loading screens between places (streamed, one continuous terrain; interiors open instantly) — non-negotiable; the
  visual bar is a modern isometric RPG on a 2026 phone (DOS2 as the aspiration): PBR, real terrain with many surfaces
  and surviving greenery, lit palette (not dark/dusty by default), dense living places; humans that look and move like
  humans (captured motion); no cursive, no farmer's dungarees; names that feel found, not "the [noun]"; conversations
  that progress and never loop; one-finger camera turn on touch; rerolls with real variance; portraits without a wait;
  characters with distinct, rational motives and deep relationships. Content building pauses until U1–U5 are in.
- **Installable app, not a web page** (owner, pass 6, 2026-10-27): the release is an installable app that runs full
  screen (no browser bar) in landscape. Performance is a first-class goal: wherever the game can run faster without
  losing aesthetic or experience, it must, in line with modern mobile best practice.
- **Unity port** (owner decision, 2026-10-28): the game is ported to **Unity 6 LTS (6000.3) with URP**, Android
  first (APK built by CI; iOS when a Mac and Apple account exist). The plan and conventions are in `docs/PORT.md`
  and override the content roadmap until the port reaches parity. The TS/three.js game in `src/` is frozen as the
  reference implementation and the content validator; content data (`src/content/`) stays the source of truth and
  is exported to the Unity project by a tool. No new web features.
- **No anchoring on the web game's graphics** (owner, 2026-10-28): the Unity port maximises graphical quality within
  what a 2026 Android phone runs at a smooth frame rate. The three.js look is not a reference for visuals; where
  assets or textures must be remade or replaced to reach that quality, remake them. The U1–U4 evidence is a floor
  for behaviour and a record of what exists, never a ceiling for how it should look.
- **Redesign on Unity — exhaust the engine** (owner, 2026-10-28, pass 7, binding): "You must exhaust the benefits of
  Unity engine given the amount of effort it takes. We are now aiming for a much higher, overhauled standard in
  aesthetic, but also functionality. IT MUST BE the highest aesthetic + functionality standard possible (DOS2 / BG3 /
  Cyberpunk are aspirational benchmarks — obviously full achievement of the aspiration is not possible on mobile),
  subject to the constraint that it must run on a modern Android phone, and Android is the primary console
  targeted. Do not anchor on the web game, because that will waste the potential of Unity. Keep only the
  narrative/thematic elements and redesign a new game with new textures and assets (created or existing, whichever
  is best for our design)." What is kept and what is redesigned is set out in `docs/PORT.md` §1; the standard and
  the asset strategy in §4. The web game is neither a visual nor a design reference any more; its rules live on only
  where the narrative content depends on them (checks, flags, quests), and even those are open to redesign.
- **v1 is the complete game** (owner, 2026-10-28, binding): v1 is not "the content written so far" but the whole story
  to every ending, at the Unity standard, as the installable Android app, 60+ hours in one playthrough. The order and
  phases (P9–P13 after the systems) are in `docs/BUILD_PLAN_V1.md` §1 and §5. Restated 2026-12-29: "i need to be able to play full game. not just sallow": no region is handed over
  alone, and the build does not wait for the owner to play a part of it.
- **Wardrobe is lore-bound** (owner, 2026-10-28, binding): every clothing asset must be consistent with this world —
  post-apocalyptic, cyberpunk, anarchistic: salvaged, re-dyed, patched, layered, taped and rigged; clean synthetics and
  lit trims only on the megacity rich; no prints, logos, modern fashion, costume or uniform-as-such. Found garment
  meshes may be used for their silhouette alone and are always re-textured by our pipeline (`docs/DESIGN_UNITY.md` §4).
- **Hair and grooming are gritty and functional** (owner, 2026-10-28, binding): shaved or buzzed, cropped uneven
  as if cut with a knife, tied back, rough buns and work braids, long hair matted under a wrap or hood, balding,
  unkempt beards; dull, dusty, sun-bleached or greying. Never a styled modern cut, never gel or product, never a
  bob, bangs or salon shape. Faces and every other aesthetic choice are weathered and functional too; only the
  megacity's rich are clean, and that is their costume. Implementation: `docs/BUILD_PLAN_V1.md` §6.C.
- **Bodies: real dimorphism and real shape diversity** (owner, 2026-10-29, binding): sexual dimorphism as pronounced as
  in real life (stature, shoulders against hips, waist, neck, hands and feet, jaw and brow), and the real spread of
  shapes (lean, wiry, stocky, broad, pear, barrel, long- or short-legged, tall and short), skewing slimmer than today's
  real world because life here is hard: heavy bodies are rare and belong to the comfortable (merchants, the megacity's
  rich). Implementation: `docs/BUILD_PLAN_V1.md` §6.B (people).
- **Bodies vary as widely as in life, and nothing clips** (owner, 2026-10-29, binding): beyond dimorphism, women vary in
  breast and buttock size and shape, men in height, build and muscle tone, as widely as real people do (still skewing
  slim, per the rule above); arms, hands and clothing never sink into a body in any pose or motion.
- **A cast for the whole game** (owner, 2026-10-29, binding): a first batch of bodies is not the cast. Every named
  character has a body of their own, and every place is peopled with characters of varying functions, roles and
  importance (who work, guard, trade, beg, idle, travel) so that everywhere feels alive and dynamic, as realism and
  immersion demand over 60+ hours. Implementation: `docs/BUILD_PLAN_V1.md` §6.B (people) and P6.2.
- **Clothes in colour, faces never hidden, cyberpunk in the cut** (owner, 2026-10-30, binding): a crowd of grey is not
  realistic; clothes chosen for function still come in many colours (dyed, faded, mismatched, salvaged from everywhere).
  No full-face coverings, sacks over heads, gas masks worn in town or oversized headsets: they look comical and hide the
  face of the person the player talks to. The wardrobe must read as a futuristic, cyberpunk post-apocalypse, from real
  research into cyberpunk aesthetics (`docs/WARDROBE.md`), still lore-bound by the wardrobe rule above.
- **Women's bodies: not all pears; real breasts** (owner, 2026-10-30, binding): women's figures span the real types
  (straight, hourglass, inverted triangle, apple, pear), not a pear by default; breasts vary in size, shape, spacing and
  lift as real ones do, at realistic scale, and clothes drape over them rather than shrink-wrap.
- **People to the standard of BG3 / Cyberpunk 2077 / KCD2, with the best free assets** (owner, 2026-10-30, pass 8,
  binding): lore-consistent variety of hairstyle, skin tone and facial features, skewed towards attractive combinations;
  faces that cohere as real humans (never a random mix of features), always with eyebrows; sexual dimorphism clear and
  realistic; photorealism as far as a 2026 phone allows (Unity can do more than it does now); people look their age,
  and the population's ages follow a shorter, lore-consistent life expectancy; the pipeline uses the best free resources
  and assets available for Unity game development, chosen by a bake-off with evidence (`docs/PEOPLE_RESEARCH.md`).
- **Looks from archetypes and real-world regularities** (owner, 2026-10-30, pass 9, binding): no random reroll of
  independent features. Faces and bodies come from defined archetypes: coherent, realistic bundles of features that go
  together probabilistically by ancestry, sex, age and build (a woman's big jaw, a muscular man's gaunt face, a black
  man's very thin lips, an Asian woman's blue eyes are each unlikely; those examples are illustrative, not the list). It is
  not stereotyping; it reflects the aesthetic diversity that occurs along those lines in life, for immersion. The catalogue
  of regularities, with sources, is `docs/PEOPLE_RESEARCH.md` §6; the model is Core `Faces` and `Peoples`.
- **Real people or nothing: the plausibility gate** (owner, 2026-10-30, pass 10, binding): no character model is accepted
  unless it coheres with real images and measurements of real people who share its ancestry, sex and age: proportions
  of head, neck, face and body within the real range (ANSUR II, FairFace, published facial norms), each archetype
  defined from real photographs, the real variation within each ancestry (never one face per race), no two people of a
  place alike, beards and hair as hair (never painted blocks or wigs), and grey hair only from 55 (necessary, not
  sufficient) and in step with a face that looks its age. The diagnosis, the gate and the plan: `docs/PEOPLE_REALISM.md`.
- **Hair true to ancestry; no religious dress** (owner, 2026-11-01, binding): a person's hair fits their ancestry (Black
  people have afro-textured hair: cropped, shaved, coils, afros, braids, cornrows, locs, twists; never straight or blonde
  European styles), within the gritty grooming rule above. No religious dress of any kind (hijab, keffiyeh, skullcap and
  the like): it is anachronistic in this world. Many distinct people come from each base by blending and variation
  (shape, hair, skin detail, age), not one face per person. Implementation: `docs/PEOPLE_RESEARCH.md` §7.
- **People are variations off Rocketbox's own bases; no assets from scratch** (owner, 2026-11-01, binding): the only people
  that look human are Rocketbox's own, as shipped (its Black woman Business_Female_01 is the reference). Faces baked from
  photographs (FFHQ-UV) and recoloured faces of other peoples were rejected ("a disfigured alien monster", "a plastic doll").
  Every person is made from a Rocketbox base of their own people, keeping its photographed textures, varied only within
  Rocketbox's look (calibrated sliders, a share of a real individual's proportions, a small tone shift on the base's own
  photograph, hair within the ancestry rules). Never make a face or skin from scratch; never change a people's bases to
  serve another people ("leave other races alone"). Tooling: `tools/unity/people/rb_variations.py`.
- **More faces, one style; the people who matter have their own; the owner's kept faces go in** (owner, 2026-12-29, binding): "yes we must increase variety while retaining consistency in overall aesthetic style across existing and
  generated new additive faces", "the important characters you mention must have unique faces and designs"; "whether you eliminate usage of important characters' faces elsewhere or create new faces (for where we have wrong age/race etc)
  both are valid"; "haircuts for women are also far too homogeneous (ponytail with all hair tied back and ears fully showing)". The target is some 140 faces: every companion, romance and main villain has a face, hair and clothes
  nobody else has; of the rest at most five named people share a face, never two in one town. Women's hair varies in life's way, within the gritty rule above. **The eleven Black faces the owner kept on 2026-11-02 were never put in**
  ("why tf were they not put in the game when we spent hours and hours on them"): the cast's list was made without them. They are the first new faces in. **What the owner keeps goes into `tools/unity/people/data/owner_kept.json` the
  same day with its finished files, and a check fails while anything on it is missing from the game.** Details: `docs/COMPANIONS.md` §2.
- **Black hair in the styles people really wear today; women's hair varied** (owner, 2026-12-29, binding): "black hair needs work", "modern styles are absolutely not reflected"; "haircuts for women are also far too homogeneous". For hair this stands over
  "never a styled modern cut" in the grooming rule above: tapers and fades, short twists, waves, box braids, cornrows, locs, puffs, Bantu knots, naturals, each true to ancestry and kept the way people who live rough keep it. No bob, bangs or salon gloss still holds.
  **Hair is real photographed hair** (owner, 2026-12-29, binding, on the strands our own tool had drawn and grown: "hair is fucking ridiculous"): everybody wears the Rocketbox library's own photographed hair. No drawn, painted or grown hair.
  **And it stays on the head it was photographed on** (owner, 2026-12-29, binding, on hair moved from one head to another: "it is not realistic or harmonious with the faces"; "compare the hair you've made to the hair that came with the faces - it's amateurish"; "skin near
  the hair makes it look like you scalped someone and stuck it gruesomely on the wrong head"; "look at the games we are emulating and how their character models look in terms of hairstyles and how they sit on race appropriate faces"). Nobody wears another head's
  hair: a person who matters is one whole head of the library, face and hair together, that suits their ancestry (or a face the owner kept, with the hair it was kept with), and nobody else in the game wears that head. Tool and who wears what: `tools/unity/people/hair/README.md` (branch `wip/main-faces` until it lands).
  **The benchmark is Cyberpunk, Fallout and other modern and postmodern hair** (owner, 2026-12-29, binding): "cyberpunk and fallout and other modern/postmodern hairstyles are the relevant benchmarks", not fantasy or medieval games; and "compare and qa our hair plus face models against leading games until you really think our characters
  look realistic/plausible. no regression on realism, profress until convergence". Judged in the game's own pictures, side by side, round by round; nothing stays that looks worse than what it replaces. Worn dye with grown-out roots on a person's own photographed hair is allowed where the person would do it; sides shaved by paint are not (tried 2026-12-29: they read as a patch).
  **The library's own haircuts are not the answer** (owner, 2026-12-30, binding, on five of the important people, natural and dyed): "these are middle aged suburban haircuts, not modern or young or cyberpunk/postapocalypse". Dye does not make an office haircut modern. The people need
  other cuts (undercut, mohawk, mullet, shag, buzz, locs, braids, puffs), made by professional hair artists; which source is used is the owner's to decide, and until then no more rounds are spent on recolouring or trimming the library's hair.
  **Who may wear them** (owner, 2026-12-30, binding): "we can still use these professional cuts for wealthier people, older people, people in a formal well to [do] working capacity, but they shouldnt be the end all and be all for everyone": the library's neat office cuts go to the rich, the old and those in formal, well-off work; everybody else wears a rougher or more modern cut.
  **The bar for a new haircut** (owner, 2026-12-30, binding): "new haircuts must be of comparable quality to the existing cuts and to external benchmarks and must be seamless and racially consistent with faces/heads": a cut by a hair artist may go on one of our heads only when it passes
  all of that in the game's own pictures; one failure and the person keeps the hair they have. The five tests: `tools/unity/people/hair/README.md` (branch `wip/main-faces`).
  **Nothing is bought** (owner, 2026-12-30, binding): "i am not paying. you figure out how to render properly using the tools and capabilities available to you": no paid hair and no more proposals of it. The new cuts are made with our own tools and free, freely licensed sources. This stands over "no grown
  hair" above for hair that passes the bar; what does not pass it stays out as before.
  **Study first, then build in the artists' order** (owner, 2026-12-30, binding, on hair made with our own tools: "looks terrible, doesn't sit naturally on heads, hairlines and proportions are all wrong. you need to study proportions and best practices on how to build realistic hairstyles from graphical/game developers before just attempting to brute force it"):
  a haircut starts from references and a skull of real size, then its shape alone in grey from every side, then the hairline, then dense hair, then the strays; no step starts before the one above it holds. The method and its numbers: `tools/unity/people/hair/README.md`, "How a new haircut is made" (branch `wip/main-faces`).
- **The eleven women who can join or be loved are redesigned** (owner, 2026-12-31, binding): "redesign each of these particular females, including race-consistent edits for two of the three black women who change race". Their words on each: "tamsin has a big masculine chin and looks a little like she has an underbite"; "wren and kes look too similar"; "nkechi looks like a male";
  "three black females in a world that's not heavily black is immersion breaking - 1 max" (Kes stays; Wren and Nkechi change people throughout: face, skin, hair and, where it no longer fits, the name); "romance interests should not exceed 45"; "sun-hee doesn't look asian and her thin hair looks like she's balding"; "leila's hair flares out weirdly for how little volume it has";
  "lip size tends to differ between people but are extremely homogeneous among non-black females here"; "bodies are far too homogeneous to be realistic and defeats point of multiple options"; "making all white women blonde is crazy too"; "female height does not vary from 160-180, 180 is extreme and sub 160 exist". Heights barefoot: some 153 to 172 cm, most of them 157 to 167, one at the tall end.
  The brief for each woman and the state of the work: `docs/PROGRESS.md` §0a, "The eleven women".
- **Aesthetics locked; autonomous to v1** (owner, 2026-11-05, binding): "looks good enough apart from lore inconsistent
  outfits. lock in aesthetics and then go fully autonomous into building to v1 complete first version of game. dont stop
  until you have something i can play and test. make sure you review output before you give to me - play as a player and
  as a game reviewer using best practice on game reviewing/testing. dont stop until you have a quality assured v1
  output." The people pipeline as gated (`docs/PEOPLE_QA.md`) is locked: no more face rounds. The outfits are made
  lore-bound (the wardrobe rule) on the locked people. Then the game is built to v1 without waiting on the owner; every
  build is played through as a player and reviewed as a game critic (`docs/QA.md`) before it is handed over.
- **Humans look and move like humans: measured, in game conditions** (owner, 2026-11-05, binding; the upgrade
  directive's rule restated after it was broken: arms held out, feet on tiptoe, the head wrenched round, raised
  shoulders, all passed): every person, in every state the game shows (standing, looking at someone, gestures, turning,
  walking, jogging, sneaking, two people talking), passes the motion and posture gate in `docs/PEOPLE_MOTION.md`:
  limits from real people for the arms, elbows, hands, fingers, shoulders, head, feet, stance, sliding feet, strides and
  clipping, measured every frame on people made by the game's own code with every runtime system on
  (`HumanMotionGateTests`), and every capture reviewed at the game's own cameras, item by item, in writing. A failure is
  S2 and blocks a build. A single measure, a bare idle, a component switched off, a capture from a camera the game does
  not use, or an explanation ("a gesture", "the clip's own pose", "only for a moment") never passes it.
  **The lock** (owner, 2026-11-06, after images were sent with the gate red): while the gate is red, NOTHING with a
  person in it goes to the owner (no image, capture, build or evidence sheet); report progress in words with the failing
  measures named. (Owner, 2026-11-08: "show pics as you go": progress pictures of the work in hand go to the owner while
  the gate is red, each marked with the gate's state; never presented as passing or done.) Clothes are part of "look like humans": garments stand off the body as real clothes do, in order, with
  seams and folds, never padded or rubbery (`docs/PEOPLE_MOTION.md` §2.6). Enforced by `npm run check` and CI
  (`tools/qa/people_gate.mjs` over `docs/qa/gates/motion_gate.json`); a red check is fixed only by making the people pass.
  A verdict counts only for the code it measured (hashed: a stale one is red), green only over the whole cast (never
  the quick ten); every report to the owner starts with the gate's state (`npm run people-gate`) and never calls people
  work done while it is not green (`docs/PEOPLE_MOTION.md` §1.9). **The waiver policy** (owner, 2026-11-18: "adopt the
  waiver policy", replacing "no commit may make any measure worse"): integrate often, as studios do; never hold a large
  batch uncommitted. A batch commits on a whole-cast verdict of its own tree when (1) the total failing cells fall,
  overall and within the everyday states; (2) every key worse than the last verdict is listed in
  `docs/qa/gates/motion_waivers.json` (key, before, after, cause or "unknown", the fix item), which the check enforces:
  an unlisted worse key fails; (3) a waived key ratchets from its new value and must be back at or below its
  pre-waiver value within two batches, or the next batch is blocked; (4) tests, the build and CI stay green.
- **Overhead, always** (owner, 2026-11-05, binding: "i told you to make an overhead game like bg3/divinity original
  sin"): play is seen from above as in DOS2 and BG3's exploration view. Exploring, combat and conversations all keep
  the overhead game camera (the rig's pitch, 35-62°); a conversation eases the camera closer over the two people and
  frames them beside the page, and never drops to eye level or cuts to over-the-shoulder shots. Only photo mode,
  character creation and portraits use other views. **Amended** (owner, 2026-12-29, binding: "you should be able to see things in distance if you rotate camera view"; "it should be like how runescape is on mobile where
  you can drag and pinch to change angles"): the overhead view stays the one the game opens with and chooses by itself, but the player's own hand may change it at any time, exploring, in a fight or in a conversation: one finger drags it round and tilts it, down to
  the skyline outdoors, two fingers pinch it nearer and farther, and it stays where they leave it. The zoom goes "in and out to some reasonable best practice extent" (owner, 2026-12-29): 6.5 to 45 m outdoors, `docs/OPEN_WORLD.md` §4a. The 35-62° above bind the game's own choice of view, no longer the player's. Details: `docs/OPEN_WORLD.md` §4a.
- **Combat to the standard of the leading turn-based RPGs** (owner, 2026-11-17, binding: "combat ai and animations must
  be smooth and in line with leading turn based rpgs in playability/qol/strategic requirements"): the fight plays,
  reads and thinks like BG3, DOS2, XCOM 2 and Wasteland 3 at their best: smooth captured animation for every combat
  action (move, take cover, aim, fire, melee, throw, reload, hit, fall, rise) with weapons in hands; the tactical QoL
  those games set (reachable area, path and AP cost, hit chance with its reasons, cover shown, threats shown, quick
  turns, a clear turn order, nothing hidden); real strategic depth (cover, flanking, height, stances, overwatch,
  throwables and surfaces, called shots, status effects, morale); an AI that uses all of it by type and never plays
  stupid. The checklist, its tests and the status are `docs/COMBAT.md`; combat's people pass the motion gate like
  everyone else. **Root causes, never iterations** (owner, 2026-11-17): every combat-animation failure is first traced to its
  cause with evidence (the clip on its own actor against the same measure, then retarget, runtime, prop and state machine),
  and each cause is removed once at its source; no rounds of tuning symptoms (`docs/COMBAT_ROOT_CAUSE.md`).
- **Enemy combat AI comes first in combat** (owner, 2026-12-29, binding: "enemy combat ai is hugely important. you cannot gloss over this"): and "enemy ai must be heterogeneous reflecting the nature of the character involved in combat and must be intelligently designed with hierarchical/cascading logic that is coherent and realistic and aligned with combat ai design in other leading turn based games"; "aim and proficiency with weapons and the types of weapons they have should vary based on npc's profile":
  opponents plan whole turns, fight together, use every tool and move by who they are, and never waste a turn. A row is "done" only when it is seen to work
  with the people who are really in the game, not with invented test squads. The audit, the design and its tests: `docs/COMBAT_AI.md`, which stands over `docs/COMBAT.md` D1 to D5.
- **The open world must be improved** (owner, 2026-12-29, binding: "previously it was just sparse rectangular areas we could navigate from one to the other, like really old games"; "open world must be improved"):
  one continuous landscape without loading screens is not enough. The land between places is lived in and worth walking (people on the roads, meetings on foot and not only on a journey by the map, animals, things to
  find), and a place grows out of its land instead of standing on it as a rectangle. It is part of v1. What is missing and how it is measured: `docs/PROGRESS.md` §0a, item 8.
  **Agreed** (owner, 2026-12-29: "sure"): the long stretches are crossed mainly on the map, with encounters, and the work goes into the land round the towns; the world stays continuous and can be walked everywhere. Details: `docs/OPEN_WORLD.md` §2a.
  **Shrunk and filled at once** (owner, 2026-12-29, binding): "it is far too sparse"; "shrink it to some extent (in an efficient way that repurposes the elements we have built already ...) and then to concurrently add more of the things that we are lacking in terms of density". The plan: `docs/OPEN_WORLD.md` §2e. "This game will incrementally add content over time" (owner, 2026-12-29): the room for it is kept at the edges, §2f. All the work on the open world and immersion "should be done together not spaced" (owner, 2026-12-29): one block over the whole map, §2g.
  **Places are real locations, not floors with things on them** (owner, 2026-12-29, binding): "all of your spaces/areas look like blank rectangular floors [with] some random assortment of objects"; "cities have roads of various sizes and walkways and alleyways and open spaces etc, high density of buildings and people, twists and turns"; a wealthy city has "public green spaces, grandiose buildings, [well maintained] roads, residential districts vs commercial areas", a poor town "messier dirt footpaths and shabbier buildings", "natural spaces have winding paths, sparse buildings/people". And at a phone's cost: "simply stuffing more and more visually demanding objects is not efficient and poses [quality of life] risks". The method: `docs/OPEN_WORLD.md` §2i.
  **Buildings belong to this world, look grown-up and fit people** (owner, 2026-12-29, binding): "buildings need to look lore consistent, not childish - a big city should have a mix of skyscrapers, luxury buildings, futuristic buildings, and also poorer run down buildings as cities [contain] rich and poor, a rich only suburban city should be more homogeneous"; "buildings need to be scaled appropriately to characters too like in bg3". The families, the mix and the measures: `docs/OPEN_WORLD.md` §2j.
  **Not drab, not blocky, of the future** (owner, 2026-12-29, binding): "your pictures look very 1970s and drab and boring and monotonous. you dont [seem] to be accounting for the futuristic element, nor reflecting [architectural] diversity that you really find in cities. everything is blocky".
  **Buildings follow wealth; futuristic is not weird** (owner, 2026-12-29, binding): "futuristic does not just mean make it weird. think of lore consistency - sure wealthier residential and commercial buildings have futuristic shapes/designs (inspired by real modern and conceptual architecture) but for poorer areas, they may resemble modern day architecture with varying levels of dilapidation, or for really poor areas you may get very basic buildings made out of wood where these were structures erected by individuals in the aftermath of various catastrophes/destruction". The levels, where each stands and the rules: `docs/OPEN_WORLD.md` §2l.
  **Places are alive and caused, and clearly better than ATOM's and Fallout 2's** (owner, 2026-12-29, binding): "plausible and immersive environments that feel alive rather than a collection of graphical objects lumped on to a rectangle", checked against real pictures of Cyberpunk, Fallout and BG3 "for spread, themes, diversity", and of "games with worse graphics but still immersive worlds like disco elysium and runescape"; "we need to clearly surpass fallout 2 which is decades old, and ATOM". The card each place starts from, the three tests and where we stand: `docs/OPEN_WORLD.md` §2m.
- **Weapons and loot are distinctive** (owner, 2026-12-29, binding): "weapons and loot must be distinctive and follow established best practices in scaling, proportionate reward to effort/ingenuity, serving different
  roles (some are great for sell value, some support entire playstyles), synergies between items etc"; scaling "as in powerful items coming as the game plays out further with tougher challenges", and
  "it is not just more power later, it is about balancing power scaling". Part of v1. The design and its tests: `docs/ITEMS.md`; the balance of all power, over loot, levels, perks, implants and enemies: `docs/BALANCE.md`.
- **Diverse playstyles are supported** (owner, 2026-12-29, binding: "yes add the support for diverse playstyles too"): fighting, stealth, craft and talking each carry a player through the whole game, with ways of their own through
  the quests. Part of v1. The design and its tests: `docs/PLAYSTYLES.md`.
- **Characters differ as people** (owner, 2026-12-29, binding): diversity "in the sense of different personalities, roles, histories etc", "but in ways that are plausible and coherent with the overall tone of a cyberpunk
  post apocalyptic world". Every difference has a cause in this world; no quirks for their own sake. Part of v1. The design and its tests: `docs/CAST.md`.
- **No cliff in depth** (owner, 2026-12-29, binding): "we cannot have things fall off a cliff in depth, there must be greater immersion and meaningful interactivity built in and dispersed": over all groups of people, all places, all hours and all ways of
  playing. First villains, romances and how people react to the player, rather than more characters. The rule, the targets and the tests: `docs/CAST.md` §9.
- **Nobody is the chosen one; talk is in proportion** (owner, 2026-12-29, binding): no "messiah effect whereby everyone for whatever reason seems to gravitate towards you and be willing to share their most intimate secrets with you": it is "childish and
  unrealistic and inconsistent with the type of world we are creating". "The depth of interactions with different characters should depend on a variety of things like who you are, what commonalities you share with people, your actions, your skills etc and the content of
  what people say to you or tell you about should be proportionate to your relationship with them". Immersion "without bloated filler". The rule, the benchmark and the tests: `docs/CAST.md` §10.
- **Dialogue is what this game excels at** (owner, 2026-12-29, binding): "given we have no voice acting, dialogue is just text, therefore this should be something we can really craft the game to excel on even with it being a mobile game"; "we need reactivity, we need depth, we [need] realism, we need immersion";
  "think not just of games but how the best stories, novels etc piece together dialogue and character development", above all for "potential long term romances, close companions etc"; a phone game "cannot mirror the depth and length of other mediums nor should that be the benchmark". "Make sure dialogue is still suitable for a game, rather than novel length passages in scale", and narration is "not overly duplicative of visual detail": only "things that we cant see in the graphics, like small facial expressions or other details we will not be bothering to animate" (owner, 2026-12-29). "Player needs more ways to respond which should be adaptive to the accumulated characteristics of the player to that point (in skills, attributes, perks, or deeds) and the npc needs more reflexive branching to accommodate genuinely different conversational tones and paths" (owner, 2026-12-29; §9 there). The rules, their sources and the tests: `docs/DIALOGUE.md`; how much people say, and to whom, stays with `docs/CAST.md` §9 and §10.
- **Companions and loves are people with their own reasons** (owner, 2026-12-29, binding): "there must be more potential companions and there must be more potential romances (heterosexual relative to player character only for now)"; they join for reasons that make sense ("temporary protection or financial gain or some initially
  self-serving motivation", a friend growing up, something the player did before), which "evolve progressively", "not world savers and randomly super friendly/keen people"; "romances should not be a strict subset of companions"; not all with "some tragic or super obviously expositioned sympathetic ultimate cause" but "real people with real diversity of traits, good and bad", the better ones met as the
  relationship grows; and they "should have agency instead of always unnaturally deferring to the player character". But "we wouldn't even want to travel with annoying people so even with realistic characters, the potential companions must be positively skewed" (owner, 2026-12-29): good company from the first hour, one small human flaw, never irritating on purpose. "More romance options" as in real life, "making them deep bonds contingent on characters' skills/attributes/deeds and conversational choices" (owner, 2026-12-29; §3a there). 12 companions and 16 loves, the rules and the tests: `docs/COMPANIONS.md`.
- **Side quests and activities worth doing** (owner, 2026-12-29): they pay by effort in money or in learning: "skills can be leveling up attributes/skills or teaching unique things"; activities are
  fun and rewarding from the player's side first, and come out of our own world: not "derivative of fallout and cyberpunk";
  "some can be purely for fun, some can be real world inspired like poker/gambling, some can be mainly for the reward", "a diversity of experiences with mechanics that are engaging and deep and ultimately worthwhile"; "underground cage fighting should be in there as players enjoy brawling".
  Part of v1. The design and its tests: `docs/SIDE_CONTENT.md`.
- **A new origin** (owner, 2026-10-29, binding): the player is NOT a shelter-dweller who ventures out for the first
  time (too derivative of Fallout, to the point of an IP breach). The opening gives the player character a life of
  their own and the people in it, so the player cares about them as much as about the hero, and it builds the world,
  establishes those characters and trains the mechanics at once, on the common denominators of the great openings
  (`docs/OPENINGS.md`). Story specifics live in `story/` only.
- **The game takes place in the USA, in the future** (owner, 2026-12-29, binding: "our game takes place in an area of the usa in the future"): its land, towns, roads and ruins are American. Which part, and how it is drawn: `docs/OPEN_WORLD.md` §2c.
- Visual style (superseded where the upgrade directive says otherwise): orthographic iso camera, rotatable/zoomable.

## 3. Engineering conventions
- Engine code in `src/engine/**`, game content in `src/content/**` (typed TS data modules).
  Adding content must not require engine changes.
- `npm run dev` / `npm run build` / `npm run check` / `npm run validate`.
- Keep mobile budgets: ≤ ~150 draw calls per scene, merged/instanced geometry, texture atlases.
- Save format is versioned with migrations in `src/engine/save/migrations.ts`.
