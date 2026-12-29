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
**What it shows.** (1) A cliff: seven people have 27 % of all that is said; 12 adversaries have a fifth to a quarter of a companion's words each. (2) Of the 397, 306 have one conversation, and 221 have only one or two ways of opening. (3) The world hardly notices who one is: 30 people react to where the player comes from, 53 to somebody's death. (4) Love is thin: beside some 1,000 to 1,500 words in three of the four (a rough reading of the scenes that ask for it), and affection moves at ten points in the whole game. (5) Three of the 12 adversaries are talked to once. (6) A trader is a shop with a greeting. **What is strong:** the seven companions cut in at some 2,000 places in other people's talk, and their approval moves at some 2,600.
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
