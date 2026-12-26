using System;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using SecondFace.Core.Content;
using SecondFace.Core.Dialogue;

namespace SecondFace.Tests
{
    /// <summary>The conversations read one at a time from the content's file (<see cref="Conversations"/>) are the ones the file holds.</summary>
    public class ConversationsTableTests
    {
        private static Conversations Of(string json) => new(Encoding.UTF8.GetBytes(json));

        [Test]
        public void EachIsReadWhenItIsAskedForAndIsTheFilesOwn()
        {
            var db = ContentFixture.Db();
            var file = (JObject)db.Table("dialogues");
            var all = new Conversations(db.File("dialogues"));
            Assert.That(all.Keys, Is.EqualTo(file.Properties().Select(p => p.Name)), "every one, in the file's order");
            Assert.That(all.Count, Is.EqualTo(file.Count));
            Assert.That(all.Opened, Is.EqualTo(0), "none read yet");
            foreach (var p in file.Properties().Where((_, i) => i % 9 == 0))
                Assert.That(JsonConvert.SerializeObject(all[p.Name]), Is.EqualTo(JsonConvert.SerializeObject(p.Value.ToObject<DialogueDef>(Registry.Lenient))), p.Name);
            Assert.That(all.Opened, Is.EqualTo((file.Count + 8) / 9), "and no other was read for it");
            var once = all[file.Properties().First().Name];
            Assert.That(all[file.Properties().First().Name], Is.SameAs(once), "read once");
        }

        [Test]
        public void OneReadAheadIsTheSameOneAndIsTakenOnce()
        {
            var db = ContentFixture.Db();
            var plain = new Conversations(db.File("dialogues"));
            var all = new Conversations(db.File("dialogues"));
            var ids = plain.Keys.Where((_, i) => i % 40 == 3).ToList();
            foreach (var id in ids) { all.Ahead(id); all.Ahead(id); }
            all.Ahead(null); all.Ahead("nobody's");
            Assert.That(all.Opened, Is.EqualTo(0), "a worker's reading is not in the table before it is asked for");
            foreach (var id in ids) Assert.That(JsonConvert.SerializeObject(all[id]), Is.EqualTo(JsonConvert.SerializeObject(plain[id])), id);
            all.Ahead(ids[0]);
            Assert.That(all[ids[0]], Is.SameAs(all[ids[0]]), "nor is it read again");
            var gone = plain.Keys.ElementAt(5);
            all.Ahead(gone);
            Assert.That(all.Remove(gone) && !all.TryGetValue(gone, out _), Is.True, "one taken out meanwhile stays out");
            var bad = Of("{\"a\":{\"id\":{}}}");
            bad.Ahead("a");
            Assert.Catch<JsonException>(() => _ = bad["a"], "what is wrong with it is said to whoever asks");
        }

        [Test]
        public void WhatIsWrittenInAStringIsNotTakenForTheFilesShape()
        {
            var all = Of("{ \"a\" : {\"id\":\"a\",\"owner\":\"} , \\\"b\\\": { é — ü\"} ,\n \"b\\u0062\":{\"id\":\"bb\",\"nodes\":{\"n\":{\"text\":\"\\\\\"}}} }");
            Assert.That(all.Keys, Is.EqualTo(new[] { "a", "bb" }));
            Assert.That(all["a"].Owner, Is.EqualTo("} , \"b\": { é — ü"));
            Assert.That(all["bb"].Nodes.Keys, Is.EqualTo(new[] { "n" }));
            Assert.That(Of("{}").Count, Is.EqualTo(0));
        }

        [Test]
        public void ABrokenFileIsSaidAndNotReadShort()
        {
            foreach (var bad in new[] { "", "[]", "{\"a\":{\"id\":\"a\"", "{\"a\":{\"id\":\"a\"}", "{\"a\":3}", "{\"a\" {}}" })
                Assert.Throws<FormatException>(() => Of(bad), bad);
        }

        [Test]
        public void OneMadeInPlayIsPutInAndTakenOutAsInAnyTable()
        {
            var all = Of("{\"a\":{\"id\":\"a\"},\"b\":{\"id\":\"b\"}}");
            var mine = new DialogueDef { Id = "c" };
            all["c"] = mine;
            Assert.That(all.TryGetValue("c", out var got) && ReferenceEquals(got, mine), Is.True);
            all["a"] = mine;
            Assert.That(all["a"], Is.SameAs(mine), "in the place of the file's");
            Assert.That(all.Count, Is.EqualTo(3));
            Assert.That(all.Remove("a") && !all.ContainsKey("a") && !all.Remove("a"), Is.True, "gone, and the file's does not come back");
            Assert.That(all.Keys, Is.EqualTo(new[] { "b", "c" }));
            Assert.That(all.Values.Select(d => d.Id), Is.EqualTo(new[] { "b", "c" }));
            Assert.That(all.TryGetValue(null, out _) || all.ContainsKey(null) || all.ContainsKey("d"), Is.False);
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => _ = all["d"]);
        }
    }
}
