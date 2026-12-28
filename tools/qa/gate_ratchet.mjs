// The motion gate's ratchet (docs/PEOPLE_MOTION.md §1.9; CLAUDE.md §2: the waiver policy, owner 2026-11-18), as pure
// functions so `npm run check` runs it (tools/qa/people_gate.mjs) and the tests pin it (tests/people_gate_ratchet.test.ts).

/** A verdict key's set: '' for the standing and walking states, 'combat:<set>' for a fight's ("<measure> combat:<set>"). */
export const setOf = (k) => k.split(' ')[1] ?? '';

/**
 * A verdict's failing cells by measure with each aliased set summed into its baseline's key
 * (motion_gate_inputs.json `aliases`, introduced with combat set v4, 2026-11-18: `combat:strike2` -> `combat:strike`,
 * `combat:dodge` -> `combat:strike`, where the baseline measured them): a state moved to a set of its own is compared, summed with the set it left, against
 * what that set had, never against nothing.
 */
export function fold(byMeasure, aliases = {}) {
  const out = {};
  for (const [k, n] of Object.entries(byMeasure ?? {})) {
    let key = k;
    for (const [from, to] of Object.entries(aliases)) if (k.endsWith(' ' + from)) key = k.slice(0, k.length - from.length) + to;
    out[key] = (out[key] ?? 0) + n;
  }
  return out;
}

/** Whether the verdict before measured every set this one does: the same measures' code measures the same sets. */
export const allBefore = (before, verdict) => !!before?.measures && before.measures === verdict?.measures;

/**
 * The keys a new verdict makes worse than the one it replaces, `{ key, was, now }` each (failing cells, folded), when both
 * measured the same set. Compared whether or not the gate's own code changed (a change of the measures' code is no
 * exemption); only a measure named in `spec.remeasured` (made stricter, with its why) is left out, and only while the
 * measures' hash differs. A key whose set the verdict before did not measure at all is not compared (a verdict keeps only the
 * keys that fail, so with the measures' code changed a set of which nothing failed cannot be told from one not measured; with
 * the same code it measured the same sets, and one that was clean is compared as any other: `allBefore`), nor a key of a measure
 * the verdict before did not have (`spec.introduced`, a new measure: its cells are no regression of an old key) while the
 * measures' hash differs: from the first verdict committed on its code it is compared as any other.
 */
export function exempt(before, verdict, spec = {}) {
  const out = new Set();
  if (!before || !verdict || before.measures === verdict.measures) return out;
  for (const m of Object.keys(spec.remeasured ?? {})) out.add(m);
  for (const m of Object.keys(spec.introduced ?? {})) out.add(m);
  return out;
}

export function worse(before, verdict, spec = {}) {
  if (!before || !before.byMeasure || !verdict || !verdict.byMeasure || before.set !== verdict.set) return [];
  const aliases = spec.aliases ?? {};
  const left = exempt(before, verdict, spec);
  const was = fold(before.byMeasure, aliases), now = fold(verdict.byMeasure, aliases);
  const measuredBefore = new Set(Object.keys(was).map(setOf)), all = allBefore(before, verdict);
  const out = [];
  for (const [key, n] of Object.entries(now)) {
    if (!all && !measuredBefore.has(setOf(key))) continue;
    if (left.has(key.split(' ')[0])) continue;
    if (n > (was[key] ?? 0)) out.push({ key, was: was[key] ?? 0, now: n });
  }
  return out;
}

/** The failing cells of a folded verdict, over the sets `sets` holds (all when null): overall, and the everyday states'
 * (the standing, walking and gesture states: keys with no set). */
export function totals(folded, sets = null, left = null) {
  let all = 0, everyday = 0;
  for (const [key, n] of Object.entries(folded)) {
    if (sets && !sets.has(setOf(key))) continue;
    if (left && left.has(key.split(' ')[0])) continue;   // (a new or remeasured measure, while exempt: not counted)
    all += n;
    if (setOf(key) === '') everyday += n;
  }
  return { all, everyday };
}

/**
 * The waiver policy (owner, 2026-11-18, CLAUDE.md §2; docs/PEOPLE_MOTION.md §1.9), replacing "no commit may make any measure
 * worse". A new verdict on the same set as the one it replaces passes when:
 *  1. every key worse than before is listed in `waivers` (docs/qa/gates/motion_waivers.json) with its key, `before` (the
 *     pre-waiver value), `after` (no less than what it is now), a `cause` (or "unknown") and the `fix` item: an unlisted worse
 *     key fails;
 *  2. with any key waived, the failing cells fall, overall and within the everyday states (a total already at nought may stay
 *     there), both counted over the sets the verdict before measured; with no key worse the totals cannot rise;
 *  3. a waived key still above its pre-waiver value two verdicts after the one it was waived on (`since`, that verdict's date)
 *     fails: it must be back within two batches, or the next batch is blocked. `history` holds the dates of the verdicts
 *     there have been (committed, and the new one).
 *  4. a remeasured measure wipes no debt (main's ruling for the measure batch of Q7 and Q8, 2026-12-22): while a measure named in
 *     `spec.remeasured` is left out (the measures' hash differs) and the verdict before has keys of it, the new verdict carries
 *     that measure's reading before, `oldReadings[<measure>]` (its failing cells by key, as byMeasure), and
 *     a. no key of it is worse on the reading before than on the verdict before (a measure batch changes the measure, not people);
 *     b. a waiver on a key of it stays due as it was, judged on the reading before: two verdicts after its `since` and still
 *        over its `before` there, it fails (rule 3 on the new reading holds as well);
 *     c. a waiver whose count on the reading before is at or below its `before` is discharged, by rule and in its row:
 *        `discharged: { on: <the new verdict's date>, old: <that count>, before: <its before then> }`, with `before` and `after`
 *        its count on the new reading and `since` the new verdict's date (the new reading's count is its baseline from then on);
 *        a row due to be discharged and not, or discharged and not due, or discharged with other numbers, fails.
 * Returns `{ problems, worse, totals: { before, now } }`.
 */
export function judge(before, verdict, spec = {}, waivers = [], history = []) {
  const problems = [];
  const bad = worse(before, verdict, spec);
  const aliases = spec.aliases ?? {};
  const was = fold(before?.byMeasure, aliases), now = fold(verdict?.byMeasure, aliases);
  const sets = allBefore(before, verdict) ? null : new Set(Object.keys(was).map(setOf));
  const same = before && verdict && before.byMeasure && verdict.byMeasure && before.set === verdict.set;
  const left = exempt(before, verdict, spec);
  const t = { before: totals(was, null, left), now: totals(now, sets, left) };
  const byKey = new Map((waivers ?? []).map((w) => [w.key, w]));
  for (const b of bad) {
    const w = byKey.get(b.key);
    if (!w) { problems.push(`people made worse: ${b.key} ${b.was} -> ${b.now} failures, not in motion_waivers.json; fix it, revert it, or list it (key, before, after, cause, fix)`); continue; }
    if (typeof w.after !== 'number' || w.after < b.now) problems.push(`waiver ${b.key}: it is at ${b.now}, past the ${w.after} its waiver allows`);
    if (typeof w.before !== 'number' || w.before > b.was) problems.push(`waiver ${b.key}: its pre-waiver value is ${b.was}, not ${w.before}`);
    if (!w.cause || typeof w.cause !== 'string') problems.push(`waiver ${b.key}: no cause (or "unknown")`);
    if (!w.fix || typeof w.fix !== 'string') problems.push(`waiver ${b.key}: no fix item`);
    if (!w.since) problems.push(`waiver ${b.key}: no "since" (the verdict it was waived on)`);
  }
  if (same && bad.length > 0) {
    const fell = (a, b) => b < a || (a === 0 && b === 0);
    if (!fell(t.before.all, t.now.all)) problems.push(`waived keys need the failing cells to fall: ${t.before.all} -> ${t.now.all} overall`);
    if (!fell(t.before.everyday, t.now.everyday)) problems.push(`waived keys need the failing cells to fall: ${t.before.everyday} -> ${t.now.everyday} in the everyday states`);
  }
  for (const w of waivers ?? []) {
    if (!w || !w.key || !w.since) continue;
    const since = (history ?? []).filter((d) => d > w.since).length;
    const at = now[w.key] ?? 0;
    if (since >= 2 && at > (w.before ?? 0)) problems.push(`waiver ${w.key} expired: ${since} verdicts since ${w.since} and still ${at}, over its pre-waiver ${w.before}; the batch is blocked until it is back`);
  }
  if (same) problems.push(...oldReadingProblems(before, verdict, spec, waivers, history, was, now, left));
  return { problems, worse: bad, totals: t };
}

/** Rule 4 of `judge` (a remeasured measure wipes no debt): its problems. */
export function oldReadingProblems(before, verdict, spec, waivers, history, was, now, left) {
  const problems = [];
  const aliases = spec.aliases ?? {};
  const measuredBefore = new Set(Object.keys(was).map(setOf));
  for (const m of Object.keys(spec.remeasured ?? {})) {
    if (!left.has(m) || !Object.keys(was).some((k) => k.split(' ')[0] === m)) continue;
    const raw = verdict.oldReadings?.[m];
    if (!raw || typeof raw !== 'object') { problems.push(`remeasured ${m}: the verdict carries no reading before (oldReadings.${m}); its old keys and their waivers cannot be judged`); continue; }
    const old = fold(raw, aliases);
    if (Object.keys(old).some((k) => k.split(' ')[0] !== m)) problems.push(`remeasured ${m}: oldReadings.${m} holds keys of another measure`);
    for (const [key, n] of Object.entries(old)) {
      if (key.split(' ')[0] !== m || !measuredBefore.has(setOf(key))) continue;
      if (n > (was[key] ?? 0)) problems.push(`remeasured ${m}: ${key} is worse on its reading before, ${was[key] ?? 0} -> ${n}: a measure batch changes the measure, not people`);
    }
    for (const w of waivers ?? []) {
      if (!w || !w.key || w.key.split(' ')[0] !== m) continue;
      const o = old[w.key] ?? 0, at = now[w.key] ?? 0, d = w.discharged;
      if (d && d.on === verdict.date) {
        if (!(typeof d.before === 'number' && o <= d.before)) problems.push(`waiver ${w.key}: discharged, but its reading before is ${o}, over its before ${d.before}`);
        if (d.old !== o) problems.push(`waiver ${w.key}: discharged on a reading before of ${d.old}, the verdict's is ${o}`);
        if (w.before !== at || w.after !== at || w.since !== verdict.date) problems.push(`waiver ${w.key}: discharged, so its before and after are its new count ${at} and its since ${verdict.date} (it reads ${w.before}, ${w.after}, ${w.since})`);
        continue;
      }
      if (!w.since) continue;
      if (o <= (w.before ?? 0)) { problems.push(`waiver ${w.key}: its reading before is ${o}, at or below its before ${w.before}: discharge it (discharged { on, old, before }; before and after ${at}, since ${verdict.date})`); continue; }
      const since = (history ?? []).filter((x) => x > w.since).length;
      if (since >= 2) problems.push(`waiver ${w.key} expired on the reading before: ${since} verdicts since ${w.since} and still ${o}, over its pre-waiver ${w.before}; the batch is blocked until it is back`);
    }
  }
  return problems;
}
