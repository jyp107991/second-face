# Characters who differ as people: the design (owner, 2026-12-29, binding)

The owner: diversity "in the sense of different personalities, roles, histories etc", and "character differentiation too, but in ways that are plausible and coherent with the overall tone of a cyberpunk post apocalyptic world".
Part of v1. Written while the build is paused; nothing of it is built. Spoiler-free: who anybody is stays in `story/`. Numbers marked (start) are first targets.

## 1. What is there today (game's branch, v1.md V218)
- 566 people, 387 with talk of their own: ten over 5,000 words, 33 over 2,000, the middle one 421, 83 under 200. 89 are named in a quest.
- Seven companions with a written history, voice and story in stages. Behind them about 30 people with real parts; behind those, many who are a trade and an attitude.
- Voices are too alike: of the 60 who say most, the middle eight in ten average 6 to 9 words a sentence. They differ in what they say more than in how.

## 1a. The census: how many, and how deep (2026-12-29; `tools/cast/census.py`, game's branch 054463a2)
The owner: "summary of quantity of characters and average depth of interactions for different groups of characters", "by some mece taxonomy", "then benchmark against other games". Everybody stands in exactly one group, the first that fits from the top. Four test people are left out (§1 counts them).
Words are all that is written for a person, speech and the description round it; one playthrough meets only a part. Minutes are those words at 150 a minute. "Ways" are the kinds of thing one can do with somebody, out of 11: talk, get a quest, trade or be healed, travel together, love, fight, join their side, win trust, be remembered, exchange letters, try a skill on them.

| Group | People | Words each: mean, middle | Minutes, mean | Conversations each | Choices that change something, each | Ways of 11 |
|---|---|---|---|---|---|---|
| 1a Companions who can be loved | 4 | 16,900, 15,100 | 113 | 7.2 | 61 | 7.0 |
| 1b Other companions | 3 | 17,200, 16,200 | 114 | 7.3 | 36 | 5.7 |
| 2a Main adversaries | 12 | 3,800, 2,700 | 25 | 3.3 | 15 | 5.3 |
| 2b Lesser opponents one can talk to | 23 | 680, 530 | 5 | 1.6 | 5 | 3.6 |
| 2c Enemies and guards without talk | 93 | none | 0 | 0 | 0 | 1.0 |
| 3 Other people of the main story | 43 | 2,300, 1,700 | 16 | 2.8 | 8 | 4.2 |
| 4a Givers of side quests | 62 | 880, 800 | 6 | 1.2 | 4 | 3.4 |
| 4b Others who matter in a side quest | 69 | 610, 510 | 4 | 1.1 | 3 | 2.2 |
| 5 Traders and healers, no quest | 48 | 400, 310 | 3 | 1.1 | 1 | 2.5 |
| 6a Residents with a talk | 133 | 300, 250 | 2 | 1.1 | 1 | 1.6 |
| 6b Residents with remarks only | 72 | none | 0 | 0 | 0 | 0 |
| **All with a name or a post** | **562** | 397 talk: 1,100, 460 | 7 | | | |

Beside them 457 nameless passers-by. Lovers outside the party: none. Overlaps: 58 people trade in all and 68 trade or heal; 100 people give a quest, in all groups.
**What it shows.** (1) A cliff: seven people have 27 % of all that is said; 12 adversaries have a fifth to a quarter of a companion's words each. (2) Of the 397, 306 have one conversation, and 221 have only one or two ways of opening. (3) The world hardly notices who one is: 30 people react to where the player comes from, 53 to somebody's death. (Corrected the same day: 302 do react to at least one thing done elsewhere, but the smaller the person, the fewer: §9a.) (4) Love is thin: beside some 1,000 to 1,500 words in three of the four (a rough reading of the scenes that ask for it), and affection moves at ten points in the whole game. (5) Three of the 12 adversaries are talked to once. (6) A trader is a shop with a greeting. **What is strong:** the seven companions cut in at some 2,000 places in other people's talk, and their approval moves at some 2,600.
**How sure.** Words and counts are read from the data. Who is a main adversary is the builder's judgement (`story/CAST_GROUPS_SECRET.json`). Half of all told text is the narrator's (433,000 words), of which only 21,000 quoted words could be given to a person, so people in group scenes are somewhat undercounted.

**Beside other games** (published or fan-counted; search summaries unless marked read; blanks were not found)
| | Companions | Can be loved | People with lines | Traders | Script |
|---|---|---|---|---|---|
| **Ours** | 7 | 4 | 397 | 58 | 0.95 M words with the player's lines |
| Baldur's Gate 3 | 10 [a] | 8 [b, read] | 1,900 to 2,070 [c] | about 90 [d, read, counted by us] | 173,642 lines, 237 h [e, read] |
| Divinity: Original Sin 2 | 6 [f, read] | | 1,200 [g] | | 1 M words, 74,000 lines [g] |
| Fallout: New Vegas | 8 [h] | | | | 65,000 lines [i] |
| Fallout 2 | 14 [j, read] | | | | |
| Wasteland 3 | 8 [k, read] | | | | |
| ATOM RPG | 5, one a dog [l, read] | | 450 and more [m] | | |
| Disco Elysium | | | up to 284, counts differ [n] | | 1 M words and more [n] |
| Cyberpunk 2077 | | 4 [o] | | | |

Depth is published almost nowhere. The one firm pair: in Baldur's Gate 3 the two who say most have 13 and 12.5 hours of recorded lines [e]; ours have 1.3 to 2.9 hours, 1.9 on average, about a seventh. (Theirs hold shouts in fights and many versions of one line, so the true gap is smaller, but not small.) An average person with lines is level: about 7 minutes in both. Per head we are also above Original Sin 2 (1,100 words against some 830). So we are not short of words; they stand in the wrong places, and too few of them answer to what the player did.

[a] https://game8.co/games/BG3/archives/419773 [b] https://bg3.wiki/wiki/Romance [c] https://www.pcgamer.com/baldurs-gate-3-tool-discovers-theres-around-1888-characters-with-dialogue-in-the-gamethough-justice-for-karlach-was-actually-the-main-reason-it-was-made , https://www.gamepressure.com/newsroom/236-hours-55-minutes-and-45-seconds-baldurs-gate-3s-dubbing-scale/ze8ada [d] https://bg3.wiki/wiki/List_of_traders [e] https://mein-mmo.de/en/wie-viel-dialog-befindet-sich-in-baldurs-gate-3-und-wer-spricht-am-meisten,1541431 [f] https://en.wikipedia.org/wiki/Divinity:_Original_Sin_II [g] https://wccftech.com/divinity-original-sin-ii-fully-voiced-lines/ [h] https://game8.co/games/Fallout-New-Vegas/archives/455486 [i] https://pcinvasion.com/fallout-new-vegas-will-have-65000-lines-of-dialogue [j] https://en.wikipedia.org/wiki/Fallout_2 [k] https://wasteland3.wiki.fextralife.com/Companions [l] https://www.gamepressure.com/atom-rpg/what-are-companions-available-in-game/z0bc7d [m] https://dev.gamebanshee.com/news/atom-rpg-released [n] https://www.pcgamer.com/disco-elysium-is-getting-even-more-political , https://shacknews.com/article/115044/disco-elysium-voice-actors-and-cast [o] https://www.pcgamer.com/au/cyberpunk-2077-romance-options

## 2. The rule: every difference has a cause in this world
A trait is allowed only if it follows from how that person has had to live (`docs/WORLD.md`): what feeds them, who holds their debt, whose law they live under, what they lost, what is in their body, how they learned to speak.
**Not allowed:** quirks for their own sake, catchphrases, accents spelled out, jokes while in danger, today's internet talk, a villain without a reason, an illness or an implant used as a personality, people who tell a stranger their
wounds unasked. Humour is dry and comes from the work. The world's slang is used sparingly and is clear from the sentence.

## 3. Where ways of speaking come from (a starting point, never one voice for a whole group)
| Life | What it does to how they talk |
|---|---|
| Tollmen | amounts, dates, who owes; courteous; never says no, says what it costs |
| Well towns | water and weather first; hospitality, then the matter; accuses sideways, because everyone will meet again |
| The Line and the rail halts | short; says an order back; time by trains |
| Wheel-born | long, by way of kin and roads; distance in days; no word for home |
| Meridian's lower city | careful, unfinished, as people talk under cameras; quotes a rule to hide behind it |
| The Crown | long easy sentences; money is never named |
| The Concern's staff | licences and passives: things "are declined", nobody declines them |
| The Skirts | shifts and quotas; jokes about the company, quietly |
| Shelter-born | technical, exact, pictures from indoors; the sky is still a subject |
| Heavy chrome | fewer words for feeling, more for measure, by degrees and with the Drift, never as a robot |
Each person then departs from their group by their own history: the clerk who was once a debtor, the guard who cannot read the sheet they enforce.

## 4. What every person of weight has (about 30 main and 50 lesser ones, start)
1. **A history:** two or three facts that happened to them, at least one of which somebody else can tell differently.
2. **A want** they act on now, and something they will not do for it.
3. **A tie** to another named person: debt, kin, grudge, love, a shared silence. No one of the 80 stands alone.
4. **A contradiction** that is human: the generous one who keeps count, the coward who stayed.
5. **A way of speaking** with three marks: length and shape of sentence, what they reach for to compare, what they avoid saying.
6. **It shows in play, not only in talk:** what moves them (a debt, a fact, a kindness, a threat; the wrong one fails), what they sell or refuse to, where they are at night, when they run and when they stand.
Lesser people get this in a few lines, not a speech: one thing they want, one tie, one thing they do that the player can see.

## 5. Roles across the whole, so that no type is worn out
- Among the 80, no two share both a trade and a temper; counted by a table, not by feeling.
- Too many today are guards, labourers and company people. New weight goes to those whose work this world makes: water keepers, debt collectors, chrome-smiths, grave diggers, signal hands, midwives, forgers of papers, machine herders,
  ration cooks, go-betweens, scavengers' children grown old.
- Good and bad sit on every side: each power has somebody decent in it and somebody who should not have been given a key.

## 6. What does not change
The plot, the endings, flags, checks, rewards, names and ids. This is a pass over how people speak and what they carry, and new small scenes for the lesser ones; the owner's word of 2026-12-28 (no rewriting of dialogue) held for the
terms' work and gives way here only. The rules on looks, dress and the locked people stand.

## 7. Proven, or not done
1. Every one of the 80 has a sheet with the six points in `story/`, each cause pointing at its passage in `docs/WORLD.md`; a check reads that all are there and that every tie names somebody who exists.
2. Speech told apart from telling and measured for each main person: average sentence length over the middle eight in ten from 5 to 14 words or wider (start; 6 to 9 today), and no two main people alike in all marks.
3. **Blind reading:** lines with names and places taken out, given to a reader who has not seen the sheets, five people to choose from: four in five right (start). A person's reading counts above a machine's.
4. A diff shows that no flag, check, effect or id has moved.
5. Read aloud, scene by scene, against §2's list of what is not allowed.

## 8. Order of work
The table of the 80 and the sheets; the companions' voices checked first, since they are heard most; the 30 act by act; the 50 with their ties and small scenes; the blind reading after each act, not at the end.

## 9. No cliff: depth and things to do, spread over everybody (owner, 2026-12-29, binding)
The owner: "in general we cannot have things fall off a cliff in depth, there must be greater immersion and meaningful interactivity built in and dispersed". §10 (talk in proportion) stands over it. It stands over §4 and §6 where they differ: new meetings, scenes and ends are written; the plot's course, the endings, ids and what is written already stay. Nothing of it is built. Public numbers only; who and what is in `story/`.

### 9a. Why it falls off today
- What the player does is written down and seldom used. Talks write 273 different memories into 78 people; 17 are read again, by 6 people. 214 different pieces of news go round between towns; talks ask for news in 13 places.
- Through the story's own marks people do notice things done elsewhere: 302 of the 397. But a companion knows some 55 such things, a main adversary 30, a giver of a side quest 5, a trader 2, a resident 1.
- 136 of the 397 have a talk in which nothing changes anything. All 1,384 remarks are fixed: they are the same on the first day and the last.
- It is uneven over the map too. The share of a place's people with three or more things that matter goes from 14 to 60 %; Meridian, the biggest place, has 20.

### 9b. The rule
**Something matters** if it gives the player what they can use (a thing, a price, a skill, a fact, a way in, a hand in a fight), or changes what somebody does later, or is brought up later by somebody. A long tale that does none of this does not count, however well told.
1. **By group:** in things that matter, no group has less than half of the group above it.
2. **By person:** everybody who talks has at least one thing that matters, and nobody has less than half of their group's mean. Whoever is tapped answers.
3. **By place:** in every place at least two people in five have three or more; Meridian's districts are counted one by one.
4. **By hour and way of playing:** in every hour of play somebody brings up something the player did, and fighting, stealth, craft and talk each find people for whom they matter (`PLAYSTYLES.md`).

**The words in the last column are replaced by the table of §10h.**

| Group | Things that matter, each: today, goal | Meetings, each: today, goal | Words added, each |
|---|---|---|---|
| Companions who can be loved (4) | 61, 65 | 7, 9 | 5,000 |
| Other companions (3) | 36, 50 | 7, 8 | 1,500 |
| Main adversaries (12) | 15, 28 | 3, 5 | 3,500 |
| Main story, others (43) | 8, 15 | 3, 4 | 600 |
| Givers of side quests (62) | 4, 9 | 1, 2 or 3 | 600 |
| Lesser opponents (23) | 5, 8 | 2, 2 | 300 |
| Others in side quests (69) | 3, 5 | 1, 2 | 300 |
| Traders and healers (48) | 1, 5 | 1, 2 | 400 |
| Residents with a talk (133) | 1, 3 | 1, 2 | 200 |
| Residents with remarks only (72) | 0, 2 | 0, 1 | 120 |
| Enemies and guards (93) | 0, 1 | shared lines | 5,000 in all |

Together some 240,000 words, a quarter more than there are, two loves outside the party (9e), the noticing (9c) and people with each other (9i) included. All numbers are first targets.

### 9c. People notice (everybody; first, because it lifts all groups at once)
Greetings and remarks get conditions, and the one that fits the moment most closely is said, once; the plain ones stay as what is left. Valve's games and Hades work on this principle [p][q], Disco Elysium does it with small things on a large scale [r].
- First what is there already: the 273 memories, the 214 pieces of news, trust, standing, where the player comes from, who travels with them. Then some 150 deeds, small ones too: a debt paid for a stranger, a theft in the next street, coming back hurt, wearing what belonged to somebody.
- **They can only know what they could know:** they saw it, somebody who was there told them, or the news has reached the town (the game keeps count of that already).
- At most one such line in a talk, never a list of the player's deeds. People have their own day: at least half of what they say is about that.
- It shows in what they do too: a door left open, a price, a hand on a holster, a seat offered.

### 9d. Main adversaries: somebody one knows before they are an enemy
Each is met at least four times: on business before there is enmity; after the player has cost or helped them; when they want something from the player; and at the reckoning, with at least two ends besides killing. In between their hand is felt through people, letters and prices. Each has a second plan for when the first is spoiled, so that spoiling it is seen. Each is right about something. They come when the player's story brings them, never by the calendar.

### 9e. Love
**Who, how many and with what will of their own: `COMPANIONS.md` (12 companions, 10 loves), which stands over this.**
- Five steps, each played and not only told: noticing; something shared that costs one of them something; a real disagreement; a decision; a life together after it. It grows from what the two have done, never from gifts. It can cool, fail and be mended, and the other one acts of their own accord: comes to the fire, stays away, asks.
- Affection moves at ten places in the whole game today; at least 25 for each of the four. Others notice, and take sides.
- **Two loves outside the party,** people who are in the game already and have a life and work where they live: three to four meetings each, an end of their own. Opt-in as always.

### 9f. The end of a quest is not the end of a person
Every giver, and everybody a quest changed, has a second meeting in which one sees and hears what came of it, good or bad, and something small that follows from it: a favour, a warning, a debt, a door.

### 9g. Traders and residents: one want, one tie, one use
- **Trader:** one thing nobody else has, one favour they ask, one thing they will not sell or not to everybody, and what they hear over the counter. Prices follow how one stands with them.
- **Resident:** something they want, somebody they are tied to, and one use: teaches, guides, vouches, hides one, lends, warns, buys what others will not, sits down to a game (`SIDE_CONTENT.md`). It comes out of their work and place (§2, §3), so no two in a place have the same.
- **Ask, show, pay, press:** with anybody, but offered only when that person has something to say about what the player knows or carries. No empty choices.

### 9h. Enemies and guards
One can speak before a fight, pay, bluff, name who sent one, let them give up, and meet again somebody one has spared (with `COMBAT_AI.md`). Guards go by the drawn weapon, the hour, the pass and the company, in lines shared by post and not by person.

### 9i. People have each other
- Some 60 pairs who are tied (debt, kin, grudge, love) have a short exchange one can walk in on: a quarrel, a meal, a debt called in. Two to four lines, once, and the player may step in where it matters. Nothing of the kind was found in the game today.
- Companions begin talks themselves: on the road, about a place, about each other, about what the player has just done; some 40 such lines each.
- Consequences are lived: somebody moves away, shuts the shop, takes another's post, comes looking for the player.

### 9j. The builder's own hostile reading (no other reviewer has seen it)
| Danger | Answer |
|---|---|
| A quarter more words is a quarter more filler | Counted are things that matter, not words. The words above are ceilings; a talk that does its work in fewer is done |
| Everybody talks about the player: false in another way | 9c's limits: only what they could know, one a talk, half of the talk their own |
| One hand writes 400 people | The sheets (§4) and the blind reading (§7.3) come before the lines |
| More branches, more broken stories | What people notice never sets a mark the plot reads; only 9d to 9f touch quests, and those are walked again by the sixteen simulated players |
| Half of it arrives | Every group is raised a step before any is raised two. If it has to be shorter, all steps are shorter; no group is left out |
| The owner is spoiled by looking at it | The sample below has no story in it |

### 9k. Order (as changed by §10h)
(1) **A sample for the owner:** one trader and one resident of Shale who belong to no story, before and after, to be read or played in ten minutes (made 2026-12-29: `docs/evidence/cast/four_people.html`). If they do not feel like people, the method changes before it is spread. (2) People notice, with what is recorded already. (3) Main adversaries and love. (4) Givers, story people and everybody in a quest: the second meeting. (5) Traders, residents, guards, those who have only remarks, and the pairs of 9i. Written place by place with the place cards (`OPEN_WORLD.md` §2m), so that a place and its people are made together.

### 9l. Proven, or not done
1. `tools/cast/census.py` counts the rule of 9b by group, person and place, and fails when it is broken.
2. The simulated players write down when somebody notices something: at least one an hour in every hour, for each of the four ways of playing.
3. The blind reading of §7.3, with ten residents among those asked about.
4. Somebody who has not written them reads twenty small people and says for each what they want and what they are good for: eighteen right.
5. The owner's word on the sample.

[p] https://cdn.fastly.steamstatic.com/apps/valve/2012/GDC2012_Ruskin_Elan_DynamicDialog.pdf , https://emshort.blog/2012/03/16/gdc-2012-talk-on-dynamic-dialogue/ [q] https://www.gameshub.com/news/features/hades-greg-kasavin-breaks-down-supergiants-unique-approach-to-narrative-262459-2193/ [r] https://gamedeveloper.com/business/understanding-the-meaningless-micro-reactive-and-marvellous-writing-of-i-disco-elysium-i- (search summaries, pages not read)

## 10. Talk in proportion: nobody is the chosen one (owner, 2026-12-29, binding)
How it is written, once it is clear how much is said to whom: `DIALOGUE.md`.
The owner: even top games suffer from "a messiah effect whereby everyone for whatever reason seems to gravitate towards you and be willing to share their most intimate secrets"; "childish and unrealistic and inconsistent with the type of world we are creating". "The depth of interactions with different characters should depend on a variety of things like who you are, what commonalities you share with people, your actions, your skills etc and the content of what people say to you or tell you about should be proportionate to your relationship with them." And: immersion "without bloated filler". Nothing of it is in the game yet; the sample is.

### 10a. What games of different lineages do
| Practice | Where it was found | In ours today |
|---|---|---|
| Who one is changes how one is met (origin, clothes, company, dirt, a drawn weapon) | Arcanum [s], Kingdom Come 1 and 2 [t], Pentiment [u] | where the player comes from matters to 30 of 397 talkers (§1a), clothes to 1 |
| Standing is earned place by place, and low standing means a refusal or a worse price | Kingdom Come [t], Gothic (people who speak for one, no number shown) [v] | 37 of 397 |
| Closeness comes from deeds and time, not from choosing the friendly line | New Vegas (players' reports) [w], Pentiment [u] | trust, affection or approval open or shut something with 17 of 397 |
| The player is nobody at the start, and is told so | Gothic [v] | mostly yes |
| A line on offer is not always wise; people are annoyed and remember it | Pentiment [u] | seldom |
| What is said fits what just happened, and small things count | Valve, Hades, Disco Elysium [p][q][r] | §9a |
| No errand without substance; a dull errand needs a story that carries it | The Witcher 3 [x] | `SIDE_CONTENT.md` |
| Less text at once, more only for those who ask | Pillars of Eternity 2, after the criticism of the first [y] | half of our texts have over 47 words, a third over 60 |

Shared by the party game, the simulation, the narrative game and the action game alike are the first, the third and the sixth. The rest are found in some lineages and are taken because they suit this world.

**The warning.** The companions of Baldur's Gate 3 were so forward at launch because the thresholds were set too low; Larian called it a bug and mended it, and cut back two companions' talk of their old loves [z]. One critic still finds them "too comfortable with the player", with "a complete lack of friction" and "seemingly impossible to just be friends" [aa]. When it was toned down, other players complained [z]: some want to be adored. We follow the owner. ATOM shows the other danger: every guard and drunk has a name and a talk, which is praised, and "long unnecessary dialogue" is what critics hold against it [ab].

**Real people.** Closeness goes from the shallow to the personal by steps, quickly at first and slowly later, and by give and take: who opens and gets nothing back closes again [ac]. The exception is real too: people do tell a stranger things they keep from their friends, most of all one they will never see again, and more readily if the stranger tells something first [ad].

### 10b. Our own measure
- A rough word search over what a stranger can reach in a first talk, without trust, standing or a test: 39 of 397 people speak of a lost relative or say something like "I never told anybody". Many of the hits are false. Open praise of the player is rare.
- Thirty first talks drawn at random and their first 150 words read by the builder: about six either tell a stranger a private grief or a crime, or speak as if they had been waiting for the player. That is one in five, and too many.
- The larger fault is the other one: **everybody gets the same talk, whoever they are and whatever they did.** Of 22,279 things the player can say, 298 ask for trust, 211 for standing, 139 for an origin, 145 for a skill or attribute (beside 759 tests of skill), 3 for clothes.
- A mannerism: one text in ten explains a person by a comparison ("the way you ...", "as if ..."). It makes everybody sound like one writer.

### 10c. The rule: four distances
| Distance | How one gets there | What they give | What they keep |
|---|---|---|---|
| **Stranger** | everybody starts here, and most people stay | business, the way, a price, a complaint, a refusal; and as much humor, vanity, nosiness, boasting or flirting as is in them | names of their own people, griefs, secrets, what they think of the powerful |
| **Known** | dealt with once without regret; or somebody vouches; or something in common | their name, opinions, gossip, a small job for plain reasons | what could cost them |
| **Counted on** | did right by them twice, or worked beside them, or kept quiet when it mattered | a favor, a warning, something that would cost them if it got round | what hurts |
| **Close** | time, and something risked on both sides | what hurts, once, in few words, often sideways | nobody tells everything |

0. **Warmth is free, secrets and devotion are earned.** Somebody may be glad of company, funny or taken with the player at first sight; that is not trust. A guarded face is one kind of person, not the measure of realism.
1. **How many are close:** companions and loves; beyond them at most one person in ten, and no single playthrough reaches more than half of those.
2. **What moves somebody** is one or two things opening and one shutting, chosen from who they are: the player's origin and trade; what the two share (work, a place, a loss, a night shift); what they saw or heard the player do; what the player can do for them; how the player looks and carries a weapon; how the player behaves in the talk (pressing shuts, tact opens); the hour and their work. **What opens one shuts another,** so nobody can be liked by all.
3. **Skill notices, it does not unlock hearts.** A bonesetter sees the wrist and is told it is none of their business. What one sees **is** used later: a trait the player notices at the first meeting matters at the last.
4. **The exceptions need a cause one can see:** fever, drink, a death that morning, somebody who will never see the player again, a grief the whole town knows (which others tell). At most one person in twenty, and afterwards they may well be embarrassed and keep away.
5. **People want things from the player for plain reasons:** paid, passing that way, not from here, knows the trade, nobody else is standing there. No "only you", no "I have been waiting for somebody like you", unless the speaker is selling something.
6. **People have others.** They have friends, partners and enemies who matter more to them than the player. Some jobs are gone because somebody else did them. Some people never like the player and are not wrong.
7. **They also want to know.** Who gives nothing gets little: people ask back, remember the answer, notice a lie. They end talks, are busy, are mistaken, or say something that serves them.
8. **Companions** (`COMPANIONS.md`) stay for a reason of their own that is not the player. Each has a line they will not cross and something in the player they never come to like; friendship is a whole road with an end of its own, not a love that was turned down.
9. **The main story** may need somebody to talk sooner than this allows. Then the cause is shown (they are paid, pressed, dying, using the player) or the fact comes another way: a paper, a rumor, a look at the place.
10. **A bad start can be put right** once, if the player is the one who brings it up. And what one gets from people is worth having in play: a way to travel, a road one can avoid, paid work, a skill.

### 10d. No filler
- Every reply gives, changes or shows who somebody is. If it can be cut and nobody would miss it, it is cut.
- Lengths: a passer-by one sentence; everything else by `DIALOGUE.md` §1 (at most 35 words at a tap, 50 before the player can answer), and narration tells only what the picture cannot show (§2 there). What is longer today is shortened when its person is worked on.
- Nobody is made to talk longer to seem deep. A refusal in four words is a full answer, but it is not a reward: where one door shuts, something else about that person stays worth the tap.
- A comparison only where the person speaking would make it.

### 10e. What it changes in §9
- §9b counts what is there in all; besides it, count what **one** player reaches. Goal: with a resident or trader one player sees about half, and two players of different origin and conduct see clearly different halves.
- §9b.2 stands: whoever is tapped answers. A refusal does not count as something that matters.
- §9g's use is given at "known" or "counted on", never to a stranger, except what they sell.

### 10f. The sample, and what it costs
`docs/evidence/cast/four_people.html`, to be played on a phone. Three are written in full, with three meetings each: a guild carter and a sick well hand (both in the game already) and a woman who cuts hair (new). The fourth, an old man on a bench, is how most people of a town would be. None is part of any quest. Four origins; the rifle slung or in the hands.
- It is the second version. The first had two people, and the review (10h) found them alike, thin in what they gave and wrong in nine places. All its nine faults are mended, and a program walked every way through: no dead end, no page without a way on, nobody called by a name the player has not heard.
- One way through one person is 95 to 765 words. Written in all: 1,310, 1,260 and 1,120 words for the three, 130 for the fourth.

### 10g. Proven, or not done
1. `tools/cast/census.py` learns the four distances: what of a personal kind can be reached by a stranger without a cause noted beside it: none.
2. In a run of the simulated players no one of them is close to more than half of those who can be close, and every one of them has been refused, disliked or ignored by somebody they needed.
3. Two simulated players of different origin go through one town; at least one talk in three differs in something that matters.
4. Somebody who has not written them reads thirty first talks drawn at random and marks whoever tells too much or adores: at most one, and with a cause.

### 10h. The hostile review (2026-12-29) and what follows from it
A fresh reviewer (an AI that has not played the game nor read its talks; it had §1a, §9, §10 and the first sample) was asked to attack all of it. Its main points:
- **The sample:** "two decent short stories about the same man. It is more correct than fun." Terse, guarded, little to gain, origins mostly decoration, nine faults of logic.
- **The rule:** right about first meetings, over-corrected as a rule for a game: it would lose what is warm about Baldur's Gate 3 and teach players to stop tapping. Taken up in 10c.0, 10c.3, 10c.10, 10d and 10e.
- **The budget was upside down:** 54,000 new words to traders and residents and 24,500 to the companions, with whom the player spends the sixty hours. And at the sample's depth 181 people cannot be kept apart by one writer; the reviewer guesses 40 to 60 voices can.
- **What nobody would notice:** a second meeting for all 62 givers, 120 words for each of 72 people with remarks only, 60 pairs overheard once, 150 deeds. Reactions that are only a line count less than a price, a door, a seat, somebody missing.
- **Scores, its guess,** out of 10 (sure of Baldur's Gate 3, moderately of the other two, little of ours):

| | Characters | Dialogue | Reactivity | Romance |
|---|---|---|---|---|
| Ours today | 6 | 5 | 4 | 3 |
| The plan at ordinary quality | 6.5 | 5.5 | 6 | 4.5 |
| The plan done very well | 8 | 8 | 8 | 7 |
| ATOM RPG | 6 | 5.5 | 6.5 | 2 |
| Fallout 2 | 7.5 | 7.5 | 8 | 2 |
| Baldur's Gate 3 | 9 | 9 | 9 | 8.5 |

So at ordinary quality the plan is level with ATOM and below Fallout 2 in everything but romance. "Clearly surpass" is met only if it is done very well: fewer people in full, and better.

**The new division of words** (replaces the last column of 9b; the builder's decision, close to the reviewer's proposal):

| Who | Words added | Together |
|---|---|---|
| Companions who can be loved (4) | 12,000 each | 48,000 |
| Other companions (3) | 7,000 each | 21,000 |
| Main adversaries (12) | 6 with 5,500, 6 with 2,000 | 45,000 |
| Main story, others (43) | 500 each | 21,500 |
| Givers of side quests (62) | 20 with 900, 42 with 250 | 28,500 |
| Others in side quests (69) | 150: one thing one can see that came of it | 10,350 |
| Lesser opponents (23) | 250 each | 5,750 |
| Traders and residents (181) | **20 in full, as in the sample, 1,200;** 45 with one turn, 250; 116 with a use or a joke and two greetings that depend on something, 100 | 46,850 |
| Remarks only, and guards | shared by post | 8,000 |
| People notice (9c) | 30 deeds first, not 150 | 6,000 |
| Pairs (9i) | 25, not 60 | 3,000 |

About 244,000, as before; **some 315,000 with the five new companions and four loves with a life of their own (`COMPANIONS.md` §7)**. The floor of 9b stands: everybody who talks is good for something. What is given up is that everybody is deep.
- **The 20 in full** stand on ways every player walks: at least two in each region, six in Meridian. With the companions, the adversaries and the 20 givers that is some 60 voices, the upper end of what can be kept apart. No two of the 20 in one region share a way of speaking.
- **Each of them pays off in play:** one decision that costs something, one thing gained that is used later, the origin mattering at the last meeting, a way back from a bad start.
- **Loves outside the party** (now four, two for each sex: `COMPANIONS.md`) are written with their places.
- **The order** is now: people notice; companions and adversaries (they are met everywhere); then place by place, all the people of a place at once.
- **Tests:** a cause noted by the writer proves nothing by itself, so 10g.4 is done by a fresh reader after every 20 people, who also names voices that sound alike and says who was fun. A program checks every talk for what was wrong in the first sample: names nobody has given, promises that vanish, goods sold that are not for sale, buttons that do something else than they say.

[s] https://lilura1.blogspot.com/2020/07/What-is-the-best-reactive-RPG-on-the-PC-platform-Which-RPG-has-the-most-reactivity-all-time-best-top-10.html [t] https://sportskeeda.com/esports/how-increase-reputation-kingdom-come-deliverance-2 , https://shacknews.com/article/103334/kingdom-come-deliverance---how-to-clean-blood-off-weaponsclothing [u] https://digitaltrends.com/gaming/pentiment-interview-alec-frey-choice (read), https://www.thegamer.com/interview-obsidian-josh-sawyer-pentiment/ [v] https://www.escapistmagazine.com/gothic-you-are-not-special/ , https://www.gamebanshee.com/kud4f [w] https://steamcommunity.com/app/22380/discussions/0/2692512878712215588 (players, not the makers) [x] https://mcvuk.com/the-witcher-3-quest-designers-talk-balancing-story-with-gameplay-and-declaring-war-on-fetch-quests/ [y] https://www.pcgamer.com/pillars-of-eternity-2-narrative-designer-talks-worldbuilding-and-how-to-make-the-text-easier-to-digest [z] https://www.techradar.com/gaming/consoles-pc/baldurs-gate-3-companions-were-so-forward-at-launch-due-to-a-bug-dev-says , https://techradar.com/gaming/consoles-pc/baldurs-gate-3s-wyll-and-gale-talked-too-much-about-their-exes-in-early-access-so-larian-made-changes (read), https://dexerto.com/baldurs-gate/baldurs-gate-3-players-divided-over-romance-being-nerfed-in-latest-update-2335389 [aa] https://comicbook.com/gaming/feature/baldurs-gate-3-has-a-companion-problem-and-its-ruining-the-game-for-me/ (read) [ab] https://rpgcodex.net/article.php?id=11080 , https://www.pocketgamer.com/articles/083256/atom-rpg-review/ [ac] https://en.wikipedia.org/wiki/Social_penetration_theory , https://en.wikipedia.org/wiki/Self-disclosure [ad] https://www.psychologytoday.com/gb/blog/consequential-strangers/201003/the-paradox-of-fleeting-relationships-in-small-places (search summaries only, unless marked "read")
