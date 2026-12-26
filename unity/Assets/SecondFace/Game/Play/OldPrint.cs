using System.Collections;
using System.Collections.Generic;
using SecondFace.Game.People;
using SecondFace.Game.UI;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The old print read from the pack (the content's <see cref="Tree"/>): the picture it speaks of lies beside the words for as
    /// long as they are read. It is the player's own face some years on (<see cref="AgedFace"/>), made the first time it is asked
    /// for in the <see cref="Studio"/> the interface's people are drawn in: head and shoulders, before a city of towers out of
    /// focus, as the words have it (a lamp, no grain, the light on the face from one side and on the towers from the other).
    /// </summary>
    public static class OldPrint
    {
        /// <summary>The conversation that reads it, and the years on the face in it.</summary>
        public const string Tree = "d_photo_read";
        public const int Years = 19;
        /// <summary>The picture (pixels, 4 by 3), how much of the person it takes in (m, top to bottom) and the lens (degrees).</summary>
        public const int Width = 960, Height = 720;
        public const float Tall = 0.52f, Lens = 19f, Turn = -14f;

        /// <summary>The card of the last one shown (null before; tests read it).</summary>
        public static PrintCard Last { get; private set; }

        /// <summary>Lays it by the open page (run by the walkabout) and takes it away with the page.</summary>
        public static IEnumerator Show(Walkabout w, DialoguePanel page)
        {
            var assets = w.Stage != null ? w.Stage.Assets : null;
            var look = assets != null ? PlayerBody.Look(w.Game.Pc) : null;
            var body = look != null ? PlayerBody.Base(look, assets.PlayerF, assets.PlayerM, assets.Rocketbox) : null;
            var ui = UIService.Instance;
            if (body == null || ui == null || page == null) yield break;
            var figure = Figure.Create(body, assets.Locomotion, Width, Height);
            RenderTexture picture = null;
            GameObject far = null;
            try
            {
                figure.Look(look);
                AgedFace.Put(figure.Body, look, Years);
                figure.Body.transform.SetPositionAndRotation(Figure.Spot, Quaternion.Euler(0f, 180f + Turn, 0f));
                // (its animator writes the pose it stands in before it is drawn)
                for (var i = 0; i < 3 && page.IsOpen; i++) yield return null;
                if (!page.IsOpen) yield break;
                far = Towers();
                Draw(figure, far);
                picture = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32) { name = "old print" };
                Graphics.Blit(figure.Texture, picture);
            }
            finally
            {
                if (far != null) Object.Destroy(far);
                figure.Dispose();
            }
            var card = Last = ui.Open(new PrintCard(picture, taken: false));
            while (page.IsOpen && card.IsOpen) { card.Tick(Mathf.Min(0.05f, Time.unscaledDeltaTime)); yield return null; }
            if (card.IsOpen) ui.Dismiss(card);
        }

        private static void Draw(Figure figure, GameObject far)
        {
            var anim = figure.Body.GetComponentInChildren<Animator>();
            var head = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            // the middle of the picture: the mouth's height, the brow and the collarbones about even from it
            var at = (head != null ? head.position : Figure.Spot + Vector3.up * 1.55f * figure.Scale) + Vector3.up * 0.02f;
            var away = Tall * 0.5f / Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad);
            var cam = Studio.Camera;
            var from = at + new Vector3(0f, 0.06f, -away);
            cam.fieldOfView = Lens;
            cam.backgroundColor = Figure.Backdrop;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            // (the towers stand across the view, as wide as the lens sees there and a little over)
            var deep = away + 1.6f;
            var tall = 2f * deep * Mathf.Tan(Lens * 0.5f * Mathf.Deg2Rad) * 1.02f;
            far.transform.SetPositionAndRotation(cam.transform.position + cam.transform.forward * deep, cam.transform.rotation);
            far.transform.localScale = new Vector3(tall * Width / Height, tall, 1f);
            Studio.Light(Vector3.back);   // (from the picture's right: the shadows on the face fall left)
            Studio.Render(figure.Texture);
        }

        // ---- the towers ----------------------------------------------------------------------------------------------------------

        private static Sprite _towers;

        /// <summary>A sprite of them one unit each way, on the studio's layer.</summary>
        private static GameObject Towers()
        {
            if (_towers == null)
            {
                const int wide = 160, tall = 120;
                var tex = new Texture2D(wide, tall, TextureFormat.RGBA32, false) { name = "old print towers", wrapMode = TextureWrapMode.Clamp };
                var px = new Color[wide * tall];
                for (var y = 0; y < tall; y++) for (var x = 0; x < wide; x++) px[y * wide + x] = Far((x + 0.5f) / wide, (y + 0.5f) / tall);
                tex.SetPixels(px);
                tex.Apply(false, true);
                _towers = Sprite.Create(tex, new Rect(0, 0, wide, tall), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            }
            var at = new GameObject("old print towers") { layer = Studio.Layer };
            var go = new GameObject("sprite") { layer = Studio.Layer };
            go.transform.SetParent(at.transform, false);
            go.transform.localScale = new Vector3(1f / 160f, 1f / 120f, 1f);
            go.AddComponent<SpriteRenderer>().sprite = _towers;
            return at;
        }

        /// <summary>Each tower: its middle and half its width across the picture, its top, and how near (0 far, 1 near).</summary>
        private static readonly (float X, float Half, float Top, float Near)[] Stand =
        {
            (0.05f, 0.045f, 0.60f, 0f), (0.155f, 0.028f, 0.74f, 0f), (0.30f, 0.04f, 0.52f, 0f), (0.40f, 0.026f, 0.68f, 0f), (0.61f, 0.035f, 0.60f, 0f),
            (0.70f, 0.024f, 0.80f, 0f), (0.80f, 0.04f, 0.56f, 0f), (0.965f, 0.03f, 0.70f, 0f), (0.225f, 0.052f, 0.90f, 0.5f), (0.885f, 0.05f, 0.94f, 0.5f),
            (0.075f, 0.072f, 1.4f, 1f), (0.505f, 0.06f, 1.4f, 0.35f),
        };

        private static float Smooth(float a, float b, float x) { var t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>The city's colour at a point of the picture (0..1, from the bottom left): a hazy sky, the towers lit from the left,
        /// their floors only just told apart, and the lamp on its post.</summary>
        private static Color Far(float u, float v)
        {
            var haze = new Color(0.80f, 0.735f, 0.635f);
            var c = Color.Lerp(new Color(0.83f, 0.76f, 0.655f), new Color(0.545f, 0.60f, 0.655f), Smooth(0.25f, 1f, v));
            foreach (var (x, half, top, near) in Stand)
            {
                var edge = 0.010f + 0.008f * near;
                var over = Smooth(-edge, edge, half - Mathf.Abs(u - x)) * Smooth(-0.012f, 0.012f, top - v);
                if (over <= 0f) continue;
                var t = Color.Lerp(new Color(0.70f, 0.64f, 0.55f), new Color(0.36f, 0.375f, 0.40f), Smooth(-0.12f, 0.12f, (u - x) / half - 0.1f));
                t *= 1f + 0.10f * Mathf.Sin(v * (120f + 40f * near) + x * 9f) * (0.35f + 0.65f * near);
                t = Color.Lerp(t, haze, (0.62f - 0.42f * near) * (1f - 0.35f * v));
                c = Color.Lerp(c, t, over);
            }
            var post = Smooth(-0.006f, 0.006f, 0.008f - Mathf.Abs(u - 0.735f)) * Smooth(0f, 0.02f, 0.80f - v);
            c = Color.Lerp(c, new Color(0.17f, 0.165f, 0.16f), post * 0.85f);
            var du = (u - 0.735f) / 0.055f; var dv = (v - 0.83f) / 0.07f;
            var lamp = Mathf.Exp(-(du * du + dv * dv));
            return new Color(Mathf.Clamp01(c.r + lamp * 0.45f), Mathf.Clamp01(c.g + lamp * 0.36f), Mathf.Clamp01(c.b + lamp * 0.20f), 1f);
        }
    }
}
