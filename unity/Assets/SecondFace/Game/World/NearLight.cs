using SecondFace.Core.World;
using UnityEngine;

namespace SecondFace.Game.World
{
    /// <summary>
    /// What eyes grown used to the dark see round whoever is played. A night is set so that ordinary earth reads on a phone
    /// (Core Sky), but a ruin's black boards and burnt walls give a quarter of that back, and on the emulated phone (2026-12-26)
    /// half of such a picture lay under 25 of 255: nobody finds a box in it. So the ground near the player gets as much again
    /// as the moon gives it, fading out some twelve metres off, and less the more light there is already: nothing by day or in
    /// a lit room, and next to nothing beside a lamp. It hangs high, so a roof or a wall's top is lit hardly more than the
    /// ground is. It is for the player's eye alone: nobody in the world sees by it (<see cref="Is"/>, Watchers).
    /// </summary>
    [DefaultExecutionOrder(45)]
    public sealed class NearLight : MonoBehaviour
    {
        /// <summary>How high it hangs, how far it reaches down, the cone's whole angle; how fast it comes and goes (its whole strength in so many seconds).</summary>
        public const float Height = 20f, Reach = 34f, Cone = 64f, Eases = 1.5f;
        public const string Name = "near light";

        public SkyController Sky;
        public Light Light { get; private set; }
        /// <summary>Whether a light is this one (it lights the picture, not the player).</summary>
        public static bool Is(Light l) => l != null && l.name == Name;

        /// <summary>How strong the engine's light must be for that much at its foot: by the square of the way, to nothing at its reach.</summary>
        public static float Strength(float wanted)
        {
            var q = Height * Height / (Reach * Reach); var end = 1f - q * q;
            return Core.World.Sky.NearAdds * Core.World.Sky.MoonLit * wanted * Height * Height / (end * end);
        }

        private float _wanted, _beside, _readAt; private Vector3 _was;

        private void LateUpdate()
        {
            if (Sky == null || Sky.World == null || Sky.Look == null) return;
            var focus = Sky.World.Focus;
            if (Time.unscaledTime >= _readAt) { _readAt = Time.unscaledTime + 0.2f; _beside = PlaceDressing.Lamplight(focus); }
            var to = Core.World.Sky.NearWanted(Sky.Look) * (1f - _beside);
            // (someone set down elsewhere, or an hour that jumped: at once)
            _wanted = (focus - _was).sqrMagnitude > 25f || Light == null ? to : Mathf.MoveTowards(_wanted, to, Time.unscaledDeltaTime / Eases); _was = focus;
            if (Light == null)
            {
                if (_wanted <= 0f) return;
                Light = new GameObject(Name).AddComponent<Light>();
                Light.transform.SetParent(transform, false);
                Light.type = LightType.Spot; Light.shadows = LightShadows.None; Light.range = Reach; Light.spotAngle = Cone; Light.innerSpotAngle = 0f;
                Light.color = new Color(0.90f, 0.93f, 1f);
                Light.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            }
            Light.enabled = _wanted > 0f;
            if (!Light.enabled) return;
            Light.intensity = Strength(_wanted);
            Light.transform.position = focus + Vector3.up * Height;
        }
    }
}
