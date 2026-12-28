import { execFileSync } from "node:child_process";
import { describe, expect, it } from "vitest";

// The app's built table of words is written from unity/Assets/SecondFace/UI/Strings/ui.tsv; a word added to the source alone shows its key on the
// screen in a bare checkout. The Core project asks the same after its whole suite; here it takes a moment.
describe("the app's table of words", () => {
  it("is in step with its source (python3 tools/unity/strings_table.py)", () => {
    const said = execFileSync("python3", ["tools/unity/strings_table.py", "--check"], { encoding: "utf8" });
    expect(said).toContain("new 0, changed 0, gone 0");
  });
});
