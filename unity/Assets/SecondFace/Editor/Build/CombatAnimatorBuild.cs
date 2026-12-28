using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SecondFace.Core.Combat;
using SecondFace.Game.Fighting;
using SecondFace.Game.People;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SecondFace.EditorTools
{
    /// <summary>
    /// The fight's motion and weapons, built by code (COMBAT.md A1–A8; nothing here is made by hand):
    /// <list type="bullet">
    /// <item>The fight's Animator layers on the people's own controller (People/Locomotion.controller: every person can be
    /// in a fight, and one controller keeps every crossfade smooth and every IK pass): "Combat" (the whole body, override,
    /// weight 0 until a fight raises it) and "CombatArms" (the weapon carried over the walk: arms and fingers only), every
    /// state from Core <see cref="CombatMotion.States"/>, one per clip (a women's take as "&lt;state&gt;_f"), each at its own
    /// speed times "CombatRate" (the fight's pace), and every one-shot going on by itself where the table says (the weapon's
    /// idle or its crouch by "CombatArms" and "CombatCrouch", or a named state) at its cut, so no state is left hanging. The
    /// layers carry "combat_v&lt;Version&gt;"; LocomotionBuild clears every layer when it builds the controller again, and
    /// the import of the rebuilt controller puts these back (CombatImportPostprocessor).</item>
    /// <item>The weapons: each staged model's materials (URP Lit from its BaseColor, Normal and Mask: R metallic, G occlusion,
    /// A smoothness; the bottle's glass transparent, premultiplied) in both lore paints, remapped onto the model by name.</item>
    /// <item>The set (Combat/CombatSet.asset): the controller, the weapons with their grip, muzzle, tip and butt points (the
    /// sidecars' <c>points_unity</c>) and the model's place in that frame fitted from its own nulls, each clip's length and beats (impact, release, fire, the magazine) as normalized
    /// times; given to WorldAssets.Combat so the game's fights use it.</item>
    /// </list>
    /// </summary>
    public static class CombatAnimatorBuild
    {
        public const string SetPath = "Assets/SecondFace/Combat/CombatSet.asset";
        public const string MaskPath = "Assets/SecondFace/Combat/CombatArms.mask";
        public const string WorldAssetsPath = "Assets/SecondFace/World/WorldAssets.asset";
        public static string VersionParam => $"combat_v{CombatMotion.Version}";

        [MenuItem("Second Face/Build the fight's motion and weapons")]
        public static void BuildMenu() => Build(true);

        /// <summary>For the command line (tools/unity/editor.sh run): built again whatever its version.</summary>
        public static void Rebuild() => Build(true);

        /// <summary>For the command line: the set's clip facts only (beats, plant records) from the sidecars; the controller
        /// is not touched (a forced rebuild of the layers is what lost the base layer's motion once, docs/COMBAT_ROOT_CAUSE.md 10).</summary>
        public static void RefreshFacts()
        {
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(SetPath);
            if (set == null) { Debug.LogError("CombatAnimatorBuild: no CombatSet to refresh"); return; }
            set.Clips = Facts();
            set.TurnStamp = Turns(set.Clips);
            set.SeatStamp = Seats(set);
            EditorUtility.SetDirty(set);
            var stance = StanceParams(AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath));
            AssetDatabase.SaveAssets();
            Debug.Log($"CombatAnimatorBuild: stance parameters added: {stance}");
            Debug.Log($"CombatAnimatorBuild: facts refreshed: {set.Clips.Length} clips, {set.Clips.Count(c => c.DownL.Length > 0 || c.DownR.Length > 0)} with a plant record, {set.Clips.Count(c => c.Turns.Length > 0)} with turns");
        }

        /// <summary>RF's parameters (<see cref="StanceWidth"/>; B79, B107) on the people's controller, each added if it is missing:
        /// the clips that carry the stance curves drive them, and they read 0 where none plays. Nothing else on the controller is
        /// touched (no layer is rebuilt). Returns how many were added.</summary>
        public static int StanceParams(AnimatorController ctl)
        {
            if (ctl == null) return 0;
            var added = 0;
            foreach (var n in new[] { StanceWidth.OnParam, StanceWidth.LeftParam, StanceWidth.RightParam, StanceWidth.WeightParam })
                if (!ctl.parameters.Any(p => p.name == n)) { ctl.AddParameter(n, AnimatorControllerParameterType.Float); added++; }
            if (added > 0) EditorUtility.SetDirty(ctl);
            return added;
        }

        public static CombatSet Build(bool force)
        {
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
            if (ctl == null) ctl = LocomotionBuild.Build() as AnimatorController;
            if (ctl == null) { Debug.LogError("CombatAnimatorBuild: no locomotion controller"); return null; }
            AddLayers(ctl, force);
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(SetPath);
            var fresh = set == null;
            if (fresh) set = ScriptableObject.CreateInstance<CombatSet>();
            set.Version = CombatMotion.Version;
            set.Controller = ctl;
            set.Clips = Facts();
            set.TurnStamp = Turns(set.Clips);
            set.SeatStamp = Seats(set);
            set.Weapons = Weapons();
            if (fresh) AssetDatabase.CreateAsset(set, SetPath); else EditorUtility.SetDirty(set);
            var world = AssetDatabase.LoadAssetAtPath<SecondFace.Game.World.WorldAssets>(WorldAssetsPath);
            if (world != null && world.Combat != set) { world.Combat = set; EditorUtility.SetDirty(world); }
            AssetDatabase.SaveAssets();
            Debug.Log($"CombatAnimatorBuild: {CombatMotion.States.Length} states on {ctl.name}, {set.Clips.Length} clips, {set.Weapons.Length} weapons");
            return set;
        }

        /// <summary>The controller carries this version's fight layers.</summary>
        public static bool HasLayers(AnimatorController ctl) =>
            ctl != null && ctl.parameters.Any(p => p.name == VersionParam) && ctl.layers.Any(l => l.name == CombatMotion.FullLayer) && ctl.layers.Any(l => l.name == CombatMotion.ArmsLayer)
            && ctl.layers.Length > 0 && ctl.layers[0].stateMachine.states.Any(s => s.state.name == CombatMotion.StanceBase);

        /// <summary>The fight's clips are in (every state's clip imported): a fresh checkout imports them before the
        /// controller is rebuilt.</summary>
        public static bool ClipsImported() => CombatMotion.States.All(s => Clip(s.Clip) != null && Clip(s.ClipFor(true)) != null);

        public static AnimationClip Clip(string name)
        {
            var path = $"{CombatMotion.Folder}/{name}.fbx";
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
        }

        // ------------------------------------------------------------------------------------------- the layers

        public static void AddLayers(AnimatorController ctl, bool force)
        {
            if (!force && HasLayers(ctl)) return;
            // the old fight layers out, with everything they made in the asset
            for (var i = ctl.layers.Length - 1; i >= 0; i--)
            {
                var l = ctl.layers[i];
                if (l.name != CombatMotion.FullLayer && l.name != CombatMotion.ArmsLayer) continue;
                var sm = l.stateMachine;
                ctl.RemoveLayer(i);
                Purge(ctl, sm);
            }
            var keep = ctl.parameters.Where(p => !p.name.StartsWith("combat_v") && p.name != CombatMotion.ArmsParam && p.name != CombatMotion.CrouchParam && p.name != CombatMotion.RateParam
                && p.name != StanceWidth.OnParam && p.name != StanceWidth.LeftParam && p.name != StanceWidth.RightParam && p.name != StanceWidth.WeightParam).ToArray();
            ctl.parameters = keep;
            ctl.AddParameter(CombatMotion.ArmsParam, AnimatorControllerParameterType.Int);
            ctl.AddParameter(CombatMotion.CrouchParam, AnimatorControllerParameterType.Bool);
            ctl.AddParameter(new AnimatorControllerParameter { name = CombatMotion.RateParam, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ctl.AddParameter(VersionParam, AnimatorControllerParameterType.Bool);
            StanceParams(ctl);
            Layer(ctl, CombatMotion.FullLayer, null);
            Layer(ctl, CombatMotion.ArmsLayer, ArmsMask());
            StanceBase(ctl);
            EditorUtility.SetDirty(ctl);
            AssetDatabase.SaveAssets();
        }

        /// <summary>The base layer's state for the fight's stance (<see cref="CombatMotion.StanceBase"/>): the base's own
        /// locomotion (its default state's motion, speed and parameter) without Foot IK, which Unity applies by the base
        /// layer's state under the fight's layers too. Fighter moves the base into it while the stance has the body and back
        /// after, at the same phase.</summary>
        private static void StanceBase(AnimatorController ctl)
        {
            var sm = ctl.layers[0].stateMachine;
            var loco = sm.defaultState;
            if (loco == null || loco.motion == null) { Debug.LogError("CombatAnimatorBuild: the base layer has no default state with a motion for the fight's stance"); return; }
            // (updated in place, never removed: AnimatorStateMachine.RemoveState destroys the state's blend tree with it, and the
            // two states share the locomotion's tree: a second build left every person's locomotion with no motion, 2026-11-18)
            var st = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == CombatMotion.StanceBase) ?? sm.AddState(CombatMotion.StanceBase);
            st.motion = loco.motion;
            st.speed = loco.speed;
            st.speedParameterActive = loco.speedParameterActive;
            st.speedParameter = loco.speedParameter;
            st.writeDefaultValues = loco.writeDefaultValues;
            st.iKOnFeet = false;
        }

        private static void Purge(AnimatorController ctl, AnimatorStateMachine sm)
        {
            if (sm == null) return;
            var path = AssetDatabase.GetAssetPath(ctl);
            var doomed = new List<Object> { sm };
            foreach (var cs in sm.states)
            {
                doomed.Add(cs.state);
                if (cs.state.motion is BlendTree bt) doomed.Add(bt);
                doomed.AddRange(cs.state.transitions);
            }
            doomed.AddRange(sm.anyStateTransitions);
            doomed.AddRange(sm.entryTransitions);
            foreach (var o in doomed)
            {
                if (o == null) continue;
                if (AssetDatabase.GetAssetPath(o) == path) AssetDatabase.RemoveObjectFromAsset(o);
                Object.DestroyImmediate(o, true);
            }
        }

        /// <summary>A fight layer: an empty "none" (the default; the layer weighs nothing at rest) and every state of the
        /// table on it, each going on where the table says.</summary>
        private static void Layer(AnimatorController ctl, string name, AvatarMask mask)
        {
            ctl.AddLayer(name);
            var layers = ctl.layers;
            var index = layers.Length - 1;
            layers[index].defaultWeight = 0f;
            layers[index].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[index].avatarMask = mask;
            layers[index].iKPass = false;
            ctl.layers = layers;
            var sm = ctl.layers[index].stateMachine;
            var none = sm.AddState(CombatMotion.None);
            none.writeDefaultValues = false;
            sm.defaultState = none;
            var made = new Dictionary<string, AnimatorState>();
            foreach (var s in CombatMotion.States.Where(s => s.Layer == name))
                foreach (var female in new[] { false, true })
                {
                    var anim = s.AnimName(female);
                    if (made.ContainsKey(anim)) continue;
                    var clip = Clip(s.ClipFor(female));
                    if (clip == null) { Debug.LogWarning($"CombatAnimatorBuild: {s.Name}: no clip {s.ClipFor(female)} imported"); continue; }
                    var st = sm.AddState(anim);
                    st.motion = clip;
                    st.writeDefaultValues = false;
                    st.iKOnFeet = false;
                    st.speed = s.Speed;
                    st.speedParameterActive = true;
                    st.speedParameter = CombatMotion.RateParam;
                    st.tag = s.Gate ?? "";
                    made[anim] = st;
                }
            // where each one-shot goes when it ends (by the weapon held, and crouched or not)
            foreach (var s in CombatMotion.States.Where(s => s.Layer == name && s.Then != null))
                foreach (var female in new[] { false, true })
                {
                    if (!made.TryGetValue(s.AnimName(female), out var from)) continue;
                    if (from.transitions.Length > 0) continue;   // (one sex's state shared by both: done)
                    var exit = Mathf.Min(s.CutFor(female), 0.97f);
                    var back = s.BackFor(female);
                    if (s.Then == CombatMotion.None) { Exit(from, none, exit, back); continue; }
                    if (s.Then != CombatMotion.ToIdle && s.Then != CombatMotion.ToCover)
                    {
                        var to = CombatMotion.State(s.Then);
                        if (to != null && made.TryGetValue(to.AnimName(female), out var target)) Exit(from, target, exit, back);
                        continue;
                    }
                    foreach (Arms arms in System.Enum.GetValues(typeof(Arms)))
                        foreach (var crouched in s.Then == CombatMotion.ToCover ? new[] { true } : new[] { false, true })
                        {
                            var to = CombatMotion.State(CombatMotion.Next(s, arms, crouched));
                            if (to == null || !made.TryGetValue(to.AnimName(female), out var target)) continue;
                            var t = Exit(from, target, exit, back);
                            t.AddCondition(AnimatorConditionMode.Equals, (int)arms, CombatMotion.ArmsParam);
                            if (s.Then == CombatMotion.ToIdle) t.AddCondition(crouched ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, CombatMotion.CrouchParam);
                        }
                }
        }

        private static AnimatorStateTransition Exit(AnimatorState from, AnimatorState to, float at, float back)
        {
            var t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = at;
            t.duration = back;
            t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            return t;
        }

        /// <summary>The arms and the fingers (the weapon carried over the locomotion's walk; the legs, hips, trunk and head
        /// are the walk's).</summary>
        public static AvatarMask ArmsMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            var fresh = mask == null;
            if (fresh) mask = new AvatarMask();
            for (var p = 0; p < (int)AvatarMaskBodyPart.LastBodyPart; p++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)p, false);
            foreach (var p in new[] { AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                mask.SetHumanoidBodyPartActive(p, true);
            if (fresh) AssetDatabase.CreateAsset(mask, MaskPath); else EditorUtility.SetDirty(mask);
            return mask;
        }

        // ------------------------------------------------------------------------------------------- the clips' facts

        public static CombatSet.ClipFacts[] Facts()
        {
            var l = new List<CombatSet.ClipFacts>();
            foreach (var c in CombatMotion.Clips)
            {
                var json = $"{CombatMotion.Folder}/{c.Name}.json";
                if (!File.Exists(json)) continue;
                var side = JObject.Parse(File.ReadAllText(json));
                var frames = side.Value<int?>("frames") ?? 2;
                var fps = side.Value<float?>("fps") ?? 30f;
                var clip = Clip(c.Name);
                var f = new CombatSet.ClipFacts { Name = c.Name, Length = clip != null ? clip.length : (frames - 1) / fps, Loop = side.Value<bool?>("loop") ?? false };
                var names = new List<string>(); var times = new List<float>();
                if (side["events"] is JObject ev)
                    foreach (var p in ev.Properties())
                        foreach (var fr in p.Value.Values<int>())
                        {
                            names.Add(p.Name);
                            times.Add(Mathf.Clamp01(fr / (float)Mathf.Max(1, frames - 1)));
                        }
                f.Events = names.ToArray(); f.Times = times.ToArray();
                // the clip's own record of which foot its actor has down (frames of the staged clip, normalized as the beats)
                if (side["plant_record"]?["stances"] is JObject st)
                {
                    float[] Spans(string foot) => st[foot] is JArray a
                        ? a.OfType<JArray>().Where(p => p.Count >= 2).SelectMany(p => new[] { Mathf.Clamp01((int)p[0] / (float)Mathf.Max(1, frames - 1)), Mathf.Clamp01((int)p[1] / (float)Mathf.Max(1, frames - 1)) }).ToArray()
                        : new float[0];
                    f.DownL = Spans("Left"); f.DownR = Spans("Right");
                }
                // (R3, ruled 2026-12-19) where the same record rolls each foot off a stance: its pivot's rolloff_key to the stance's end
                if (side["plant_record"]?["pivots"] is JObject pv)
                {
                    float N(int k) => Mathf.Clamp01(k / (float)Mathf.Max(1, frames - 1));
                    float[] Rolls(string foot) => pv[foot] is JObject o
                        ? o.Properties().Select(p => (span: p.Name.Split('-'), roll: (p.Value as JObject)?["rolloff_key"]))
                            .Where(x => x.span.Length == 2 && x.roll != null && x.roll.Type == JTokenType.Integer && int.TryParse(x.span[1], out _))
                            .Select(x => (a: (int)x.roll, b: int.Parse(x.span[1]))).Where(x => x.b > x.a).OrderBy(x => x.a)
                            .SelectMany(x => new[] { N(x.a), N(x.b) }).ToArray()
                        : new float[0];
                    f.RollL = Rolls("Left"); f.RollR = Rolls("Right");
                }
                l.Add(f);
            }
            return l.ToArray();
        }

        // ------------------------------------------------------------------------------------------- the clips' turns

        /// <summary>The turns' bake (its version is in <see cref="TurnStamp"/>: a change here bakes again).</summary>
        /// <summary>(K1 a) The bake's own check of the feet's take yaw (<see cref="BakeYaw"/>): a clip that bakes its root rotation into
        /// its pose keeps a still root, so the root's turn read from its body curves over the pose played must stay within this (degrees)
        /// over the whole clip, or the bake fails (the reading of the take's root is wrong, and nothing is written).</summary>
        public const float TakeRootTolDeg = 0.5f;
        public const int TurnBake = 11;   // 4: each clip's ankles baked beside its turn (K1 b (2), 2026-12-04); 5: each clip's feet's yaw in the take's own world (K1 a, 2026-12-04); 6: each clip's hip joints beside its ankles (R2, 2026-12-19); 7: each foot's sole pitch in the take (the take-pitch rule, 2026-12-19); 8: its flat foot from the actor's standing foot (its capture trial's, else its subject's median trial), one ground (2026-12-19); 9: no sole point read under the actor's ground (its standing foot's sole level): a point under it is the capture's solve error (2026-12-19); 10: each clip's ankles with the stance's width (StanceWidth, RF) applied after the turn as the runtime applies it, and the clip's sidecar (its stance curves) in the stamp (B107 q107b, 2026-12-21); 11: each capture trial's standing-foot pool from the recorded pools (tools/unity/motion/standing_pools.json, PoolRecordPath: a clip joins a pool only by a change of the record; a clip not in it reads its trial's recorded pool) and the record in the stamp (Y1 rev 3, main's ruling 2026-12-21)
        public const string CatalogPath = "Assets/SecondFace/People/Rocketbox/RocketboxCatalog.asset";
        /// <summary>The keys kept: a key between two kept ones is left out where easing between them errs by less than this
        /// (degrees, m).</summary>
        public const float TurnTolDeg = 0.1f, TurnTolM = 0.001f;

        /// <summary>The game's people by body skeleton (<see cref="CombatSet.SkeletonKey"/>): each key, the first person's prefab
        /// (by id) and every person who shares it.</summary>
        public static SortedDictionary<string, (GameObject Prefab, List<string> Ids)> Skeletons()
        {
            var d = new SortedDictionary<string, (GameObject Prefab, List<string> Ids)>(System.StringComparer.Ordinal);
            var cat = AssetDatabase.LoadAssetAtPath<SecondFace.Game.People.RocketboxCatalog>(CatalogPath);
            if (cat == null) return d;
            foreach (var e in cat.People.Where(e => e != null && e.Prefab != null && !string.IsNullOrEmpty(e.Id)).OrderBy(e => e.Id, System.StringComparer.Ordinal))
            {
                var go = Object.Instantiate(e.Prefab);
                go.hideFlags = HideFlags.HideAndDontSave;
                try
                {
                    var a = go.GetComponentInChildren<Animator>();
                    if (a == null) continue;
                    a.Rebind();
                    var k = CombatSet.SkeletonKey(a);
                    if (k == null) continue;
                    if (!d.TryGetValue(k, out var v)) d[k] = v = (e.Prefab, new List<string>());
                    v.Ids.Add(e.Id);
                }
                finally { Object.DestroyImmediate(go); }
            }
            return d;
        }

        /// <summary>The clips the fight's whole-body layer plays (its states' takes for both sexes), and the recorded pools' members no state
        /// plays: a clip taken out of play stays the standing reference of its take's other clips, which must not move for it.</summary>
        public static List<string> WholeBodyClips() => CombatMotion.States.Where(s => s.Layer == CombatMotion.FullLayer)
            .SelectMany(s => new[] { s.ClipFor(false), s.ClipFor(true) }).Where(n => n != null)
            .Concat((LoadPoolRecord().Pools ?? new RecordedPool[0]).SelectMany(p => p.Members).Where(n => CombatMotion.Clips.Any(c => c.Name == n)))
            .Distinct().OrderBy(n => n, System.StringComparer.Ordinal).ToList();

        /// <summary>The turns' inputs: the bake's version, every whole-body clip's file and import settings (the .fbx and its
        /// .meta, as committed: the same on every machine), its sidecar (the .json beside it: its stance curves, which the ankles are
        /// baked with since TurnBake 10), every skeleton's key and (TurnBake 11) the standing-foot pool record.</summary>
        public static string TurnStamp(IEnumerable<string> clips, IEnumerable<string> skeletons)
        {
            ulong h = 14695981039346656037UL;
            void Add(byte b) { h ^= b; h *= 1099511628211UL; }
            void Text(string s) { foreach (var b in System.Text.Encoding.UTF8.GetBytes(s)) Add(b); }
            Text($"turns v{TurnBake};");
            foreach (var c in clips)
            {
                Text(c + ":");
                var fbx = $"{CombatMotion.Folder}/{c}.fbx";
                foreach (var file in new[] { fbx, fbx + ".meta", Path.ChangeExtension(fbx, ".json") })
                    if (File.Exists(file)) foreach (var b in File.ReadAllBytes(file)) if (b != (byte)'\r') Add(b);
                Text(";");
            }
            foreach (var k in skeletons) Text(k + ";");
            // (TurnBake 11) the standing-foot pool record, as committed: a change of it bakes again
            Text("pools:");
            if (File.Exists(PoolRecordPath)) foreach (var b in File.ReadAllBytes(PoolRecordPath)) if (b != (byte)'\r') Add(b);
            Text(";");
            return h.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Bakes every whole-body clip's turn for every body skeleton of the game's people into the facts; returns the
        /// stamp of what it was baked from.</summary>
        public static string Turns(CombatSet.ClipFacts[] facts)
        {
            var skels = Skeletons();
            var clips = WholeBodyClips();
            var log = new System.Text.StringBuilder($"CombatAnimatorBuild: turns for {clips.Count} whole-body clips on {skels.Count} body skeletons:\n");
            foreach (var (k, v) in skels) log.AppendLine($"  skeleton {k}: {v.Ids.Count} people ({string.Join(", ", v.Ids)})");
            var want = new HashSet<string>(clips);
            int pitched = 0, turnsAll = 0;
            _feet = new Dictionary<string, Feet>();   // (TurnBake 8) each clip's feet on its own actor, for ActorPitch below
            int keys = 0, samples = 0; var worst = 0f; var worstShift = 0f; var worstThigh = 0f; var worstResidual = 0f; var worstAt = "";
            int yawClips = 0, yawSamples = 0, inPose = 0, extracted = 0; var worstRoot = 0f; var worstRootAt = ""; var failed = new List<string>();
            foreach (var f in facts)
            {
                if (f == null || !want.Contains(f.Name)) { if (f != null) { f.Turns = new CombatSet.ClipTurn[0]; f.YawL = f.YawR = ""; } continue; }
                var l = new List<CombatSet.ClipTurn>();
                foreach (var (k, v) in skels)
                {
                    var tu = BakeTurn(f.Name, k, v.Prefab, out var n, out var maxDeg, out var maxShift, out var maxThigh, out var residual);
                    if (tu == null) { log.AppendLine($"  {f.Name}: no turn baked (no clip or humanoid avatar)"); continue; }
                    l.Add(tu); keys += tu.Keys; samples += n;
                    turnsAll++; if (tu.PitchL.Length > 0 && tu.PitchR.Length > 0) pitched++;
                    if (maxDeg > worst) { worst = maxDeg; worstAt = $"{f.Name} on {k}"; }
                    worstShift = Mathf.Max(worstShift, maxShift); worstThigh = Mathf.Max(worstThigh, maxThigh); worstResidual = Mathf.Max(worstResidual, residual);
                    log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  {0} on {1}: {2} samples, {3} keys, hips up to {4:0.0}°, thighs up to {5:0.0}°, shift up to {6:0.0} cm, shanks and feet left within {7:0.00}°", f.Name, k, n, tu.Keys, maxDeg, maxThigh, maxShift * 100f, residual));
                }
                f.Turns = l.ToArray();
                // (K1 a, ruled 2026-12-04) the feet's yaw in the take's own world, once a clip (the clip on its own actor: no skeleton's)
                if (BakeYaw($"{CombatMotion.Folder}/{f.Name}.fbx", Clip(f.Name), out var yl, out var yr, out var rootTurn, out var rootCurve, out var spanL, out var spanR, out var rootInPose))
                {
                    f.YawL = CombatSet.ClipTurn.Pack(yl); f.YawR = CombatSet.ClipTurn.Pack(yr); yawClips++; yawSamples += yl.Length;
                    log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  {0}: the feet's take yaw, {1} samples, left over {2:0.0}°, right over {3:0.0}°; root rotation {4}; the take's root turned up to {5:0.000}° ({6})",
                        f.Name, yl.Length, spanL, spanR, rootInPose ? "in the pose" : "extracted", rootTurn, rootCurve ? "its body curves over the pose played" : "NO body curves: the pose played alone"));
                    // (the check) a root baked into the pose stays still; an extracted root's turn can only be read from the body curves
                    if (rootInPose)
                    {
                        inPose++;
                        if (rootTurn > worstRoot) { worstRoot = rootTurn; worstRootAt = f.Name; }
                        if (rootTurn > TakeRootTolDeg) failed.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} (root in the pose turned {1:0.000}°)", f.Name, rootTurn));
                    }
                    else { extracted++; if (!rootCurve) failed.Add($"{f.Name} (root rotation extracted and no body curves to read it from)"); }
                }
                else { f.YawL = f.YawR = ""; log.AppendLine($"  {f.Name}: no take yaw baked (no clip or humanoid avatar)"); }
            }
            log.Append(ActorPitch(facts, want, out pitched));
            _feet = null;
            log.AppendLine($"  the feet's sole pitch (the actor's standing foot: the take's capture trial's, else its subject's median trial; one ground) baked for {pitched} of {turnsAll} turns; no point read under the actor's ground");
            var stamp = TurnStamp(clips, skels.Keys);
            log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  the feet's take yaw for {0} clips, {1} samples a foot ({2:0.0} KB as floats); {3} with the root rotation in the pose, their root's turn at most {4:0.000}° ({5}, the bound {6:0.0}°), {7} with it extracted",
                yawClips, yawSamples, yawSamples * 2 * 4 / 1024f, inPose, worstRoot, worstRootAt, TakeRootTolDeg, extracted));
            if (failed.Count > 0)
            {
                Debug.Log(log.ToString());
                throw new System.InvalidOperationException($"CombatAnimatorBuild: the feet's take yaw failed its check on {failed.Count} clip(s), nothing written: {string.Join("; ", failed)}");
            }
            log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  {0} keys of {1} samples ({2:0.0} KB as floats); the largest hips turn {3:0.0}° ({4}), thighs {5:0.0}°, shift {6:0.0} cm; shanks and feet left within {7:0.00}°; stamp {8}",
                keys, samples, keys * CombatSet.ClipTurn.Stride * 4 / 1024f, worst, worstAt, worstThigh, worstShift * 100f, worstResidual, stamp));
            Debug.Log(log.ToString());
            return stamp;
        }

        /// <summary>
        /// One clip's turn for one skeleton (<see cref="CombatSet.ClipTurn"/>): the clip played bare (no Foot IK, no runtime
        /// system) on its own actor (the clip file's avatar) and on the skeleton's body, at every frame of the clip. At each: the
        /// hips' rotation from each one's own muscle-zero pose (Unity's definition of the same human pose) and the turn that takes
        /// the body's onto the actor's; with it on the body, each thigh's turn that lays it along the actor's thigh and its
        /// knee-to-toes line in the actor's leg plane; the shift along the ground that puts the middle of the hip joints at the
        /// actor's scaled by the two human scales. Keys left out where easing between their neighbours errs by less than the
        /// tolerance. <paramref name="residual"/>: the largest angle left between the body's and the actor's shanks and feet.
        /// </summary>
        public static CombatSet.ClipTurn BakeTurn(string clipName, string skeleton, GameObject bodyPrefab, out int samples, out float maxDeg, out float maxShift) =>
            BakeTurn(clipName, skeleton, bodyPrefab, out samples, out maxDeg, out maxShift, out _, out _);

        public static CombatSet.ClipTurn BakeTurn(string clipName, string skeleton, GameObject bodyPrefab, out int samples, out float maxDeg, out float maxShift, out float maxThigh, out float residual) =>
            BakeTurnAt($"{CombatMotion.Folder}/{clipName}.fbx", Clip(clipName), skeleton, bodyPrefab, out samples, out maxDeg, out maxShift, out maxThigh, out residual);

        /// <summary>
        /// (K1 a, ruled 2026-12-04) A clip's feet's yaw in the take's own world (<see cref="CombatSet.ClipFacts.YawL"/>,
        /// <see cref="CombatSet.ClipFacts.YawR"/>): the clip played bare (no Foot IK, no runtime system) on its own actor (the clip
        /// file's avatar), at every frame of the clip; at each, each foot's heading (ankle to toes, flat; an actor with no toes: the
        /// foot's forward in its muscle-zero pose) in the actor's root frame, plus the take's root's yaw: the body's rotation as the
        /// clip records it (its RootQ curves) over the body's rotation in the pose played, which is played about the root (a clip that
        /// bakes its root rotation into the pose keeps a still root: <paramref name="rootTurn"/> is then the check, near 0; one that
        /// extracts it has the take's turn there). Unwrapped, in degrees. <paramref name="spanL"/>, <paramref name="spanR"/>: each
        /// foot's range over the clip. False: no clip, model or humanoid avatar.
        /// </summary>
        public static bool BakeYaw(string path, AnimationClip clip, out float[] yawL, out float[] yawR, out float rootTurn, out bool rootCurve, out float spanL, out float spanR, out bool rootInPose)
        {
            yawL = yawR = null; rootTurn = 0f; rootCurve = false; spanL = spanR = 0f; rootInPose = false;
            var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (clip == null || own == null || !own.isHuman || model == null) return false;
            // (the clip's import setting: its root rotation baked into the pose, "Root Transform Rotation: Bake Into Pose")
            rootInPose = AnimationUtility.GetAnimationClipSettings(clip).loopBlendOrientation;
            var actor = Object.Instantiate(model); actor.hideFlags = HideFlags.HideAndDontSave;
            PlayableGraph g = default;
            HumanPoseHandler hp = null;
            try
            {
                foreach (var mb in actor.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                var a = actor.GetComponentInChildren<Animator>();
                if (a == null) a = actor.AddComponent<Animator>();
                a.avatar = own;
                a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true;
                actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                a.Rebind();
                var feet = new[] { a.GetBoneTransform(HumanBodyBones.LeftFoot), a.GetBoneTransform(HumanBodyBones.RightFoot) };
                var toes = new[] { a.GetBoneTransform(HumanBodyBones.LeftToes), a.GetBoneTransform(HumanBodyBones.RightToes) };
                if (feet[0] == null || feet[1] == null) return false;
                hp = new HumanPoseHandler(a.avatar, a.transform);
                var pose = new HumanPose();
                // each foot's own line to its toes, in the foot's frame (rigid: the same at every frame); with no toes, the foot's forward
                // in the actor's muscle-zero pose
                var along = new Vector3[2];
                hp.GetHumanPose(ref pose);
                for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                pose.bodyRotation = Quaternion.identity;
                hp.SetHumanPose(ref pose);
                for (var j = 0; j < 2; j++)
                    along[j] = toes[j] != null ? feet[j].InverseTransformPoint(toes[j].position).normalized
                        : Quaternion.Inverse(Quaternion.Inverse(a.transform.rotation) * feet[j].rotation) * Vector3.forward;
                // the body's rotation as the take recorded it
                AnimationCurve Curve(string prop)
                {
                    foreach (var b in AnimationUtility.GetCurveBindings(clip))
                        if (b.path == "" && b.type == typeof(Animator) && b.propertyName == prop) return AnimationUtility.GetEditorCurve(clip, b);
                    return null;
                }
                var qx = Curve("RootQ.x"); var qy = Curve("RootQ.y"); var qz = Curve("RootQ.z"); var qw = Curve("RootQ.w");
                rootCurve = qx != null && qy != null && qz != null && qw != null;
                g = PlayableGraph.Create("take yaw bake"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(g, "o", a);
                var cp = AnimationClipPlayable.Create(g, clip); cp.SetApplyFootIK(false); cp.SetSpeed(1f);
                o.SetSourcePlayable(cp); g.Play();
                static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
                var n = Mathf.Max(2, Mathf.RoundToInt(clip.length * clip.frameRate) + 1);
                yawL = new float[n]; yawR = new float[n];
                var outs = new[] { yawL, yawR };
                var root0 = 0f; var rootPrev = 0f; var rootU = 0f;
                for (var i = 0; i < n; i++)
                {
                    var t = i / (float)(n - 1);
                    var time = Mathf.Min(t * clip.length, clip.length - 1e-4f);
                    cp.SetTime(time); cp.SetDone(false); g.Evaluate(0f);
                    var root = 0f;
                    if (rootCurve)
                    {
                        hp.GetHumanPose(ref pose);
                        var body = Quaternion.Normalize(new Quaternion(qx.Evaluate(time), qy.Evaluate(time), qz.Evaluate(time), qw.Evaluate(time)));
                        root = Heading(body * Quaternion.Inverse(pose.bodyRotation) * Vector3.forward);
                    }
                    if (i == 0) { root0 = rootPrev = rootU = root; }
                    else { rootU += Mathf.DeltaAngle(rootPrev, root); rootPrev = root; }
                    rootTurn = Mathf.Max(rootTurn, Mathf.Abs(rootU - root0));
                    for (var j = 0; j < 2; j++)
                    {
                        var h = root + Heading(Quaternion.Inverse(a.transform.rotation) * feet[j].rotation * along[j]);
                        outs[j][i] = i == 0 ? h : outs[j][i - 1] + Mathf.DeltaAngle(outs[j][i - 1], h);
                    }
                }
                spanL = yawL.Max() - yawL.Min(); spanR = yawR.Max() - yawR.Min();
                return true;
            }
            finally
            {
                hp?.Dispose();
                if (g.IsValid()) g.Destroy();
                Object.DestroyImmediate(actor);
            }
        }

        /// <summary><see cref="BakeTurn"/> for a clip in any model file (its own actor: that file's avatar).</summary>
        public static CombatSet.ClipTurn BakeTurnAt(string path, AnimationClip clip, string skeleton, GameObject bodyPrefab, out int samples, out float maxDeg, out float maxShift, out float maxThigh, out float residual)
        {
            samples = 0; maxDeg = 0f; maxShift = 0f; maxThigh = 0f; residual = 0f;
            var own = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (clip == null || own == null || !own.isHuman || model == null || bodyPrefab == null) return null;
            var actor = Object.Instantiate(model); actor.hideFlags = HideFlags.HideAndDontSave;
            var body = Object.Instantiate(bodyPrefab); body.hideFlags = HideFlags.HideAndDontSave;
            PlayableGraph ga = default, gb = default;
            try
            {
                static Animator Bare(GameObject go, Avatar av)
                {
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                    var a = go.GetComponentInChildren<Animator>();
                    if (a == null) a = go.AddComponent<Animator>();
                    if (av != null) a.avatar = av;
                    a.runtimeAnimatorController = null; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.enabled = true;
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    a.Rebind();
                    return a;
                }
                var aa = Bare(actor, own); var ab = Bare(body, null);
                // (the bones each one's muscle-zero pose is read for: Unity's definition of the same human pose on two skeletons)
                var Z = new[] { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
                Quaternion[] Zero(Animator a)
                {
                    var hp = new HumanPoseHandler(a.avatar, a.transform);
                    var pose = new HumanPose();
                    hp.GetHumanPose(ref pose);
                    for (var i = 0; i < pose.muscles.Length; i++) pose.muscles[i] = 0f;
                    pose.bodyRotation = Quaternion.identity;
                    hp.SetHumanPose(ref pose);
                    var q = Z.Select(b => Quaternion.Inverse(a.transform.rotation) * a.GetBoneTransform(b).rotation).ToArray();
                    hp.Dispose();
                    return q;
                }
                var za = Zero(aa); var zb = Zero(ab);
                static (PlayableGraph, AnimationClipPlayable) Graph(Animator a, AnimationClip c)
                {
                    var g = PlayableGraph.Create("turn bake"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(g, "o", a);
                    var cp = AnimationClipPlayable.Create(g, c); cp.SetApplyFootIK(false); cp.SetSpeed(1f);
                    o.SetSourcePlayable(cp); g.Play();
                    return (g, cp);
                }
                var (g1, ca) = Graph(aa, clip); ga = g1;
                var (g2, cb) = Graph(ab, clip); gb = g2;
                var scale = ab.humanScale / Mathf.Max(1e-4f, aa.humanScale);
                // (TurnBake 10, B107 q107b) the clip's stance curves (CombatImportPostprocessor.Stance: on the imported clip, as the runtime's
                // Animator reads them); none on a clip without them, which the rule leaves as it is
                AnimationCurve Stance(string prop) => AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), prop));
                var stOn = Stance(StanceWidth.OnParam); var stL = Stance(StanceWidth.LeftParam); var stR = Stance(StanceWidth.RightParam); var stW = Stance(StanceWidth.WeightParam);
                var stance = stOn != null && stL != null && stR != null && stW != null;
                var n = Mathf.Max(2, Mathf.RoundToInt(clip.length * clip.frameRate) + 1);
                var S = CombatSet.ClipTurn.Stride;
                var F = new float[n * S];
                var FL = new float[n * 3]; var FR = new float[n * 3];   // (K1 b (2)) the ankles at every sample, as the runtime turns the body
                var HL = new float[n * 3]; var HR = new float[n * 3];   // (R2, ruled 2026-12-19) the hip joints, likewise: each leg as the clip has it
                // (the take-pitch rule, ruled 2026-12-19) the actor's ankles, toe joints and feet's turns at every sample: the take's own sole pitch
                var anL = new Vector3[n]; var anR = new Vector3[n]; var toL = new Vector3[n]; var toR = new Vector3[n]; var rfL = new Quaternion[n]; var rfR = new Quaternion[n];
                var prev = new[] { Quaternion.identity, Quaternion.identity, Quaternion.identity };
                Transform B(Animator a, HumanBodyBones b) => a.GetBoneTransform(b);
                Vector3 At(Animator a, HumanBodyBones b) => a.transform.InverseTransformPoint(B(a, b).position);
                var toeAL = B(aa, HumanBodyBones.LeftToes); var toeAR = B(aa, HumanBodyBones.RightToes);
                for (var i = 0; i < n; i++)
                {
                    var t = i / (float)(n - 1);
                    var time = Mathf.Min(t * clip.length, clip.length - 1e-4f);
                    ca.SetTime(time); ca.SetDone(false); ga.Evaluate(0f);
                    cb.SetTime(time); cb.SetDone(false); gb.Evaluate(0f);
                    // (the take-pitch rule) the actor's feet as the take has them, in its root's frame (the turns below move the body only)
                    anL[i] = At(aa, HumanBodyBones.LeftFoot); anR[i] = At(aa, HumanBodyBones.RightFoot);
                    if (toeAL != null) toL[i] = aa.transform.InverseTransformPoint(toeAL.position);
                    if (toeAR != null) toR[i] = aa.transform.InverseTransformPoint(toeAR.position);
                    rfL[i] = Quaternion.Inverse(aa.transform.rotation) * B(aa, HumanBodyBones.LeftFoot).rotation;
                    rfR[i] = Quaternion.Inverse(aa.transform.rotation) * B(aa, HumanBodyBones.RightFoot).rotation;
                    var rootB = ab.transform.rotation;
                    // each bone's rotation from its own muscle-zero pose, in its root's frame
                    Quaternion Ra(int j) => Quaternion.Inverse(aa.transform.rotation) * B(aa, Z[j]).rotation * Quaternion.Inverse(za[j]);
                    Quaternion Rb(int j) => Quaternion.Inverse(rootB) * B(ab, Z[j]).rotation * Quaternion.Inverse(zb[j]);
                    // (the body as the runtime will turn it: the hips, then each thigh, each taking the actor's)
                    var turns = new Quaternion[3];
                    for (var j = 0; j < 3; j++)
                    {
                        var tq = Quaternion.Normalize(Ra(j) * Quaternion.Inverse(Rb(j)));
                        var bone = B(ab, Z[j]);
                        bone.rotation = rootB * tq * Quaternion.Inverse(rootB) * bone.rotation;
                        turns[j] = tq;
                        if (j > 0) maxThigh = Mathf.Max(maxThigh, Quaternion.Angle(Quaternion.identity, tq));
                    }
                    var d = turns[0];
                    for (var j = 3; j < Z.Length; j++) residual = Mathf.Max(residual, Quaternion.Angle(Ra(j), Rb(j)));
                    // (TurnBake 10, B107 q107b) the stance's width as the runtime sets it after the turn (StanceWidth at -25, after ClipTurnFirst
                    // at -30; the same code): the ankles below are where the runtime has the clip's feet when the fight's feet plan a carry or a
                    // crossfade's step to them. Baked without it, they stood 2.7-6.3 cm inside the rule's feet (the women's pistol, hands-up and
                    // crouch) and each such foot stepped back out on landing (q107b). The turns above, the hip joints and the take's pitch and
                    // yaw are as before (the rule turns each thigh about its own hip joint and keeps the foot's turn)
                    if (stance) StanceWidth.Apply(B(ab, HumanBodyBones.LeftUpperLeg), B(ab, HumanBodyBones.RightUpperLeg), B(ab, HumanBodyBones.LeftFoot), B(ab, HumanBodyBones.RightFoot),
                        ab.humanScale, stOn.Evaluate(time), stL.Evaluate(time), stR.Evaluate(time), stW.Evaluate(time));
                    Vector3 Mid(Animator a) => (At(a, HumanBodyBones.LeftUpperLeg) + At(a, HumanBodyBones.RightUpperLeg)) * 0.5f;
                    var sh = scale * Mid(aa) - Mid(ab);
                    var o = i * S;
                    F[o] = t;
                    for (var j = 0; j < 3; j++)
                    {
                        var q = turns[j];
                        if (Quaternion.Dot(q, prev[j]) < 0f) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        prev[j] = q;
                        F[o + 1 + 4 * j] = q.x; F[o + 2 + 4 * j] = q.y; F[o + 3 + 4 * j] = q.z; F[o + 4 + 4 * j] = q.w;
                    }
                    F[o + 13] = sh.x; F[o + 14] = sh.z;
                    var fl = At(ab, HumanBodyBones.LeftFoot) + new Vector3(sh.x, 0f, sh.z); var fr = At(ab, HumanBodyBones.RightFoot) + new Vector3(sh.x, 0f, sh.z);
                    FL[3 * i] = fl.x; FL[3 * i + 1] = fl.y; FL[3 * i + 2] = fl.z; FR[3 * i] = fr.x; FR[3 * i + 1] = fr.y; FR[3 * i + 2] = fr.z;
                    var hl = At(ab, HumanBodyBones.LeftUpperLeg) + new Vector3(sh.x, 0f, sh.z); var hr = At(ab, HumanBodyBones.RightUpperLeg) + new Vector3(sh.x, 0f, sh.z);
                    HL[3 * i] = hl.x; HL[3 * i + 1] = hl.y; HL[3 * i + 2] = hl.z; HR[3 * i] = hr.x; HR[3 * i + 1] = hr.y; HR[3 * i + 2] = hr.z;
                    maxDeg = Mathf.Max(maxDeg, Quaternion.Angle(Quaternion.identity, d));
                    maxShift = Mathf.Max(maxShift, new Vector2(sh.x, sh.z).magnitude);
                }
                samples = n;
                Quaternion Qk(int i, int j) => new(F[i * S + 1 + 4 * j], F[i * S + 2 + 4 * j], F[i * S + 3 + 4 * j], F[i * S + 4 + 4 * j]);
                Vector2 Sk(int i) => new(F[i * S + 13], F[i * S + 14]);
                var keep = new SortedSet<int> { 0, n - 1 };
                void Split(int lo, int hi)
                {
                    if (hi - lo < 2) return;
                    int at = -1; var err = 1f;
                    for (var i = lo + 1; i < hi; i++)
                    {
                        var k = (F[i * S] - F[lo * S]) / (F[hi * S] - F[lo * S]);
                        var e = (Sk(i) - Vector2.Lerp(Sk(lo), Sk(hi), k)).magnitude / TurnTolM;
                        for (var j = 0; j < 3; j++) e = Mathf.Max(e, Quaternion.Angle(Qk(i, j), Quaternion.Slerp(Qk(lo, j), Qk(hi, j), k)) / TurnTolDeg);
                        if (e > err) { err = e; at = i; }
                    }
                    if (at < 0) return;
                    keep.Add(at); Split(lo, at); Split(at, hi);
                }
                Split(0, n - 1);
                var kept = new float[keep.Count * S];
                var w = 0;
                foreach (var i in keep) { System.Array.Copy(F, i * S, kept, w * S, S); w++; }
                var PL = toeAL != null ? SolePitch(anL, toL, rfL) : new float[0]; var PR = toeAR != null ? SolePitch(anR, toR, rfR) : new float[0];
                if (_feet != null && toeAL != null && toeAR != null) _feet[path] = new Feet { AnL = anL, ToL = toL, RfL = rfL, AnR = anR, ToR = toR, RfR = rfR };   // (TurnBake 8)
                return new CombatSet.ClipTurn { Skeleton = skeleton, Data = CombatSet.ClipTurn.Pack(kept), Keys = keep.Count, FootL = CombatSet.ClipTurn.Pack(FL), FootR = CombatSet.ClipTurn.Pack(FR),
                    HipL = CombatSet.ClipTurn.Pack(HL), HipR = CombatSet.ClipTurn.Pack(HR), PitchL = CombatSet.ClipTurn.Pack(PL), PitchR = CombatSet.ClipTurn.Pack(PR) };
            }
            finally
            {
                if (ga.IsValid()) ga.Destroy();
                if (gb.IsValid()) gb.Destroy();
                Object.DestroyImmediate(actor); Object.DestroyImmediate(body);
            }
        }

        // (TurnBake 8) one clip's feet on its own actor, in its root's frame, at every sample: the ankles, the toe joints, the feet's turns
        private sealed class Feet { public Vector3[] AnL, ToL, AnR, ToR; public Quaternion[] RfL, RfR; }
        private static Dictionary<string, Feet> _feet;   // by the clip's model path; gathered by BakeTurnAt only while Turns bakes

        /// <summary>(TurnBake 8; main's ruling on p72d6u, item 1) Every baked clip's sole pitch (as <see cref="SolePitch"/> reads it) with its
        /// flat foot taken from the ACTOR, not the clip: a clip held off its sole all through (crouch_rifle_built's left foot on its toes,
        /// its ankle 15.9 cm up) read its own lowest keys as flat (0.16 deg) and the crouch's held foot was laid flat with its toes bent
        /// (MA12, p72d6u). The flat foot of a capture trial (the clips cut from it, by the json's src, with the same mirror flag, so the
        /// bone carries the same foot of the subject) is the key with the median ankle-to-toe elevation among their pooled samples with
        /// the ankle in its lowest 30 %; the heel and the ball rigid on the foot there (plant.py's construction). A trial whose flat is more
        /// than <see cref="OffSoleDeg"/> off its subject's (the median of the subject's trials' flats, one vote a trial, same mirror flag)
        /// never stands on that sole and takes the subject's median trial's. Per trial, not per subject: CMU's marker solve sets a subject's
        /// foot differently from trial to trial (CMU 79's left 6 deg apart between 79_01 and 79_96; its rig's rest foot 9 deg off its
        /// standing feet in every trial; CMU 111's ground 4 cm apart), while a trial held off its sole sits 20 deg or more off (ACCAD
        /// Male2's crouch 20.4, its crawls 28). One ground under the heel and the ball: pitch = asin((heel - ball) / their distance) (each
        /// point over its own floor read the actor's own standing take, Male2_A1_Stand, 2.1 deg toe up). r75/py/flat3.py offline.
        /// (TurnBake 9; main's ruling on p72d6v, item 2) Neither point is read under the actor's ground: a foot cannot stand under its
        /// floor, so a sole point the take puts below it is the capture's solve error (rifle_aim_cmu's right foot turned 6 deg toe down
        /// about a still ankle, 2.72 cm over the ground against 2.75 standing, its toe joint 1.2 cm under the floor: read 6.0 deg and laid
        /// heel up at runtime, the aiming knee bent 15 -> 26 deg, p72d6v). The ground under a foot is its standing foot's sole level in the
        /// take's trial (the ball's height at the flat frame, where the heel and the ball are level); a foot whose trial never stands on
        /// that sole takes the trial's other foot's (one floor under one actor); with neither, no clamp. r76/flat6.py offline.
        /// (TurnBake 11; Y1 rev 3, main's ruling 2026-12-21) The pools are the recorded ones (<see cref="FormPools"/>): a new clip cut
        /// from an old trial moved that trial's flat foot and ground, and so every old clip of the trial (qy1: two new takes of CMU
        /// 144_21 re-pitched its six old clips by up to 0.96 deg). A clip that is not a member reads its trial's recorded pool and
        /// votes for no subject; a trial with no recorded pool is pooled from its clips as before and named, as is a recorded member
        /// that is missing (the bake goes on; StandingPoolTests fails).</summary>
        private static string ActorPitch(CombatSet.ClipFacts[] facts, HashSet<string> want, out int pitched)
        {
            pitched = 0;
            var log = new System.Text.StringBuilder();
            if (_feet == null) return "";
            string TakePath(string name) => $"{CombatMotion.Folder}/{name}.fbx";
            var cap = new Dictionary<string, (string Trial, bool Mirrored)>();
            foreach (var f in facts)
            {
                if (f == null || !want.Contains(f.Name) || !_feet.ContainsKey(TakePath(f.Name))) continue;
                cap[f.Name] = CaptureOf(f.Name);
            }
            // (TurnBake 11) the pools as recorded: each formed from its recorded members present, a non-member reading its trial's
            var record = LoadPoolRecord();
            var formed = FormPools(cap, record.Pools);
            var fell = new List<string>(); var under = 0;
            var tf = new[] { true, false }.ToDictionary(l => l, l => formed.Pools.ToDictionary(kv => kv.Key, kv => StandingFoot(kv.Value.Select(TakePath), l)));
            var sf = new[] { true, false }.ToDictionary(l => l, l => formed.Subjects.ToDictionary(kv => kv.Key, kv => { var r = kv.Value.Select(t => tf[l][(t, kv.Key.Mirrored)]).OrderBy(x => x.Elev).ToList(); return r[(r.Count - 1) / 2]; }));
            foreach (var left in new[] { true, false })
                foreach (var f in facts)
                {
                    if (f == null || !formed.Reads.TryGetValue(f.Name, out var k)) continue;
                    var s = (CaptureSubject(k.Trial), k.Mirrored);
                    var et = tf[left][k]; var es = sf[left][s];
                    var own = Mathf.Abs(et.Elev - es.Elev) <= OffSoleDeg;
                    var otherOwn = Mathf.Abs(tf[!left][k].Elev - sf[!left][s].Elev) <= OffSoleDeg;
                    // (TurnBake 9) the actor's ground under this foot: its standing foot's sole level in this trial; a foot the trial never
                    // stands on takes the trial's other foot's (one floor under one actor); neither foot: none, no clamp
                    float? ground = own ? et.Ground : otherOwn ? tf[!left][k].Ground : (float?)null;
                    if (!own) fell.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} ({2:0.0} vs {3:0.0}; {4})", f.Name, left ? "L" : "R", et.Elev, es.Elev, ground == null ? "no ground" : "the other foot's ground"));
                    var r0 = own ? et : es;
                    var ft = _feet[TakePath(f.Name)];
                    var an = left ? ft.AnL : ft.AnR; var rf = left ? ft.RfL : ft.RfR;
                    var len = (r0.Heel - r0.Ball).magnitude;
                    var p = new float[len > 1e-4f ? an.Length : 0];
                    for (var i = 0; i < p.Length; i++)
                    {
                        var hy = (an[i] + rf[i] * r0.Heel).y; var by = (an[i] + rf[i] * r0.Ball).y;
                        if (ground is float g) { if (hy < g || by < g) under++; hy = Mathf.Max(hy - g, 0f); by = Mathf.Max(by - g, 0f); }
                        p[i] = Mathf.Asin(Mathf.Clamp((hy - by) / len, -1f, 1f)) * Mathf.Rad2Deg;
                    }
                    var packed = CombatSet.ClipTurn.Pack(p);
                    foreach (var tu in f.Turns ?? new CombatSet.ClipTurn[0]) { if (left) tu.PitchL = packed; else tu.PitchR = packed; }
                }
            foreach (var f in facts)
                if (f != null && cap.ContainsKey(f.Name))
                    foreach (var tu in f.Turns ?? new CombatSet.ClipTurn[0]) if (tu.PitchL.Length > 0 && tu.PitchR.Length > 0) pitched++;
            log.AppendLine($"  the actor's standing foot: {cap.Count} clips, {formed.Pools.Count} capture trials, {formed.Subjects.Count} subjects; {fell.Count} feet on their subject's median trial (their trial never on that sole): {string.Join(", ", fell)}; {under} samples with a sole point under the actor's ground, read on it");
            log.AppendLine("  " + formed.Line(record));
            return log.ToString();
        }

        // ------------------------------------------------------------------------------------------- (TurnBake 11) the recorded pools

        /// <summary>(TurnBake 11; Y1 rev 3, main's ruling 2026-12-21) The standing-foot pool record, relative to the Unity project:
        /// generated by tools/unity/motion/standing_pools.py from the clip set as it stood, reviewed like code, outside the project
        /// (nothing that scans the clip folders reads it; Unity does not import it).</summary>
        public const string PoolRecordPath = "../tools/unity/motion/standing_pools.json";
        public const string PoolSchema = "standing-pools/1";

        /// <summary>One recorded pool: a capture trial (the clips' json src), its mirror flag and its member clips (ordinal).</summary>
        public sealed class RecordedPool { public string Trial; public bool Mirrored; public string[] Members; }

        /// <summary>The record as read: <see cref="Pools"/> is null when there is none to read (absent, unreadable, another schema, a
        /// pool or member twice, or its stamp not its content's: edited by hand), and <see cref="Problem"/> says why.</summary>
        public sealed class PoolRecord { public string Path, Sha256, Stamp, Problem; public RecordedPool[] Pools; }

        /// <summary>The record's stamp: FNV-1a 64 over "standing-pools/1;" and each pool, in the record's order, as
        /// "trial|1 or 0:member,member,...;" (standing_pools.py computes the same).</summary>
        public static string PoolRecordStamp(IEnumerable<RecordedPool> pools)
        {
            ulong h = 14695981039346656037UL;
            void Text(string s) { foreach (var b in System.Text.Encoding.UTF8.GetBytes(s)) { h ^= b; h *= 1099511628211UL; } }
            Text(PoolSchema + ";");
            foreach (var p in pools) Text($"{p.Trial}|{(p.Mirrored ? 1 : 0)}:{string.Join(",", p.Members)};");
            return h.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Reads the pool record (<see cref="PoolRecordPath"/> unless another path is given); never throws.</summary>
        public static PoolRecord LoadPoolRecord(string path = PoolRecordPath)
        {
            var r = new PoolRecord { Path = path };
            if (!File.Exists(path)) { r.Problem = $"no record at {path}"; return r; }
            try
            {
                var bytes = File.ReadAllBytes(path);
                using (var sha = System.Security.Cryptography.SHA256.Create()) r.Sha256 = string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
                var j = JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
                if (j.Value<string>("schema") != PoolSchema) { r.Problem = $"schema {j.Value<string>("schema")}, not {PoolSchema}"; return r; }
                r.Stamp = j.Value<string>("stamp");
                var pools = (j["pools"] as JArray ?? new JArray()).Select(p => new RecordedPool { Trial = p.Value<string>("trial"), Mirrored = p.Value<bool>("mirrored"),
                    Members = (p["members"] as JArray ?? new JArray()).Select(m => m.Value<string>()).ToArray() }).ToArray();
                var want = PoolRecordStamp(pools);
                if (r.Stamp != want) { r.Problem = $"its stamp {r.Stamp} is not its content's {want} (edited by hand: regenerate it with the tool)"; return r; }
                if (pools.Select(p => (p.Trial, p.Mirrored)).Distinct().Count() != pools.Length) { r.Problem = "a pool recorded twice"; return r; }
                var members = pools.SelectMany(p => p.Members).ToList();
                if (members.Distinct().Count() != members.Count) { r.Problem = "a member recorded twice"; return r; }
                r.Pools = pools;
            }
            catch (System.Exception e) { r.Problem = $"unreadable ({e.GetType().Name}: {e.Message})"; r.Pools = null; }
            return r;
        }

        /// <summary>A whole-body clip's capture trial and mirror flag, from its sidecar as the bake reads it (its json src, else its
        /// name; mirrored, else false).</summary>
        public static (string Trial, bool Mirrored) CaptureOf(string clip)
        {
            var src = clip; var mir = false;
            var json = $"{CombatMotion.Folder}/{clip}.json";
            if (File.Exists(json)) { var j = JObject.Parse(File.ReadAllText(json)); src = j.Value<string>("src") ?? clip; mir = j.Value<bool?>("mirrored") ?? false; }
            return (src, mir);
        }

        /// <summary>The clips' pools as formed from the record (<see cref="FormPools"/>), and what did not fit it.</summary>
        public sealed class PoolForming
        {
            /// <summary>Each pool formed, its clips in ordinal order: a recorded pool's members present, or (a trial with no recorded
            /// pool, or none of its members present) every clip of the trial, as before TurnBake 11.</summary>
            public readonly Dictionary<(string Trial, bool Mirrored), List<string>> Pools = new Dictionary<(string Trial, bool Mirrored), List<string>>();
            /// <summary>Each clip's pool: a member's own, any other clip's its trial's.</summary>
            public readonly Dictionary<string, (string Trial, bool Mirrored)> Reads = new Dictionary<string, (string Trial, bool Mirrored)>();
            /// <summary>Each subject's trials (ordinal) whose flat feet vote for its median: its recorded pools'; a subject with none
            /// recorded, its trials pooled as before.</summary>
            public readonly Dictionary<(string Subject, bool Mirrored), List<string>> Subjects = new Dictionary<(string Subject, bool Mirrored), List<string>>();
            public int Recorded, Members;
            /// <summary>"clip -> trial|1 or 0": clips that read a recorded pool and are not in it.</summary>
            public readonly List<string> NonMembers = new List<string>();
            /// <summary>"trial|1 or 0 (clips)": trials with no recorded pool present, pooled from their clips.</summary>
            public readonly List<string> Unrecorded = new List<string>();
            /// <summary>"member (trial|1 or 0)": recorded members not in the set.</summary>
            public readonly List<string> Missing = new List<string>();
            /// <summary>"member (trial|1 or 0, its json: trial|1 or 0)": members whose sidecar names another trial.</summary>
            public readonly List<string> Moved = new List<string>();
            /// <summary>Every clip's trial has a recorded pool, every recorded member exists and stands in its own trial's pool.</summary>
            public bool Clean => Unrecorded.Count == 0 && Missing.Count == 0 && Moved.Count == 0;

            /// <summary>The bake log's line.</summary>
            public string Line(PoolRecord r) =>
                $"the standing-foot pools (record {r.Path}, stamp {r.Stamp ?? "-"}, sha256 {(r.Sha256 == null ? "-" : r.Sha256.Substring(0, 16))}{(r.Problem == null ? "" : ", NOT READ: " + r.Problem)}): " +
                $"{Pools.Count} pools ({Recorded} recorded), {Members} members; {NonMembers.Count} non-members reading a recorded pool: {string.Join(", ", NonMembers)}; " +
                $"{Unrecorded.Count} unrecorded trials (pooled from their clips): {string.Join("; ", Unrecorded)}; {Missing.Count} recorded members missing: {string.Join(", ", Missing)}; " +
                $"{Moved.Count} members whose json names another trial: {string.Join(", ", Moved)}" + (r.Problem == null && Clean ? "" : " -- THE POOL CHECK FAILS (StandingPoolTests)");

            /// <summary>The content check (StandingPoolTests writes it): one line, "STANDING-POOLS-CHECK " and a JSON object.</summary>
            public string CheckLine(PoolRecord r) => "STANDING-POOLS-CHECK " + new JObject
            {
                ["record"] = r.Path, ["sha256"] = r.Sha256, ["stamp"] = r.Stamp, ["problem"] = r.Problem,
                ["pools"] = Pools.Count, ["recorded"] = Recorded, ["members"] = Members,
                ["nonmembers"] = new JObject(NonMembers.Select(n => n.Split(new[] { " -> " }, System.StringSplitOptions.None)).Select(p => new JProperty(p[0], p[1]))),
                ["unrecorded"] = new JArray(Unrecorded), ["missing"] = new JArray(Missing), ["moved"] = new JArray(Moved),
                ["clean"] = r.Problem == null && Clean,
            }.ToString(Newtonsoft.Json.Formatting.None);
        }

        static string Key((string Trial, bool Mirrored) k) => $"{k.Trial}|{(k.Mirrored ? 1 : 0)}";

        /// <summary>(TurnBake 11) Forms the clips' standing-foot pools from the record (pure: no clip data, so it is tested without
        /// any). <paramref name="cap"/>: each clip's capture trial and mirror flag (<see cref="CaptureOf"/>); <paramref name="record"/>:
        /// the recorded pools, or null (none read: every trial pooled from its clips, as before). A recorded pool is formed from its
        /// members present; a clip that is not a member reads its own trial's recorded pool and joins none; a trial with no recorded
        /// pool present is pooled from its clips and named; a recorded member missing from the set is named. The subjects' medians
        /// are voted by the recorded pools only (a subject with none recorded: by its trials pooled as before), so a clip outside the
        /// record changes no pool, no subject and no other clip's reference.</summary>
        public static PoolForming FormPools(IReadOnlyDictionary<string, (string Trial, bool Mirrored)> cap, IEnumerable<RecordedPool> record)
        {
            var ord = System.StringComparer.Ordinal;
            var f = new PoolForming();
            var member = new Dictionary<string, (string Trial, bool Mirrored)>();
            var recorded = new List<(string Trial, bool Mirrored)>();
            foreach (var p in record ?? Enumerable.Empty<RecordedPool>())
            {
                var k = (p.Trial, p.Mirrored);
                foreach (var m in p.Members.Where(m => !cap.ContainsKey(m)).OrderBy(m => m, ord)) f.Missing.Add($"{m} ({Key(k)})");
                var present = p.Members.Where(cap.ContainsKey).Distinct().OrderBy(m => m, ord).ToList();
                if (present.Count == 0 || f.Pools.ContainsKey(k)) continue;
                f.Pools[k] = present; recorded.Add(k); f.Members += present.Count;
                foreach (var m in present)
                {
                    member[m] = k;
                    if (cap[m] != k) f.Moved.Add($"{m} ({Key(k)}, its json: {Key(cap[m])})");
                }
            }
            f.Recorded = recorded.Count;
            var unrecorded = new List<(string Trial, bool Mirrored)>();
            foreach (var c in cap.Keys.OrderBy(x => x, ord))
            {
                if (member.TryGetValue(c, out var mk)) { f.Reads[c] = mk; continue; }
                var k = cap[c];
                f.Reads[c] = k;
                if (recorded.Contains(k)) { f.NonMembers.Add($"{c} -> {Key(k)}"); continue; }
                if (!f.Pools.TryGetValue(k, out var l)) { f.Pools[k] = l = new List<string>(); unrecorded.Add(k); }
                l.Add(c);
            }
            foreach (var k in unrecorded) f.Unrecorded.Add($"{Key(k)} ({string.Join(", ", f.Pools[k])})");
            var votes = new Dictionary<(string Subject, bool Mirrored), List<string>>();
            foreach (var k in recorded) { var s = (CaptureSubject(k.Trial), k.Mirrored); if (!votes.TryGetValue(s, out var l)) votes[s] = l = new List<string>(); l.Add(k.Trial); }
            var before = new HashSet<(string Subject, bool Mirrored)>(votes.Keys);
            foreach (var k in unrecorded)
            {
                var s = (CaptureSubject(k.Trial), k.Mirrored);
                if (before.Contains(s)) continue;
                if (!votes.TryGetValue(s, out var l)) votes[s] = l = new List<string>();
                l.Add(k.Trial);
            }
            foreach (var kv in votes) f.Subjects[kv.Key] = kv.Value.Distinct().OrderBy(x => x, ord).ToList();
            return f;
        }

        /// <summary>(TurnBake 8) How far (deg) a capture trial's flat foot may lie from its subject's and still be its own standing foot.</summary>
        public const float OffSoleDeg = 15f;

        /// <summary>(TurnBake 8) A capture's subject from its json src: "ACCAD Male2_A7_Crouch" -> "ACCAD Male2", "CMU 79_01" -> "CMU 79";
        /// 100STYLE (one performer) whole.</summary>
        public static string CaptureSubject(string src)
        {
            var sp = src.IndexOf(' ');
            var ds = sp < 0 ? src : src.Substring(0, sp);
            if (ds == "100STYLE") return ds;
            var m = System.Text.RegularExpressions.Regex.Match(src, @"^\w+ (\w+?)_");
            return ds + " " + (m.Success ? m.Groups[1].Value : src);
        }

        /// <summary>(TurnBake 8) A set of clips' flat foot: the sample with the median ankle-to-toe elevation among the pooled samples with
        /// the ankle in its lowest 30 % (numpy's linear percentile), with the heel (4 cm behind and under the ankle, level with the toe
        /// joint) and the ball (the toe joint) there, in the foot's frame; (TurnBake 9) and the ground: the ball's height there.</summary>
        private static (float Elev, Vector3 Heel, Vector3 Ball, float Ground) StandingFoot(IEnumerable<string> paths, bool left)
        {
            var an = new List<Vector3>(); var to = new List<Vector3>(); var rf = new List<Quaternion>();
            foreach (var p in paths) { var f = _feet[p]; an.AddRange(left ? f.AnL : f.AnR); to.AddRange(left ? f.ToL : f.ToR); rf.AddRange(left ? f.RfL : f.RfR); }
            var n = an.Count;
            if (n < 2) return (0f, Vector3.zero, Vector3.zero, 0f);
            var ys = an.Select(v => v.y).OrderBy(v => v).ToArray();
            var at = 0.3 * (n - 1); var lo = (int)System.Math.Floor(at); var hi = System.Math.Min(n - 1, lo + 1);
            var cut = ys[lo] + (ys[hi] - ys[lo]) * (float)(at - lo);
            float Rise(int i) { var d = to[i] - an[i]; return Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude); }
            var low = Enumerable.Range(0, n).Where(i => an[i].y <= cut).OrderBy(Rise).ToArray();
            var r = low[low.Length / 2];
            var fw = to[r] - an[r]; fw.y = 0f;
            if (fw.sqrMagnitude < 1e-12f) return (Rise(r) * Mathf.Rad2Deg, Vector3.zero, Vector3.zero, to[r].y);
            fw.Normalize();
            var heelW = new Vector3(an[r].x, to[r].y, an[r].z) - 0.04f * fw;
            var inv = Quaternion.Inverse(rf[r]);
            return (Rise(r) * Mathf.Rad2Deg, inv * (heelW - an[r]), inv * (to[r] - an[r]), to[r].y);
        }

        /// <summary>(the take-pitch rule, ruled 2026-12-19) A foot's sole pitch in a take at every sample (degrees, heel up positive), as
        /// tools/unity/motion/plant.py reads a take's sole (sole_points, sole_floors): the heel and the ball rigid on the foot (the ball at
        /// the toe joint, the heel 4 cm behind and under the ankle, level with the ball in the foot's flat pose: the median pitch of the
        /// ankle-to-toe line over the samples with the ankle in its lowest 30 %), each over its own floor (the median of its lowest 15 % of
        /// heights): the angle whose sine is the heel's height over its floor less the ball's over its own, over their distance.
        /// <paramref name="an"/>, <paramref name="to"/>: the ankle and toe joints; <paramref name="rf"/>: the foot's turn (any fixed offset).</summary>
        public static float[] SolePitch(Vector3[] an, Vector3[] to, Quaternion[] rf)
        {
            var n = an.Length;
            if (n < 2 || to.Length != n || rf.Length != n) return new float[0];
            var ys = an.Select(v => v.y).OrderBy(v => v).ToArray();
            var at = 0.3f * (n - 1); var lo = Mathf.FloorToInt(at); var hi = Mathf.Min(n - 1, lo + 1);
            var cut = ys[lo] + (ys[hi] - ys[lo]) * (at - lo);
            float Rise(int i) { var d = to[i] - an[i]; return Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude); }
            var low = Enumerable.Range(0, n).Where(i => an[i].y <= cut).OrderBy(Rise).ToArray();
            if (low.Length == 0) return new float[0];
            var r = low[low.Length / 2];
            var fw = to[r] - an[r]; fw.y = 0f;
            if (fw.sqrMagnitude < 1e-12f) return new float[0];
            fw.Normalize();
            var heelW = new Vector3(an[r].x, to[r].y, an[r].z) - 0.04f * fw;
            var inv = Quaternion.Inverse(rf[r]);
            var hl = inv * (heelW - an[r]); var bl = inv * (to[r] - an[r]);
            var len = (hl - bl).magnitude;
            if (len < 1e-4f) return new float[0];
            var heel = new float[n]; var ball = new float[n];
            for (var i = 0; i < n; i++) { heel[i] = (an[i] + rf[i] * hl).y; ball[i] = (an[i] + rf[i] * bl).y; }
            static float Floor(float[] y)
            {
                var q = y.OrderBy(v => v).Take(Mathf.Max(2, (int)System.Math.Round(0.15 * y.Length))).ToArray();
                var m = q.Length / 2;
                return q.Length % 2 == 1 ? q[m] : 0.5f * (q[m - 1] + q[m]);
            }
            var fh = Floor(heel); var fb = Floor(ball);
            var pitch = new float[n];
            for (var i = 0; i < n; i++) pitch[i] = Mathf.Asin(Mathf.Clamp(((heel[i] - fh) - (ball[i] - fb)) / len, -1f, 1f)) * Mathf.Rad2Deg;
            return pitch;
        }

        // ------------------------------------------------------------------------------------------- the seats' turns

        /// <summary>The base layer's seated states (the people's controller's states tagged <see cref="LocomotionBuild.SitTag"/>),
        /// each with its clip and the clip's model file, by name.</summary>
        public static List<(string State, AnimationClip Clip, string Path)> SeatStates()
        {
            var l = new List<(string, AnimationClip, string)>();
            var ctl = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionBuild.ControllerPath);
            if (ctl == null || ctl.layers.Length == 0) return l;
            void Walk(AnimatorStateMachine m)
            {
                foreach (var c in m.states)
                    if (c.state.tag == LocomotionBuild.SitTag && c.state.motion is AnimationClip clip) l.Add((c.state.name, clip, AssetDatabase.GetAssetPath(clip)));
                foreach (var sm in m.stateMachines) Walk(sm.stateMachine);
            }
            Walk(ctl.layers[0].stateMachine);
            return l.OrderBy(x => x.Item1, System.StringComparer.Ordinal).ToList();
        }

        /// <summary>The seats' turns' inputs: the bake's version, each seated state's name, its clip's file and import settings
        /// (as committed) and every skeleton's key.</summary>
        public static string SeatStamp(IEnumerable<(string State, AnimationClip Clip, string Path)> seats, IEnumerable<string> skeletons)
        {
            ulong h = 14695981039346656037UL;
            void Add(byte b) { h ^= b; h *= 1099511628211UL; }
            void Text(string s) { foreach (var b in System.Text.Encoding.UTF8.GetBytes(s)) Add(b); }
            Text($"seats v{TurnBake};");
            foreach (var (state, _, path) in seats)
            {
                Text(state + "=" + path + ":");
                foreach (var file in new[] { path, path + ".meta" })
                    if (File.Exists(file)) foreach (var b in File.ReadAllBytes(file)) if (b != (byte)'\r') Add(b);
                Text(";");
            }
            foreach (var k in skeletons) Text(k + ";");
            return h.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Bakes each seated state's turn for every body skeleton of the game's people into <see cref="CombatSet.Seats"/>, as the
        /// fight's (<see cref="BakeTurnAt"/>: the sit on its own actor and on the skeleton, bare); returns the stamp. The sits are
        /// retargeted as the fight's clips are, and at a sit's hip bend (about 90°) the Biped bodies' thighs stand rolled and
        /// their pelvis turned from the actor's (docs/MOTION_ROOT_CAUSE.md §16): the walker's feet off the floor on a chair.
        /// </summary>
        public static string Seats(CombatSet set)
        {
            var skels = Skeletons();
            var seats = SeatStates();
            var log = new System.Text.StringBuilder($"CombatAnimatorBuild: turns for {seats.Count} seated states on {skels.Count} body skeletons:\n");
            var l = new List<CombatSet.ClipFacts>();
            foreach (var (state, clip, path) in seats)
            {
                var f = new CombatSet.ClipFacts { Name = state, Length = clip.length, Loop = clip.isLooping };
                var turns = new List<CombatSet.ClipTurn>();
                foreach (var (k, v) in skels)
                {
                    var tu = BakeTurnAt(path, clip, k, v.Prefab, out var n, out var maxDeg, out var maxShift, out var maxThigh, out var residual);
                    if (tu == null) { log.AppendLine($"  {state}: no turn baked on {k} (no clip or humanoid avatar in {path})"); continue; }
                    turns.Add(tu);
                    log.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "  {0} ({1}) on {2}: {3} samples, {4} keys, hips up to {5:0.0}°, thighs up to {6:0.0}°, shift up to {7:0.0} cm, shanks and feet left within {8:0.00}°", state, path, k, n, tu.Keys, maxDeg, maxThigh, maxShift * 100f, residual));
                }
                f.Turns = turns.ToArray();
                l.Add(f);
            }
            set.Seats = l.ToArray();
            var stamp = SeatStamp(seats, skels.Keys);
            log.AppendLine($"  stamp {stamp}");
            Debug.Log(log.ToString());
            return stamp;
        }

        /// <summary>For the command line: the seats' turns baked again (nothing else in the set touched).</summary>
        public static void RefreshSeats()
        {
            var set = AssetDatabase.LoadAssetAtPath<CombatSet>(SetPath);
            if (set == null) { Debug.LogError("CombatAnimatorBuild: no CombatSet to refresh"); return; }
            set.SeatStamp = Seats(set);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------------------------------- the weapons

        public static CombatSet.Weapon[] Weapons()
        {
            var l = new List<CombatSet.Weapon>();
            foreach (var id in CombatMotion.Models)
            {
                var dir = $"{CombatMotion.WeaponFolder}/{id}";
                var jsonPath = $"{dir}/{id}.json";
                var fbx = $"{dir}/{id}.fbx";
                if (!File.Exists(jsonPath) || !File.Exists(fbx)) { Debug.LogWarning($"CombatAnimatorBuild: weapon {id} not staged"); continue; }
                var j = JObject.Parse(File.ReadAllText(jsonPath));
                var pts = (JObject)j["points_unity"];
                Vector3 V(JToken t) => t is JArray a ? new Vector3(a[0].Value<float>(), a[1].Value<float>(), a[2].Value<float>()) : Vector3.zero;
                // where the hands hold, if not on the nulls of those names (`hands`: a two-handed club held as real right-handed
                // people hold it, the dominant hand toward the head and the off hand at the butt, 2026-11-18): the weapon's frame
                // is the main hand's, so every point is taken from there
                var hands = (JObject)j["hands"];
                var main = hands?["main"] != null ? V(hands["main"]) : Vector3.zero;
                Vector3 P(string k) => (pts?[k] is JArray ? V(pts[k]) : Vector3.zero) - (pts?[k] is JArray ? main : Vector3.zero);
                var w = new CombatSet.Weapon
                {
                    Id = id, HasOff = pts?["grip_off"] != null, HasMuzzle = pts?["muzzle"] != null,
                    GripOff = hands?["off"] != null ? V(hands["off"]) - main : P("grip_off"), Muzzle = P("muzzle"), Tip = pts?["tip"] != null ? P("tip") : P("muzzle"),
                    HasButt = pts?["butt"] != null, Butt = P("butt"),
                    PointNames = pts != null ? pts.Properties().Select(x => x.Name).ToArray() : new string[0],
                };
                w.PointsAt = w.PointNames.Select(P).ToArray();
                var size = j["size_m"] is JArray sz ? sz[2].Value<float>() : 0.4f;
                w.Length = Mathf.Max(size, Mathf.Max(Mathf.Abs(w.Tip.z), Mathf.Abs(w.Muzzle.z)));
                // both paints, the first on the model by name
                var paint1 = new List<Material>(); var paint2 = new List<Material>();
                var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                var v1 = (JObject)j["variants"]?["v1"]?["materials"] ?? (JObject)j["materials"];
                var v2 = (JObject)j["variants"]?["v2"]?["materials"];
                var changed = false;
                foreach (var m in v1.Properties())
                {
                    var spec1 = (JObject)m.Value;
                    var spec2 = v2?[m.Name] as JObject;
                    var mat1 = Material(dir, id, m.Name, "v1", spec1, spec1);
                    var mat2 = spec2 != null ? Material(dir, id, m.Name, "v2", spec2, spec1) : mat1;
                    paint1.Add(mat1); paint2.Add(mat2);
                    if (imp != null)
                        // the model's material by the sidecar's slot name, or as the staging tool names it in the FBX,
                        // "<weapon>_<slot>" (bat's "baseball_bat" is "bat_baseball_bat" in bat.fbx: remapped by the plain
                        // name alone, the model kept its imported material and the test of the paints failed, 2026-11-17)
                        foreach (var name in new[] { m.Name, $"{id}_{m.Name}" })
                        {
                            var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                            imp.GetExternalObjectMap().TryGetValue(key, out var now);
                            if (now != mat1) { imp.AddRemap(key, mat1); changed = true; }
                        }
                }
                if (changed) imp.SaveAndReimport();
                w.Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                w.Paint1 = paint1.ToArray(); w.Paint2 = paint2.ToArray();
                l.Add(w);
            }
            // each model laid in its weapon's frame by its own nulls (the FBX root carries the exporter's axis turn); a weapon
            // whose points lie on one line takes its twist from one whose points fix it (one exporter, one import)
            Quaternion? like = null;
            foreach (var w in l) { w.Fit(); if (w.FittedFull && like == null) like = w.ModelRot; }
            foreach (var w in l)
            {
                var fit = w.FittedFull ? w.Fit() : w.Fit(like);
                if (fit > 0.001f) Debug.LogWarning($"CombatAnimatorBuild: {w.Id}: its nulls fit the sidecar's points within {fit * 100f:0.0} cm only");
            }
            return l.ToArray();
        }

        /// <summary>A weapon's material in one paint (URP Lit; maps by the sidecar, missing ones from the first paint).</summary>
        private static Material Material(string dir, string id, string slot, string paint, JObject spec, JObject first)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogError("URP Lit shader not found"); return null; }
            var path = $"{dir}/{id}_{Safe(slot)}_{paint}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var fresh = m == null;
            if (fresh) m = new Material(shader);
            Texture2D Map(string k) { var f = (string)spec[k] ?? (string)first[k]; return f != null ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{f}") : null; }
            var baseMap = Map("BaseColor"); var nrm = Map("Normal"); var mask = Map("Mask");
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", Color.white);
            if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            if (mask != null)
            {
                // mask: R metallic, G occlusion, A smoothness (the staging's own; its G carries the mesh's baked occlusion)
                m.SetTexture("_MetallicGlossMap", mask);
                m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetTexture("_OcclusionMap", mask);
                m.SetFloat("_OcclusionStrength", 1f);
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            var glass = ((string)first["material"]) == "glass";
            if (glass)
            {
                // URP Lit, transparent, premultiplied (keeps the highlights on clear glass), alpha from the base map
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 1f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            m.name = $"{id}_{slot}_{paint}";
            if (fresh) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        private static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
    }
}
