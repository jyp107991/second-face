using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Dialogue;

namespace SecondFace.Core.Content
{
    /// <summary>
    /// The conversations by id, each read from the content's file the first time it is asked for. They are ten million
    /// characters, four fifths of the content: made all at once they took the largest part of the start and some 130 MB of a
    /// phone's memory, and a player opens a few dozen in a sitting. What is kept is the file as it was read and where each
    /// conversation stands in it. One made or changed in play (a job's scene, a page of the road's) is put in and taken out
    /// as in any table.
    /// </summary>
    public sealed class Conversations : IEnumerable<KeyValuePair<string, DialogueDef>>
    {
        private readonly byte[] _file;
        /// <summary>Where each conversation of the file not yet read stands (start, length).</summary>
        private readonly Dictionary<string, (int at, int length)> _written = new();
        private readonly Dictionary<string, DialogueDef> _read = new();
        /// <summary>The ids in the file's order, then as they were added.</summary>
        private readonly List<string> _ids = new();

        public Conversations() { }

        /// <summary>Over the exported file (UTF-8, one object keyed by id).</summary>
        public Conversations(byte[] file)
        {
            _file = file;
            foreach (var (id, at, length) in Entries(file)) { if (!_written.ContainsKey(id)) _ids.Add(id); _written[id] = (at, length); }
        }

        public int Count => _ids.Count;
        public bool ContainsKey(string id) => id != null && (_read.ContainsKey(id) || _written.ContainsKey(id));
        /// <summary>How many have been read or made (the others are only written).</summary>
        public int Opened => _read.Count;

        public bool TryGetValue(string id, out DialogueDef def)
        {
            def = null;
            if (id == null) return false;
            if (_read.TryGetValue(id, out def)) return true;
            if (!_written.TryGetValue(id, out var where)) return false;
            def = _ahead.Remove(id, out var begun) ? begun.GetAwaiter().GetResult() : Read(where.at, where.length);
            _read[id] = def;
            _written.Remove(id);
            return true;
        }

        /// <summary>One is likely to be asked for in a moment (a person was tapped): a worker begins to read it. The longest take a
        /// slow phone a second; whoever asks for it meanwhile waits only for the rest.</summary>
        public void Ahead(string id)
        {
            if (id != null && _written.TryGetValue(id, out var where) && !_ahead.ContainsKey(id)) _ahead[id] = Task.Run(() => Read(where.at, where.length));
        }
        private readonly Dictionary<string, Task<DialogueDef>> _ahead = new();

        private DialogueDef Read(int at, int length)
        {
            using var text = new StreamReader(new MemoryStream(_file, at, length, false), Encoding.UTF8);
            using var json = new JsonTextReader(text) { DateParseHandling = DateParseHandling.None };
            return JToken.Load(json).ToObject<DialogueDef>(Registry.Lenient);
        }

        public DialogueDef this[string id]
        {
            get => TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"No conversation {id}");
            set
            {
                if (!ContainsKey(id)) _ids.Add(id);
                _written.Remove(id); _ahead.Remove(id);
                _read[id] = value;
            }
        }

        public bool Remove(string id)
        {
            if (!ContainsKey(id)) return false;
            _read.Remove(id); _written.Remove(id); _ahead.Remove(id); _ids.Remove(id);
            return true;
        }

        public IEnumerable<string> Keys => _ids;
        /// <summary>Every conversation (reads them all: tests and tools).</summary>
        public IEnumerable<DialogueDef> Values => _ids.ToList().Select(id => this[id]);

        public IEnumerator<KeyValuePair<string, DialogueDef>> GetEnumerator() => _ids.ToList().Select(id => new KeyValuePair<string, DialogueDef>(id, this[id])).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>The entries of a JSON object: each key and where its value stands, found by counting braces outside strings
        /// (the bytes of a character over 127 are never those of a quote, a brace or a backslash in UTF-8).</summary>
        private static IEnumerable<(string id, int at, int length)> Entries(byte[] f)
        {
            int i = 0, n = f.Length;
            if (n > 2 && f[0] == 0xEF && f[1] == 0xBB && f[2] == 0xBF) i = 3;
            void Space() { while (i < n && (f[i] == ' ' || f[i] == '\n' || f[i] == '\r' || f[i] == '\t')) i++; }
            void Text() { for (i++; i < n && f[i] != '"'; i++) if (f[i] == '\\') i++; i++; }
            FormatException Wrong(string what) => new($"The conversations' file: {what} expected at byte {i}");
            Space();
            if (i >= n || f[i] != '{') throw Wrong("{");
            i++; Space();
            while (i < n && f[i] != '}')
            {
                if (f[i] != '"') throw Wrong("a key");
                var k = i; Text();
                if (i > n) throw Wrong("a key's end");
                var id = JsonConvert.DeserializeObject<string>(Encoding.UTF8.GetString(f, k, i - k));
                Space();
                if (i >= n || f[i] != ':') throw Wrong(":");
                i++; Space();
                if (i >= n || f[i] != '{') throw Wrong("{");
                var at = i; var depth = 0;
                do
                {
                    if (i >= n) throw Wrong("}");
                    if (f[i] == '"') { Text(); continue; }
                    if (f[i] == '{') depth++; else if (f[i] == '}') depth--;
                    i++;
                } while (depth > 0);
                yield return (id, at, i - at);
                Space();
                if (i < n && f[i] == ',') { i++; Space(); }
            }
            if (i >= n) throw Wrong("}");
        }
    }
}
