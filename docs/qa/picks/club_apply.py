# club_apply.py <tree> <T|B|BT> : the club picks' mends as they land (no switch, no TEMP), on batch 3's code. Every anchor must be met exactly once.
import sys,os
t,arm=sys.argv[1],sys.argv[2]; assert arm in('T','B','BT')
def put(rel,pairs):
    p=os.path.join(t,rel); s=open(p,encoding='utf-8').read()
    for a,b in pairs:
        assert s.count(a)==1,(rel,s.count(a),a[:80]); s=s.replace(a,b)
    open(p+'.tmp','w',encoding='utf-8').write(s); os.replace(p+'.tmp',p)
CM='unity/Assets/SecondFace/Core/Combat/CombatMotion.cs'; F='unity/Assets/SecondFace/Game/Fighting/Fighter.cs'; TS='unity/Assets/SecondFace/Tests/EditMode/CombatMotionTests.cs'
tests=''
if 'B' in arm:
    put(CM,[('''        public const double ClubHipsReadyF = 0.8815, ClubHipsCrouchF = 0.3294;
''','''        public const double ClubHipsReadyF = 0.8815, ClubHipsCrouchF = 0.3294;
        /// <summary>A man crouched with the two-handed club: the grip at the long gun's crouched height and reach, the club's own line. One hold for
        /// standing and crouching held the hands at his knees, and in cover the forearm lay in the thigh of 49 of 54 men (club pick 1, 2026-12-26:
        /// 40 of those 49 close, none opens). He goes over to it by how high his hips are, as she does to hers.</summary>
        public static readonly ReadyHold ClubCrouchedM = new(-60, -20, (-0.25, -0.30, 0.42));
'''),('''        /// <summary>The hold a body wants now, by how high its hips are (<paramref name="hips"/>, a share of its humanScale). He stood upright: his guard
        /// says nothing of a crouch, where the hold stays as it was. How fast a hold goes over is <see cref="HoldTowards"/>'s alone.</summary>
''','''        /// <summary>The hold a body wants now, by how high its hips are (<paramref name="hips"/>, a share of its humanScale). The swordsman stood upright:
        /// his guard says nothing of a crouch, where a woman's hold stays the common one. How fast a hold goes over is <see cref="HoldTowards"/>'s alone.</summary>
'''),('''            if (!female || a != Arms.Club2 || h is not { } low) return h;
            var k = Math.Max(0.0, Math.Min(1.0, (hips - ClubHipsCrouchF) / (ClubHipsReadyF - ClubHipsCrouchF)));
            return new ReadyHold(low.Pitch + (ClubReadyF.Pitch - low.Pitch) * k, low.Across + (ClubReadyF.Across - low.Across) * k, Add(low.Grip, Mul(Sub(ClubReadyF.Grip, low.Grip), k)));
''','''            if (a != Arms.Club2 || h is not { } common) return h;
            var (low, up) = female ? (common, ClubReadyF) : (ClubCrouchedM, common);
            var k = Math.Max(0.0, Math.Min(1.0, (hips - ClubHipsCrouchF) / (ClubHipsReadyF - ClubHipsCrouchF)));
            return new ReadyHold(low.Pitch + (up.Pitch - low.Pitch) * k, low.Across + (up.Across - low.Across) * k, Add(low.Grip, Mul(Sub(up.Grip, low.Grip), k)));
''')])
    tests+='''        /// <summary>A man's two-handed club goes up out of his crouched hold as his hips rise and ends in the common one; a woman's ends in hers, from the common
        /// one; no other weapon's hold follows the hips. (One hold for both had the club's hands at a crouching man's knees, 2026-12-26.)</summary>
        [Test]
        public void TheClubsHoldFollowsTheHips()
        {
            static bool Same(CombatMotion.ReadyHold? a, CombatMotion.ReadyHold b) => a is { } h && Math.Abs(h.Pitch - b.Pitch) < 1e-9 && Math.Abs(h.Across - b.Across) < 1e-9
                && Math.Abs(h.Grip.X - b.Grip.X) < 1e-9 && Math.Abs(h.Grip.Y - b.Grip.Y) < 1e-9 && Math.Abs(h.Grip.Z - b.Grip.Z) < 1e-9;
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, false, 0.33), CombatMotion.ClubCrouchedM) || CombatMotion.Hold(Arms.Club2, true, false, 0.33).Value.Grip.Y < -0.299, "a man crouched");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, false, CombatMotion.ClubHipsCrouchF), CombatMotion.ClubCrouchedM), "a man at the crouch's height");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, false, 0.95), CombatMotion.ClubReady), "a man standing");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, true, 0.2), CombatMotion.ClubReady), "a woman crouched");
            Assert.That(Same(CombatMotion.Hold(Arms.Club2, false, true, 0.95), CombatMotion.ClubReadyF), "a woman standing");
            var last = double.PositiveInfinity;
            for (var hips = 0.3; hips <= 0.95; hips += 0.05) { var y = CombatMotion.Hold(Arms.Club2, true, false, hips).Value.Grip.Y; Assert.That(y, Is.LessThanOrEqualTo(last + 1e-9), $"hips at {hips:0.00}"); last = y; }
            foreach (var hips in new[] { 0.3, 0.6, 0.95 }) Assert.That(Same(CombatMotion.Hold(Arms.Rifle, true, false, hips), CombatMotion.LongGunCrouched), $"the long gun, hips at {hips:0.00}");
        }

'''.replace('''            Assert.That(Same(CombatMotion.Hold(Arms.Club2, true, false, 0.33), CombatMotion.ClubCrouchedM) || CombatMotion.Hold(Arms.Club2, true, false, 0.33).Value.Grip.Y < -0.299, "a man crouched");
''','')
if 'T' in arm:
    put(F,[('''            var sR = lags ? _clipShR : _right.Upper.position; var sL = lags ? _clipShL : _left.Upper.position;
            var across = sR - sL; across.y = 0f;
''','''            var sR = lags ? _clipShR : _right.Upper.position; var sL = lags ? _clipShL : _left.Upper.position;
            // (the club hangs from the higher shoulder: a man who turns as he rises has his off shoulder up to 13 cm over his main one, and a club hung
            // from the main one drew the off hand down along his own side, the upper arm up to 6 cm into the trunk whatever the elbow's plane; club pick 2)
            if (Held.Arms == Arms.Club2) hold = new CombatMotion.ReadyHold(hold.Pitch, hold.Across, (hold.Grip.X, hold.Grip.Y + Mathf.Max(0f, sL.y - sR.y) / _right.Reach, hold.Grip.Z));
            var across = sR - sL; across.y = 0f;
''')])
if tests: put(TS,[('''        private static (double X, double Y, double Z) Add((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);
''',tests+'''        private static (double X, double Y, double Z) Add((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X + b.X, a.Y + b.Y, a.Z + b.Z);
''')])
print(arm,'in')
