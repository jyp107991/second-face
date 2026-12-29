using System.Collections.Generic;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A Rocketbox body with its years and its marks: shown some years older (the pictures of the player later in life; whoever is older
    /// than their face), and wearing the scar and the tattoo it has (<see cref="FaceMarks"/>): their own face, never another's.
    /// The shape goes towards the old one inside the sculptor's limits, and their own photographed textures are drawn once more
    /// with the years on them (Resources AgedFace.shader: the older face's lines, and the hair gone grey by their real age,
    /// Core <see cref="Ageing"/>) into textures this body alone wears, by a property block on its head's and its hair's
    /// materials. Nothing else in the game changes or costs anything: the textures live as long as the body does (a 1024 colour
    /// and a 512 normal, and the cut-out hair's colour where there is some: 7 or 13 MB with their mips; a sixteenth of it for
    /// somebody seen from the game's own camera, <see cref="Smaller"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AgedFace : MonoBehaviour
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BumpMap = Shader.PropertyToID("_BumpMap");
        private static readonly int LinesId = Shader.PropertyToID("_Lines"), HairId = Shader.PropertyToID("_Hair"), FrameId = Shader.PropertyToID("_Frame"), TintId = Shader.PropertyToID("_Tint");
        private static readonly int SkinId = Shader.PropertyToID("_Skin"), WhiteId = Shader.PropertyToID("_White"), LodId = Shader.PropertyToID("_Lod"), HairLumId = Shader.PropertyToID("_HairLum"), LongId = Shader.PropertyToID("_Long"), OursId = Shader.PropertyToID("_Ours");
        private static readonly int ScarId = Shader.PropertyToID("_Scar"), ScarAtId = Shader.PropertyToID("_ScarAt"), ScarBareId = Shader.PropertyToID("_ScarBare");
        private static readonly int InkId = Shader.PropertyToID("_Ink"), InkAtId = Shader.PropertyToID("_InkAt");
        private const int Colour = 0, Normal = 1, Cards = 2;

        /// <summary>Whose face it is, and the years on it.</summary>
        public string Head { get; private set; }
        public int Years { get; private set; }
        /// <summary>The share of the hair that is white, where it is more than the years alone make it (<see cref="Ageing.White"/>).</summary>
        public float White { get; private set; }
        /// <summary>The scar and the tattoo drawn into the skin (<see cref="Looks.Scars"/>, <see cref="Looks.Tattoos"/>; null: none).</summary>
        public string Scar { get; private set; }
        public string Tattoo { get; private set; }
        /// <summary>How often the photographs' side is halved for the textures drawn (0: as they are). A head seen from the game's
        /// camera is some fifty pixels high.</summary>
        public int Smaller { get; private set; }

        /// <summary>The textures with the years on them that this body wears.</summary>
        public IEnumerable<RenderTexture> Worn { get { foreach (var m in _made) yield return m.To; } }

        private readonly List<(Texture From, RenderTexture To, int Pass)> _made = new();

        /// <summary>Ages a body that already wears a look (<see cref="PlayerBody.Apply"/>). Null when it is not one of the library's:
        /// an older base has no photograph to draw on, and takes its skin's own years and the same greying. With no years it wears the
        /// look's scar and tattoo alone, and with neither it is as photographed (what it wore of either comes off). The hair is as white
        /// as the years make it, or as <paramref name="white"/> says when that is more.</summary>
        public static AgedFace Put(GameObject body, PlayerLook look, int years, int smaller = 0, float white = 0f)
        {
            if (body == null) return null;
            years = Mathf.Max(0, years);
            body.TryGetComponent<AgedFace>(out var a);
            if (years == 0 && white <= 0f && !FaceMarks.Any(look)) { if (a != null) a.Off(); return null; }
            var face = body.GetComponentInChildren<FaceSculpt>();
            var person = RbPeople.Of(look?.Rb);
            if (person == null)
            {
                if (face == null || years == 0) return null;
                var grey = (float)Ageing.Grey(Ageing.MadeAt + years);
                face.SkinAge = Mathf.Max(face.SkinAge, (float)Ageing.Shape(years));
                face.HairGrey = Mathf.Max(face.HairGrey, grey); face.BeardGrey = Mathf.Max(face.BeardGrey, grey);
                face.Apply();
                return null;
            }
            if (face != null && years > 0) { face.Aged = (float)Ageing.Old(person.Id, years); face.Set(Ageing.Face(person.Id, look.Face, years)); }
            if (a == null) a = body.AddComponent<AgedFace>();
            var (scar, tattoo) = (FaceMarks.Known(look.Scar) ? look.Scar : null, FaceMarks.Known(look.Tattoo) ? look.Tattoo : null);
            smaller = Mathf.Max(0, smaller);
            // (drawn already, and only put on again: creation shows the figure anew at every touch)
            if (a._made.Count > 0 && (a.Head, a.Years, a.White, a.Smaller, a.Scar, a.Tattoo) == (person.Id, years, white, smaller, scar, tattoo)) { a.Paint(a.Made); return a; }
            (a.Head, a.Years, a.White, a.Smaller, a.Scar, a.Tattoo) = (person.Id, years, white, smaller, scar, tattoo);
            a.Wear(person);
            return a;
        }

        /// <summary>Their own photograph again, at once.</summary>
        private void Off()
        {
            Bare();
            (Head, Years, White, Scar, Tattoo) = (null, 0, 0f, null, null);
        }

        private void Bare()
        {
            if (_made.Count > 0) Paint((from, _) => from);
            Release();
        }

        private Texture Made(Texture from, int pass)
        {
            foreach (var m in _made) if (m.From == from) return m.To;
            return null;
        }

        /// <summary>The same face in textures of another size.</summary>
        public void Redraw(int smaller)
        {
            smaller = Mathf.Max(0, smaller);
            if (smaller == Smaller) return;
            Smaller = smaller;
            if (RbPeople.Of(Head) is { } person) Wear(person);
        }

        private void Wear(RbPerson person)
        {
            Bare();   // (what is not drawn this time is the photograph again)
            var shader = Resources.Load<Shader>("AgedFace");
            if (shader == null || !shader.isSupported) return;   // (the shape alone, on their own textures)
            var by = new Dictionary<Texture, RenderTexture>();
            Paint((from, pass) => Make(by, from, pass));
            Draw(person, shader);
        }

        /// <summary>Gives the head and the hair of the body the textures asked for, by property block.</summary>
        private void Paint(System.Func<Texture, int, Texture> of)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(BaseMap)) continue;
                    var head = m.name.EndsWith("_head"); var cards = m.name.EndsWith("_opacity") || m.name.EndsWith("_hair");
                    if (!head && !cards) continue;
                    r.GetPropertyBlock(mpb, i);
                    var colour = of(m.GetTexture(BaseMap), head ? Colour : Cards);
                    if (colour != null) mpb.SetTexture(BaseMap, colour);
                    if (head && m.HasProperty(BumpMap))
                    {
                        var normal = of(m.GetTexture(BumpMap), Normal);
                        if (normal != null) mpb.SetTexture(BumpMap, normal);
                    }
                    r.SetPropertyBlock(mpb, i);
                }
            }
        }

        private RenderTexture Make(Dictionary<Texture, RenderTexture> by, Texture from, int pass)
        {
            if (from == null || Years == 0 && (pass == Cards && White <= 0f || pass == Normal && Scar == null)) return null;   // (nothing to draw there)
            if (by.TryGetValue(from, out var had)) return had;
            var rt = new RenderTexture(Mathf.Max(32, from.width >> Smaller), Mathf.Max(32, from.height >> Smaller), 0, RenderTextureFormat.ARGB32, pass == Normal ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB)
            {
                name = from.name + "_aged", useMipMap = true, autoGenerateMips = false, wrapMode = from.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = from.anisoLevel,
            };
            rt.Create();
            _made.Add((from, rt, pass));
            return by[from] = rt;
        }

        private void Draw(RbPerson person, Shader shader)
        {
            if (_made.Count == 0) return;
            var lines = Years > 0 ? Resources.Load<Texture2D>(person.Male ? "Ageing/lines_m" : "Ageing/lines_f") : null;
            var hair = Resources.Load<Texture2D>("Ageing/" + person.Id);
            var (head, cards) = AgeingData.HairOf(person.Id);
            var tint = AgeingData.Tint(person.Male);
            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (lines != null) mat.SetTexture(LinesId, lines);
            mat.SetTexture(HairId, hair != null ? hair : Texture2D.blackTexture);
            mat.SetVector(FrameId, new Vector4(AgeingData.Frame.X, AgeingData.Frame.Y, AgeingData.Frame.W, AgeingData.Frame.H));
            mat.SetVector(TintId, new Vector4(tint.R, tint.G, tint.B, 0f));
            mat.SetFloat(SkinId, lines != null ? (float)Ageing.Skin(person.People, person.Age, person.Age + Years) : 0f);
            mat.SetFloat(WhiteId, Mathf.Max((float)Ageing.Greyed(person.Age, person.Age + Years), Ageing.Whitened(person.Age, White)));
            var scar = FaceMarks.Map(Scar, out var scarAt, out var bare);
            var ink = FaceMarks.Map(Tattoo, out var inkAt, out _);
            if (scar != null) { mat.SetTexture(ScarId, scar); mat.SetVector(ScarAtId, scarAt); mat.SetFloat(ScarBareId, bare); }
            if (ink != null) { mat.SetTexture(InkId, ink); mat.SetVector(InkAtId, inkAt); }
            mat.SetFloat(LongId, _made.Exists(m => m.Pass == Cards) ? 1f : 0f);
            var active = RenderTexture.active;
            foreach (var (from, to, pass) in _made)
            {
                mat.SetFloat(HairLumId, pass == Cards ? cards : head);
                mat.SetFloat(OursId, pass == Cards && AgeingOwnData.Hair.ContainsKey(person.Id) && from.name.EndsWith("_hair_color") ? 1f : 0f);   // (hair grown for this head: hair all over)
                mat.SetFloat(LodId, Mathf.Log(Mathf.Max(1f, (float)from.width / to.width), 2f));   // (read where it is as small already)
                Graphics.Blit(from, to, mat, pass);
                to.GenerateMips();
            }
            RenderTexture.active = active;
            Destroy(mat);
            if (scar != null) Resources.UnloadAsset(scar);
            if (ink != null) Resources.UnloadAsset(ink);
            if (lines != null) Resources.UnloadAsset(lines);   // (the hair's mask stays: the head's own material wears it)
        }

        /// <summary>A phone may take the textures back while the game is away from the screen: drawn again when it is.</summary>
        private void LateUpdate()
        {
            foreach (var (_, to, _) in _made)
                if (to != null && !to.IsCreated()) { foreach (var m in _made) m.To.Create(); Draw(RbPeople.Of(Head), Resources.Load<Shader>("AgedFace")); return; }
        }

        private void Release()
        {
            foreach (var (_, to, _) in _made) if (to != null) { to.Release(); Destroy(to); }
            _made.Clear();
        }

        /// <summary>Their own photograph again (the body lives on when only the years are taken off it).</summary>
        private void OnDestroy() => Bare();
    }
}
