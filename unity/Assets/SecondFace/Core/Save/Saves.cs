using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SecondFace.Core.State;

namespace SecondFace.Core.Save
{
    /// <summary>Key-value storage for saves: the app's persistent folder in the game, memory in tests.</summary>
    public interface ISaveBackend
    {
        Task<string> Get(string key);
        Task Set(string key, string value);
        Task Remove(string key);
        Task<List<string>> Keys();
        /// <summary>What was kept there before what is there now (null when nothing was): read when that cannot be.</summary>
        Task<string> Previous(string key);
    }

    public sealed class MemoryBackend : ISaveBackend
    {
        private readonly Dictionary<string, string> _m = new();
        public Task<string> Get(string k) => Task.FromResult(_m.TryGetValue(k, out var v) ? v : null);
        public Task Set(string k, string v) { _m[k] = v; return Task.CompletedTask; }
        public Task Remove(string k) { _m.Remove(k); return Task.CompletedTask; }
        public Task<List<string>> Keys() => Task.FromResult(new List<string>(_m.Keys));
        public Task<string> Previous(string k) => Task.FromResult<string>(null);
    }

    /// <summary>Files in a directory, one per slot (Application.persistentDataPath in the app), the one before each kept beside it: a
    /// phone that dies while one is written leaves a whole one, whichever moment it chose.</summary>
    public sealed class DirectoryBackend : ISaveBackend
    {
        private readonly string _dir;
        public DirectoryBackend(string dir) { _dir = dir; System.IO.Directory.CreateDirectory(dir); }
        private string PathOf(string k) => System.IO.Path.Combine(_dir, k + ".json");
        public Task<string> Get(string k) => Task.FromResult(System.IO.File.Exists(PathOf(k)) ? System.IO.File.ReadAllText(PathOf(k)) : null);
        public Task Set(string k, string v)
        {
            // written beside and pushed to the disk itself, then moved into place; what was there stays as the one before (unless
            // it was no whole file: then the one before it stays)
            var path = PathOf(k); var tmp = path + ".tmp";
            using (var f = new System.IO.FileStream(tmp, System.IO.FileMode.Create, System.IO.FileAccess.Write))
            {
                var bytes = new System.Text.UTF8Encoding(false).GetBytes(v);
                f.Write(bytes, 0, bytes.Length); f.Flush(true);
            }
            if (System.IO.File.Exists(path) && SaveManager.Whole(System.IO.File.ReadAllText(path))) { if (System.IO.File.Exists(OldOf(k))) System.IO.File.Delete(OldOf(k)); System.IO.File.Move(path, OldOf(k)); }
            else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            System.IO.File.Move(tmp, path);
            return Task.CompletedTask;
        }

        private string OldOf(string k) => PathOf(k) + ".old";

        public Task<string> Previous(string k) => Task.FromResult(System.IO.File.Exists(OldOf(k)) ? System.IO.File.ReadAllText(OldOf(k)) : null);

        public Task Remove(string k)
        {
            foreach (var f in new[] { PathOf(k), OldOf(k), PathOf(k) + ".tmp" }) if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
            return Task.CompletedTask;
        }
        public Task<List<string>> Keys()
        {
            var l = new List<string>();
            foreach (var f in System.IO.Directory.GetFiles(_dir, "*.json")) l.Add(System.IO.Path.GetFileNameWithoutExtension(f));
            return Task.FromResult(l);
        }
    }

    public sealed class SaveMeta
    {
        public string Slot;
        public string Label;
        public string LocationId;
        public string LocationName;
        public double Minutes;
        public double PlaytimeSec;
        /// <summary>Unix milliseconds.</summary>
        public long Timestamp;
        /// <summary>Small JPEG of the scene at save time (base64), optional.</summary>
        public string Thumb;
        /// <summary>What the story calls this save (the one it makes itself before a point of no return); null otherwise.</summary>
        public string Title;
        /// <summary>The game saved is over: its last page has been read. It can still be loaded; <see cref="SaveManager.Latest"/>
        /// goes on from one that is not over while there is one.</summary>
        public bool Finished;
    }

    public sealed class SaveFile
    {
        public int Version;
        public SaveMeta Meta;
        public GameState State;
    }

    /// <summary>
    /// Save format migrations for the Unity port's own line of saves (version 1 = the port's first format). Each entry
    /// upgrades a raw JSON save from version N to N+1. NEVER edit a published migration; add a new one and bump
    /// CurrentVersion. Web-game saves are not imported. Optional fields added to version 1 since, each loading with its default
    /// from a save without it (so no step): GameState.TruceSecondsLeft (2026-11-28; absent: no truce); GameState.Mark (2026-12-22; absent: no mark); SaveMeta.Title
    /// and SaveMeta.Finished (2026-12-22; absent: unnamed, not over).
    /// </summary>
    public static class Migrations
    {
        public const int CurrentVersion = 1;

        public static readonly Dictionary<int, Func<JObject, JObject>> Steps = new();

        public static JObject Migrate(JObject raw)
        {
            if (raw["Version"] == null && raw["version"] == null) throw new InvalidDataException("Save has no version");
            int v = (int?)raw["Version"] ?? (int)raw["version"];
            if (v > CurrentVersion) throw new InvalidDataException($"Save is from a newer game version ({v})");
            var s = raw;
            while (v < CurrentVersion)
            {
                if (!Steps.TryGetValue(v, out var step)) throw new InvalidDataException($"No migration from save version {v}");
                s = step(s);
                v = (int)s["Version"];
            }
            return s;
        }
    }

    public sealed class InvalidDataException : Exception { public InvalidDataException(string m) : base(m) { } }

    /// <summary>Save slots on top of a backend; versioning and import/export (port of save/saves.ts).</summary>
    public sealed class SaveManager
    {
        /// <summary>The slot the story saves to itself, before a point of no return: apart from the autosave and never written by hand.</summary>
        public const string Story = "steps";
        public static readonly string[] Slots = { "auto", "quick", Story, "slot1", "slot2", "slot3" };
        private readonly ISaveBackend _backend;
        public static readonly JsonSerializerSettings Json = new() { NullValueHandling = NullValueHandling.Ignore, Formatting = Formatting.None };

        public SaveManager(ISaveBackend backend) { _backend = backend; }

        public static string Serialise(SaveFile f) => JsonConvert.SerializeObject(f, Json);

        public async Task<SaveFile> Write(string slot, SaveMeta meta, GameState state)
        {
            meta.Slot = slot;
            meta.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var file = new SaveFile { Version = Migrations.CurrentVersion, Meta = meta, State = state };
            await _backend.Set(slot, Serialise(file));
            return file;
        }

        /// <summary>A save is there to its end: its object closes with its last character, and not before. (A file cut short can end in a
        /// closing brace of something inside it.)</summary>
        public static bool Whole(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw[0] != '{') return false;
            var depth = 0; var text = false;
            for (var i = 0; i < raw.Length; i++)
            {
                var c = raw[i];
                if (text) { if (c == '\\') i++; else if (c == '"') text = false; }
                else if (c == '"') text = true;
                else if (c is '{' or '[') depth++;
                else if (c is '}' or ']' && --depth == 0) return i == raw.Length - 1;
            }
            return false;
        }

        /// <summary>A slot's save; the one before it when it was cut short as it was written (not when it is a newer game's: that
        /// one is whole, and says so).</summary>
        public async Task<SaveFile> Read(string slot)
        {
            var raw = await _backend.Get(slot);
            InvalidDataException broken = null;
            if (raw != null)
            {
                try { return Parse(raw); }
                catch (InvalidDataException e) when (!Whole(raw)) { broken = e; }
            }
            var before = await _backend.Previous(slot);
            if (before != null) return Parse(before);
            return broken == null ? (SaveFile)null : throw broken;
        }

        public async Task<Dictionary<string, SaveMeta>> List()
        {
            var outD = new Dictionary<string, SaveMeta>();
            foreach (var slot in Slots)
            {
                try { var f = await Read(slot); if (f != null) outD[slot] = f.Meta; }
                catch { /* corrupt slot: shown as empty */ }
            }
            return outD;
        }

        public Task Remove(string slot) => _backend.Remove(slot);

        /// <summary>Copies a slot's save into another slot as it is, its time with it (false when there was none to copy).</summary>
        public async Task<bool> Copy(string from, string to)
        {
            var f = await Read(from);
            if (f == null) return false;
            f.Meta.Slot = to;
            await _backend.Set(to, Serialise(f));
            return true;
        }

        /// <summary>Whether a new game would write over the only save of the one before it: the game that saves itself (<paramref name="auto"/>)
        /// is not over, and nothing in the slots saved by hand is as new.</summary>
        public static bool OnlyCopy(IReadOnlyDictionary<string, SaveMeta> saves, string auto, IEnumerable<string> byHand)
        {
            if (!saves.TryGetValue(auto, out var own) || own.Finished) return false;
            foreach (var slot in byHand) if (saves.TryGetValue(slot, out var m) && m.Timestamp >= own.Timestamp) return false;
            return true;
        }

        /// <summary>The save to go on from: the newest of the games that are not over (after the last page, the one the story
        /// made before its point of no return, or a later one), the newest of all when every one is. Null when there is none.</summary>
        public async Task<SaveMeta> Latest() => Latest((await List()).Values);

        public static SaveMeta Latest(IEnumerable<SaveMeta> saves)
        {
            SaveMeta best = null;
            foreach (var m in saves)
                if (best == null || (m.Finished == best.Finished ? m.Timestamp > best.Timestamp : best.Finished)) best = m;
            return best;
        }

        /// <summary>Parse + migrate + sanity-check a serialised save. Throws with a readable message on failure.</summary>
        public static SaveFile Parse(string raw)
        {
            JObject obj;
            try { obj = JObject.Parse(raw); } catch { throw new InvalidDataException("Save file is not valid JSON"); }
            var migrated = Migrations.Migrate(obj);
            var f = migrated.ToObject<SaveFile>(JsonSerializer.Create(Json));
            if (f?.State == null || f.State.LocationId == null || f.State.Player == null) throw new InvalidDataException("Save file is missing game state");
            if (f.Meta == null) throw new InvalidDataException("Save file is missing metadata");
            return f;
        }
    }
}
