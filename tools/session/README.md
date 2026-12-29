# The session's own scripts (kept 2026-12-29, when the work was paused)

Copies of what lay in one session's scratch folder, as they were. Not part of the game and not reviewed. Their paths name that folder (`S=/tmp/claude-0/s/249632833858/scratchpad`): put `dl/` and `look/` into the
new session's scratch folder and replace the old path in them (`sed -i "s#/tmp/claude-0/s/249632833858/scratchpad#$S#g"`).

- `dl/q.py [top] <branch> <Class.Test[;...]>` puts a Unity test run on the queue; `sender.sh` sends the queue's lines one by one while no file `HOLD` stands beside it.
- `dl/watch.sh seen.txt` waits for the next run to end; `ended.sh <its output>` names it and marks it as seen; `art.sh <run> <artifact> <folder>` fetches; `coretest.sh <run>` reads a Core run; `look/xml.py <folder>` reads a Unity run.
- `dl/build2.sh <not before hh:mm:ss> <branch>` sends a data build; `take_gen.py <folder> <tree> [apply only=...]` takes what it made. `dl/verdict8.sh <branch>` sends a whole-cast verdict; `edit8.sh <branch>` the editor's tests.
- `dl/com.sh <tree> <branch> <count> "<subject>"` commits what is staged and pushes; `mrg.sh` merges a branch in (it writes the count 104 itself).
- Checkers of C# without a compiler, the tree as last argument: `dupcheck`, `namecheck`, `fieldcheck`, `callcheck`, `ownercheck`, `ambigcheck <tree> <since>`, `partcheck`, `viewcheck`, `nscheck`, `intcheck`; `stampcheck.py <tree>` (is the
  clothes' data of this very code), `hashed.py <tree> <<< path` (does the gate's verdict cover this file), `ts2.py` (the turns' stamp).
- `look/b7_sparse.txt` is the sparse set for a work tree of about 134 MB.
- `sitting/`: the offline preview of the seated clips (`slide.cjs`: with `SLIDE=1` sit pick 11's hand), the clips' measures (`arms.mjs`, `gest.mjs`, over `lib.mjs`), the readers of a seated trial's wrists and heads, the clips' paths in
  microsoft/Microsoft-Rocketbox at 0943055db6ec570bcef9f2c8b41c9e5467c808f9 (`list.txt`).
