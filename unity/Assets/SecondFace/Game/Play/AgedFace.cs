using System.Collections.Generic;
using SecondFace.Core.Npc;
using SecondFace.Game.People;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// A Rocketbox body shown some years older (the pictures of the player later in life): their own face, never another's.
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
        private static readonly int SkinId = Shader.PropertyToID("_Skin"), WhiteId = Shader.PropertyToID("_White"), LodId = Shader.PropertyToID("_Lod"), HairLumId = Shader.PropertyToID("_HairLum");
        private const int Colour = 0, Normal = 1, Cards = 2;

        /// <summary>Whose face it is, and the years on it.</summary>
        public string Head { get; private set; }
        public int Years { get; private set; }
        /// <summary>How often the photographs' side is halved for the textures drawn (0: as they are). A head seen from the game's
        /// camera is some fifty pixels high.</summary>
        public int Smaller { get; private set; }

        /// <summary>The textures with the years on them that this body wears.</summary>
        public IEnumerable<RenderTexture> Worn { get { foreach (var m in _made) yield return m.To; } }

        private readonly List<(Texture From, RenderTexture To, int Pass)> _made = new();

        /// <summary>Ages a body that already wears a look (<see cref="PlayerBody.Apply"/>). Null when it is not one of the library's:
        /// an older base has no photograph to draw on, and takes its skin's own years and the same greying.</summary>
        public static AgedFace Put(GameObject body, PlayerLook look, int years, int smaller = 0)
        {
            if (body == null || years <= 0) return null;
            var face = body.GetComponentInChildren<FaceSculpt>();
            var person = RbPeople.Of(look?.Rb);
            if (person == null)
            {
                if (face == null) return null;
                var grey = (float)Ageing.Grey(Ageing.MadeAt + years);
                face.SkinAge = Mathf.Max(face.SkinAge, (float)Ageing.Shape(years));
                face.HairGrey = Mathf.Max(face.HairGrey, grey); face.BeardGrey = Mathf.Max(face.BeardGrey, grey);
                face.Apply();
                return null;
            }
            if (face != null) { face.Aged = (float)Ageing.Old(person.Id, years); face.Set(Ageing.Face(person.Id, look.Face, years)); }
            if (!body.TryGetComponent<AgedFace>(out var a)) a = body.AddComponent<AgedFace>();
            a.Head = person.Id; a.Years = years; a.Smaller = Mathf.Max(0, smaller);
            a.Wear(person);
            return a;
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
            Release();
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
                    var head = m.name.EndsWith("_head"); var cards = m.name.EndsWith("_opacity");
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
            if (from == null) return null;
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
            var lines = Resources.Load<Texture2D>(person.Male ? "Ageing/lines_m" : "Ageing/lines_f");
            var hair = Resources.Load<Texture2D>("Ageing/" + person.Id);
            var (head, cards) = AgeingData.HairOf(person.Id);
            var tint = AgeingData.Tint(person.Male);
            var mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetTexture(LinesId, lines); mat.SetTexture(HairId, hair != null ? hair : Texture2D.blackTexture);
            mat.SetVector(FrameId, new Vector4(AgeingData.Frame.X, AgeingData.Frame.Y, AgeingData.Frame.W, AgeingData.Frame.H));
            mat.SetVector(TintId, new Vector4(tint.R, tint.G, tint.B, 0f));
            mat.SetFloat(SkinId, lines != null ? (float)Ageing.Skin(person.People, person.Age, person.Age + Years) : 0f);
            mat.SetFloat(WhiteId, (float)Ageing.Greyed(person.Age, person.Age + Years));
            var active = RenderTexture.active;
            foreach (var (from, to, pass) in _made)
            {
                mat.SetFloat(HairLumId, pass == Cards ? cards : head);
                mat.SetFloat(LodId, Mathf.Log(Mathf.Max(1f, (float)from.width / to.width), 2f));   // (read where it is as small already)
                Graphics.Blit(from, to, mat, pass);
                to.GenerateMips();
            }
            RenderTexture.active = active;
            Destroy(mat);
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
        private void OnDestroy()
        {
            if (_made.Count > 0) Paint((from, _) => from);
            Release();
        }
    }
}
