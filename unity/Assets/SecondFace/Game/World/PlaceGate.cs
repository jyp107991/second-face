using UnityEngine;
using UnityEngine.AI;

namespace SecondFace.Game.World
{
    /// <summary>What the story keeps shut for now: a gate across a street (Core PlaceGates), which stands, and holds the way, until its
    /// exit's condition holds; or a door of the map's own (Core PlaceGates.Doors), which then swings open on its hinge; or a great thing the
    /// story brings in and takes away (Core PlaceStands).</summary>
    public sealed class PlaceGate : MonoBehaviour
    {
        /// <summary>The exit it stands at (Core PlaceExits: map#number); null for a door.</summary>
        public string Way;
        /// <summary>The map whose door it is, and the door's id there; null for a street's gate.</summary>
        public string Map, Door;
        /// <summary>What stands there only while the story has it there (<see cref="Map"/>'s, by its name); null for a gate or a door.</summary>
        public string Thing;
        /// <summary>How far the door swings open (degrees about its hinge).</summary>
        public float Swing;
        /// <summary>The leaf's middle at its foot, in its own metres.</summary>
        public Vector3 Middle;

        public const float Takes = 0.9f;
        /// <summary>What a finger finds at the door while it is shut.</summary>
        public GameObject Tap { get; set; }
        public bool Shut { get; private set; }

        private bool _known;
        private float _yaw, _from, _to, _t = 1f;

        /// <summary>The door as the story has it: at once when it is first seen, on its hinge after. True when it begins to move.</summary>
        public bool Stand(bool shut)
        {
            var first = !_known;
            if (first) { _known = true; _yaw = transform.localEulerAngles.y; }
            else if (shut == Shut) { Show(); return false; }
            Shut = shut; Show();
            if (TryGetComponent<NavMeshObstacle>(out var block)) block.enabled = shut;
            _from = Turned; _to = shut ? 0f : Swing; _t = first ? 1f : 0f;
            if (first) Turn(_to); else enabled = true;
            return !first;
        }

        private void Show() { if (Tap != null && Tap.activeSelf != Shut) Tap.SetActive(Shut); }

        /// <summary>How far it stands open now (degrees).</summary>
        public float Turned { get; private set; }

        private void Turn(float to) { Turned = to; transform.localRotation = Quaternion.Euler(0f, _yaw + to, 0f); }

        private void Update()
        {
            if (_t >= 1f) { enabled = false; return; }
            _t = Mathf.Min(1f, _t + Time.deltaTime / Takes);
            Turn(Mathf.LerpAngle(_from, _to, Mathf.SmoothStep(0f, 1f, _t)));
        }
    }
}
