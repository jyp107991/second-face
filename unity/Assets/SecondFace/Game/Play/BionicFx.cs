using System.Collections;
using UnityEngine;

namespace SecondFace.Game.Play
{
    /// <summary>What an implant's use looks like (COMBAT.md C8), from light and lines alone: a ring of heat going out over the ground for a
    /// scan, a signal jumping between two people for a link, a steady line for a read, a flare on the body for an overclock or a bolt, and
    /// the stutter of one that has gone wrong. One line and one light, made on first use and reused.</summary>
    public sealed class BionicFx
    {
        public static readonly Color Heat = new(1f, 0.52f, 0.2f, 1f), Signal = new(0.35f, 0.85f, 1f, 1f), Drive = new(1f, 0.78f, 0.35f, 1f), Fault = new(1f, 0.25f, 0.18f, 1f);

        private const int RingPoints = 56, ArcPoints = 14;
        private readonly Transform _parent;
        private LineRenderer _line;
        private Light _light;
        private static Material _look;

        public BionicFx(Transform parent) { _parent = parent; }

        /// <summary>Uses shown since the game began (tests read it).</summary>
        public static int Shown { get; private set; }

        private void Ready()
        {
            if (_line == null)
            {
                _line = new GameObject("bionic line").AddComponent<LineRenderer>();
                _line.transform.SetParent(_parent, false);
                if (_look == null) _look = new Material(Shader.Find("Sprites/Default")) { name = "bionic lines" };
                _line.sharedMaterial = _look;
                _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _line.receiveShadows = false;
                _line.enabled = false;
            }
            if (_light == null)
            {
                _light = new GameObject("bionic light").AddComponent<Light>();
                _light.transform.SetParent(_parent, false);
                _light.type = LightType.Point; _light.range = 4f; _light.shadows = LightShadows.None;
                _light.enabled = false;
            }
        }

        private void Lit(Vector3 at, Color c, float power) { _light.transform.position = at; _light.color = c; _light.intensity = power; _light.enabled = power > 0.01f; }

        public void Off() { if (_line != null) _line.enabled = false; if (_light != null) _light.enabled = false; }

        /// <summary>A ring over the ground from a body out to a reach, thinning as it goes.</summary>
        public IEnumerator Ring(Vector3 centre, float reach, Color c, float seconds)
        {
            Ready(); Shown++;
            _line.loop = true; _line.positionCount = RingPoints; _line.enabled = true;
            for (var t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                var r = Mathf.Lerp(0.4f, reach, 1f - (1f - t) * (1f - t));
                for (var i = 0; i < RingPoints; i++)
                {
                    var a = i * Mathf.PI * 2f / RingPoints;
                    _line.SetPosition(i, centre + new Vector3(Mathf.Cos(a) * r, 0.25f, Mathf.Sin(a) * r));
                }
                _line.startWidth = _line.endWidth = Mathf.Lerp(0.16f, 0.05f, t);
                _line.startColor = _line.endColor = new Color(c.r, c.g, c.b, 1f - t);
                Lit(centre + Vector3.up * 1.6f, c, 4f * (1f - t));
                yield return null;
            }
            Off();
        }

        /// <summary>A line between two people: jumping (a link feeling its way in) or steady (a read).</summary>
        public IEnumerator Between(Vector3 from, Vector3 to, Color c, float seconds, bool jumps)
        {
            Ready(); Shown++;
            _line.loop = false; _line.positionCount = ArcPoints; _line.enabled = true;
            var side = Vector3.Cross(to - from, Vector3.up).normalized;
            for (var t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                for (var i = 0; i < ArcPoints; i++)
                {
                    var k = i / (float)(ArcPoints - 1);
                    var off = jumps ? Mathf.Sin(i * 2.7f + Mathf.Floor(t * 9f) * 1.9f) * 0.16f * Mathf.Sin(k * Mathf.PI) : 0f;
                    _line.SetPosition(i, Vector3.Lerp(from, to, k) + side * off + Vector3.up * (off * 0.6f));
                }
                _line.startWidth = _line.endWidth = jumps ? 0.05f : 0.025f;
                _line.startColor = new Color(c.r, c.g, c.b, 0.5f); _line.endColor = new Color(c.r, c.g, c.b, 1f);
                Lit(to, c, jumps ? 2f + 2f * Mathf.Abs(Mathf.Sin(t * 28f)) : 2f * (1f - t));
                yield return null;
            }
            Off();
        }

        /// <summary>A flare on a body that dies away; stuttering for one that has gone wrong.</summary>
        public IEnumerator Flare(Transform body, Color c, float seconds, bool stutters)
        {
            if (body == null) yield break;
            Ready(); Shown++;
            for (var t = 0f; t < 1f && body != null; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                Lit(body.position + Vector3.up * 1.3f + body.forward * 0.35f, c, (stutters ? (Mathf.Sin(t * 46f) > 0f ? 5f : 0.4f) : 5f) * (1f - t));
                yield return null;
            }
            Off();
        }
    }
}
