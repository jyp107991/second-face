using System;
using System.Collections.Generic;
using SecondFace.Core.Input;
using SecondFace.Game.UI;
using SecondFace.Game.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecondFace.Game.Play
{
    /// <summary>
    /// The touch controls (BUILD_PLAN §6.F.2, step 25): the fingers on the screen each frame go through Core
    /// <see cref="Gestures"/>; one finger drags the camera round (<see cref="OrbitRig.Orbit"/>), a tap on the ground sends
    /// the walker there and a tap on a person or thing (<see cref="Interactable"/>) is <see cref="Tapped"/> (the radial
    /// opens there), a double tap on the walker brings the camera back to them, two fingers pinch the distance and
    /// pan the view over the ground. A touch that begins on the interface (<see cref="UIService.Covers"/>) or the debug
    /// overlay is theirs. A finger that came and went between two frames is a tap too (a phone that hitches loses none). With a mouse (the editor,
    /// a desktop): the left button is a finger, the wheel zooms, the right button pans.
    /// </summary>
    public sealed class TouchInput : MonoBehaviour, WorldOrigin.IRebase
    {
        /// <summary>The floating origin's rebase (§19.1): the last tap's ground point moves with the world.</summary>
        public void OnRebase(Vector3 d) { if (LastTap is { } t) LastTap = t + d; }

        public OrbitRig Rig;
        public Walker Walker;
        public Camera Camera;
        /// <summary>How near a tap must fall to the walker on screen to be a tap on them, pixels of a screen 720 high.</summary>
        public float OnWalkerPixels = 70f;
        /// <summary>Gestures move the camera only: a tap neither walks nor opens anything (photo mode, P5.3l).</summary>
        public bool CameraOnly;

        public Gestures Gestures { get; } = new();
        /// <summary>A tap landed on a person or thing: it and the screen point (pixels, origin bottom-left). With no
        /// listener the tap walks there as on the ground.</summary>
        public event Action<Interactable, Vector2> Tapped;
        /// <summary>While set (a fight), a tap on the ground goes here instead of walking the walker there.</summary>
        public Func<Vector3, bool> GroundTap;
        /// <summary>The ground was held under a finger (Unity's point).</summary>
        public Action<Vector3> GroundHeld;
        /// <summary>A tap on the ground asked for somewhere deep water keeps the walker from (they go as near as they can, or nowhere).</summary>
        public event Action TooDeep;
        /// <summary>The last point a tap sent the walker to (tests read it).</summary>
        public Vector3? LastTap { get; private set; }

        private readonly List<Finger> _down = new();
        private readonly HashSet<int> _ignored = new();
        // the finger last looked at in each of the screen's slots, and the taps that began and ended since the last frame
        private readonly List<int> _met = new();
        private readonly List<Vector2> _quick = new();
        private Touchscreen _screen;
        private bool _wasDragging, _mouseIgnored;
        private Vector2? _rightLast;

        private void OnEnable() => Meet();

        /// <summary>The fingers of before are not taps of now.</summary>
        private void Meet()
        {
            _screen = Touchscreen.current; _met.Clear();
            if (_screen != null) foreach (var t in _screen.touches) _met.Add(t.touchId.ReadValue());
        }

        /// <summary>The fingers down now go to <see cref="_down"/>; a touch that is over and was never seen down goes to
        /// <see cref="_quick"/> if it stood still (<c>wasPressedThisFrame</c> would miss the first of a screen just found, by its own words).</summary>
        private void Fingers(Touchscreen screen)
        {
            if (screen != _screen) { _screen = screen; _met.Clear(); }   // (a screen found since: all its touches are new)
            var touches = screen.touches;
            while (_met.Count < touches.Count) _met.Add(0);
            for (var i = 0; i < touches.Count; i++)
            {
                var t = touches[i]; var id = t.touchId.ReadValue();
                var met = _met[i] == id; _met[i] = id;
                var p = t.position.ReadValue();
                if (!t.press.isPressed)
                {
                    _ignored.Remove(id);
                    if (met || t.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Ended) continue;
                    var from = t.startPosition.ReadValue();
                    // the button under it may have closed its page already: what a finger did there is not a tap on the world behind
                    var page = UIService.Instance != null && Time.frameCount - UIService.Instance.ChangedFrame <= 1;
                    if (!page && (p - from).magnitude <= Gestures.MovePixels * Gestures.Scale && !Covered(from)) _quick.Add(p);
                    continue;
                }
                if (!met && Covered(p)) _ignored.Add(id);
                if (!_ignored.Contains(id)) _down.Add(new Finger(id, p.x, p.y));
            }
        }

        private void Update()
        {
            if (Rig == null || Camera == null) { Meet(); return; }
            _down.Clear(); _quick.Clear();
            Gestures.Scale = Camera.pixelHeight / 720f;
            if (Touchscreen.current is { } screen) Fingers(screen);
            var mouse = Mouse.current;
            if (_down.Count == 0 && mouse != null)
            {
                var p = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) _mouseIgnored = Covered(p);
                if (mouse.leftButton.isPressed && !_mouseIgnored) _down.Add(new Finger(-1, p.x, p.y));
                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) Rig.Zoom(Mathf.Exp(scroll * 0.0015f));
                if (mouse.rightButton.isPressed)
                {
                    if (_rightLast is { } last) PanScreen(last, p);
                    _rightLast = p;
                }
                else _rightLast = null;
            }
            Gestures.Update(Time.unscaledTime, _down);
            Apply();
            if (_down.Count > 0) return;
            foreach (var q in _quick)
            {
                _down.Add(new Finger(int.MaxValue, q.x, q.y));
                Gestures.Update(Time.unscaledTime, _down);
                _down.Clear();
                Gestures.Update(Time.unscaledTime, _down);
                Apply();
            }
        }

        /// <summary>Whether a finger coming down here belongs to the interface or the debug overlay.</summary>
        private static bool Covered(Vector2 p) =>
            (UIService.Instance != null && UIService.Instance.Covers(p)) || (DebugOverlay.Instance != null && DebugOverlay.Instance.Covers(p));

        private void Apply()
        {
            var g = Gestures;
            // the same swipe turns the view as far on every screen
            if (g.Dragging) Rig.Orbit(g.DragX / g.Scale, g.DragY / g.Scale, Time.unscaledDeltaTime);
            else if (_wasDragging) Rig.Release();
            _wasDragging = g.Dragging;
            if (_down.Count >= 2)
            {
                var c = new Vector2((_down[0].X + _down[1].X) / 2, (_down[0].Y + _down[1].Y) / 2);
                if (!Mathf.Approximately(g.Pinch, 1f)) Rig.Zoom(g.Pinch);
                if (g.PanX != 0 || g.PanY != 0) PanScreen(c - new Vector2(g.PanX, g.PanY), c);
            }
            if (g.DoubleTap is { } d)
            {
                if (CameraOnly || OnWalker(d.x, d.y)) Rig.Recentre(); else Send(d.x, d.y);
            }
            if (g.Tap is { } t && !CameraOnly) Tap(new Vector2(t.x, t.y));
            if (g.LongPress is { } l && !CameraOnly && GroundHeld != null && GroundTap == null && Walker != null)
            {
                var ray = Camera.ScreenPointToRay(new Vector3(l.x, l.y, 0));
                if (Interactable.Near(Camera, new Vector2(l.x, l.y), Walker.transform) != null) return;   // (a person or a thing, held a moment)
                if (Interactable.Ground(ray, out var hit)) GroundHeld(hit.point);
                else if (new Plane(Vector3.up, Walker.transform.position).Raycast(ray, out var e)) GroundHeld(ray.GetPoint(e));
            }
        }

        /// <summary>A tap: on a person or thing it is theirs (<see cref="Tapped"/>), on the ground the walker goes there.</summary>
        public void Tap(Vector2 screen)
        {
            var it = Tapped != null ? Interactable.Near(Camera, screen, Walker != null ? Walker.transform : null) : null;
            if (it != null) Tapped(it, screen);
            else Send(screen.x, screen.y);
        }

        /// <summary>The ground under two screen points: the view moves so the ground under the fingers stays there.</summary>
        private void PanScreen(Vector2 from, Vector2 to)
        {
            var plane = new Plane(Vector3.up, Rig.Target.position);
            var a = Camera.ScreenPointToRay(from); var b = Camera.ScreenPointToRay(to);
            if (!plane.Raycast(a, out var ea) || !plane.Raycast(b, out var eb)) return;
            Rig.PanBy(a.GetPoint(ea) - b.GetPoint(eb));
        }

        private bool OnWalker(float x, float y)
        {
            if (Walker == null) return false;
            var s = Camera.WorldToScreenPoint(Walker.transform.position + Vector3.up * 1.0f);
            return s.z > 0 && Vector2.Distance(new Vector2(s.x, s.y), new Vector2(x, y)) <= OnWalkerPixels * Gestures.Scale;
        }

        /// <summary>A tap on the ground: the walker goes to the walkable point nearest where the ray meets the ground.</summary>
        public bool Send(float x, float y)
        {
            if (Walker == null) return false;
            var ray = Camera.ScreenPointToRay(new Vector3(x, y, 0));
            Vector3 point;
            if (Interactable.Ground(ray, out var hit)) point = hit.point;
            else
            {
                var plane = new Plane(Vector3.up, Walker.transform.position);
                if (!plane.Raycast(ray, out var e)) return false;
                point = ray.GetPoint(e);
            }
            LastTap = point;
            if (GroundTap != null) return GroundTap(point);
            var goes = Walker.GoTo(point);
            if (TooDeep != null && DeepWater.Stops(Walker.transform.position, point)) TooDeep();
            return goes;
        }
    }
}
