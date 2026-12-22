using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using SecondFace.Core.Save;
using SecondFace.Core.State;

namespace SecondFace.Tests
{
    /// <summary>A game is not lost to a phone that dies at the wrong moment (P13): the save before stays beside each save until the
    /// new one is whole on the disk, and is read when the new one cannot be; and a run that stops by itself leaves its last words.</summary>
    public class SafetyTests
    {
        private string _dir;
        [SetUp] public void Make() { ContentFixture.Db(); _dir = Path.Combine(Path.GetTempPath(), "sf_safety_" + Guid.NewGuid().ToString("N")); }
        [TearDown] public void Clear() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        private static GameState Game(double minutes) { var g = States.NewGame("shale", 0, 0, null); g.Minutes = minutes; return g; }
        private static T Now<T>(Task<T> t) => t.GetAwaiter().GetResult();
        private string At(string f) => Path.Combine(_dir, f);

        [Test]
        public void ASaveCutShortLeavesTheOneBefore()
        {
            var saves = new SaveManager(new DirectoryBackend(_dir));
            Now(saves.Write("auto", new SaveMeta(), Game(100)));
            Now(saves.Write("auto", new SaveMeta(), Game(200)));
            Assert.That(Now(saves.Read("auto")).State.Minutes, Is.EqualTo(200));
            var whole = File.ReadAllText(At("auto.json"));
            // the power goes while it is written: half a file, an empty one, none at all between the two moves
            // (cut where something inside it closes, it ends as a whole one does)
            var inner = whole.Substring(0, whole.LastIndexOf('}', whole.Length - 2) + 1);
            Assert.That(inner, Does.EndWith("}"));
            foreach (var cut in new[] { whole.Substring(0, whole.Length / 2), inner, "" })
            {
                File.WriteAllText(At("auto.json"), cut);
                Assert.That(Now(saves.Read("auto")).State.Minutes, Is.EqualTo(100), "the one before is read");
                Assert.That(Now(saves.List())["auto"].Slot, Is.EqualTo("auto"), "and shown");
            }
            File.Delete(At("auto.json"));
            Assert.That(Now(saves.Read("auto")).State.Minutes, Is.EqualTo(100));
            // the next save puts the slot right, and does not take the broken file for the one before
            File.WriteAllText(At("auto.json"), "{\"Version\":1,");
            Now(saves.Write("auto", new SaveMeta(), Game(300)));
            Assert.That(Now(saves.Read("auto")).State.Minutes, Is.EqualTo(300));
            File.WriteAllText(At("auto.json"), "");
            Assert.That(Now(saves.Read("auto")).State.Minutes, Is.EqualTo(100));
        }

        [Test]
        public void AWholeSaveIsKnownFromACutOne()
        {
            Assert.That(SaveManager.Whole("{\"a\":{\"b\":[1,2]},\"c\":\"}\\\"}\"}"), Is.True);
            foreach (var cut in new[] { null, "", "{", "{\"a\":{\"b\":[1,2]}", "{\"a\":\"}", "{\"a\":1}}", "[1]" }) Assert.That(SaveManager.Whole(cut), Is.False, cut);
        }

        [Test]
        public void ASlotEmptiedIsEmpty()
        {
            var saves = new SaveManager(new DirectoryBackend(_dir));
            Now(saves.Write("slot1", new SaveMeta(), Game(1))); Now(saves.Write("slot1", new SaveMeta(), Game(2)));
            saves.Remove("slot1").GetAwaiter().GetResult();
            Assert.That(Now(saves.Read("slot1")), Is.Null);
            Assert.That(Directory.GetFiles(_dir), Is.Empty);
        }

        [Test]
        public void ANewerGamesSaveIsNotReplacedByTheOneBefore()
        {
            var saves = new SaveManager(new DirectoryBackend(_dir));
            Now(saves.Write("slot1", new SaveMeta(), Game(1))); Now(saves.Write("slot1", new SaveMeta(), Game(2)));
            File.WriteAllText(At("slot1.json"), File.ReadAllText(At("slot1.json")).Replace("\"Version\":1", "\"Version\":99"));
            Assert.That(() => Now(saves.Read("slot1")), Throws.TypeOf<Core.Save.InvalidDataException>().With.Message.Contains("newer"));
        }

        [Test]
        public void ARunThatStopsByItselfLeavesItsWords()
        {
            var a = new RunRecord(_dir); a.Begin("v1 phone");
            Assert.That(a.Stopped, Is.Null, "the first run");
            a.Say("fault", "Something broke", "at Here ()"); a.Say("fault", "Something broke");
            // it dies in front of the player
            var b = new RunRecord(_dir); b.Begin("v1 phone");
            Assert.That(b.Stopped, Does.Contain("v1 phone").And.Contain("Something broke").And.Contain("at Here ()"));
            Assert.That(b.Report(), Does.StartWith("THE RUN BEFORE STOPPED BY ITSELF"));
            // put away, then ended by the phone: no fault
            b.Front(false);
            var c = new RunRecord(_dir); c.Begin("v1 phone");
            Assert.That(c.Stopped, Is.Null);
            // put away and brought back, and dead then
            c.Front(false); c.Front(true);
            var d = new RunRecord(_dir); d.Begin("v1 phone");
            Assert.That(d.Stopped, Is.Not.Null);
        }

        [Test]
        public void ARunThatFaultsWithoutEndKeepsTheFirstAndTheLast()
        {
            var a = new RunRecord(_dir); a.Begin("v1");
            for (var i = 0; i < 5000; i++) a.Say(i % 7 == 0 ? "fault" : "warning", $"line {i}");
            var r = a.Report();
            Assert.That(r, Does.Contain("line 0\n").And.Contain("line 4999\n"));
            Assert.That(r.Length, Is.LessThan(260_000));
            // a disk that takes nothing stops nothing
            var none = new RunRecord(Path.Combine(_dir, "run.txt", "no")); none.Begin("v1"); none.Say("fault", "x"); none.Front(false);
            Assert.That(none.Stopped, Is.Null);
        }
    }
}
