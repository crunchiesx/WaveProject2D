using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Editor-only registration for the Courier's 80px, 3/3/2 sprite sheets.
// All landmarks are in pixels from the top left. The neutral pose is Handgun Idle 00.
internal static class CourierBloodUVBaker
{
    private const string Root = "Assets/Assets/Sprites/Player/Courier/";
    private const int Size = 80;
    private const int Width = Size * 3;

    [MenuItem("Tools/Courier/Bake blood UVs")]
    public static void Bake()
    {
        int changed = 0;
        foreach (string path in Directory.GetFiles(Root + "Palette", "Courier_*_Mask.png"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            string[] parts = name.Split('_');
            string sprite = Root + parts[1] + "/" + name.Substring(0, name.Length - "_Mask".Length) + ".png";
            Color32[] source = Read(sprite);
            Color32[] mask = Read(path);
            bool modified = false;
            for (int frame = 0; frame < 8; frame++)
            {
                var pose = new Pose(parts[1], parts[2], frame, source, mask);
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int index = Index(frame, x, y);
                    Color32 pixel = mask[index];
                    int region = Region(pixel);
                    if (region == 0) continue;

                    Vector2 uv = pose.Map(new Vector2(x, y), region);
                    int u = Mathf.Clamp(Mathf.RoundToInt(uv.x), 0, Size - 1);
                    int v = Size - 1 - Mathf.Clamp(Mathf.RoundToInt(uv.y), 0, Size - 1);
                    // Green has 40 possible values per outfit region. Store 40 pairs
                    // of columns there, with the odd/even bit in blue alongside the row.
                    byte green = (byte)(region * 40 - 20 + u / 2);
                    byte blue = (byte)(2 * v + u % 2);
                    if (pixel.g == green && pixel.b == blue) continue;
                    mask[index] = new Color32(pixel.r, green, blue, pixel.a);
                    modified = true;
                }
            }
            if (!modified) continue;
            var result = new Texture2D(Width, Width, TextureFormat.RGBA32, false, true);
            try
            {
                result.SetPixels32(mask);
                result.Apply(false);
                File.WriteAllBytes(path, result.EncodeToPNG());
                changed++;
            }
            finally { UnityEngine.Object.DestroyImmediate(result); }
        }
        if (changed > 0)
        {
            // Secondary texture changes can leave the atlas using its previous mask page.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(Root + "PlayerSpriteAtlas.spriteatlasv2",
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }
        Debug.Log($"Courier blood UVs baked. Updated {changed} masks.");
    }

    private static Color32[] Read(string path)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        try
        {
            if (!texture.LoadImage(File.ReadAllBytes(path)) || texture.width != Width || texture.height != Width)
                throw new InvalidDataException($"Expected a 240x240 Courier sheet at {path}");
            return texture.GetPixels32();
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    private static int Region(Color32 pixel) => (pixel.g + 20) / 40;
    private static int Index(int i, int x, int y) =>
        (Width - 1 - i / 3 * Size - y) * Width + i % 3 * Size + x;

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
    }

    // Project onto a bone. Preserve distance across the sleeve/leg while
    // accounting for foreshortening along the bone.
    private static Vector2 Segment(Vector2 p, Vector2 a, Vector2 b, Vector2 from, Vector2 to)
    {
        Vector2 axis = b - a;
        Vector2 dest = to - from;
        float t = Vector2.Dot(p - a, axis) / axis.sqrMagnitude;
        float across = Vector2.Dot(p - a, Vector2.Perpendicular(axis.normalized));
        return from + dest * Mathf.Clamp01(t) + Vector2.Perpendicular(dest.normalized) * across
            + dest.normalized * ((t - Mathf.Clamp01(t)) * axis.magnitude);
    }

    private static float Distance(Vector2 p, Vector2 a, Vector2 b)
    {
        float t = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude);
        return (p - Vector2.Lerp(a, b, t)).sqrMagnitude;
    }

    private static readonly Vector2 Hat = new Vector2(40, 36);
    private static readonly Vector2 Stripe = new Vector2(30, 57);
    private static readonly Vector2 LeftShoulder = new Vector2(30, 42);
    private static readonly Vector2 LeftElbow = new Vector2(23, 37);
    private static readonly Vector2 LeftWrist = new Vector2(40, 24);
    private static readonly Vector2 RightShoulder = new Vector2(44, 52);
    private static readonly Vector2 RightElbow = new Vector2(54, 47);
    private static readonly Vector2 RightWrist = new Vector2(56, 38);

    // The four reload cycles share the same reach after accounting for grip height.
    private static readonly Vector2[] ReachElbow = {
        LeftElbow, new(19,39), new(17,42), new(20,47), new(22,48), new(17,43), new(19,38), LeftElbow
    };
    private static readonly Vector2[] ReachWrist = {
        LeftWrist, new(23,30), new(18,48), new(25,52), new(29,53), new(19,48), new(24,29), LeftWrist
    };
    private static readonly int[] HitRoll = { 3, 10, 16, 13, 7, 3, -2, 0 };
    private static readonly int[] WalkRoll = { -1,-2,-4,2,-1,8,8,7 };
    private static readonly int[] BackRoll = { -1,3,5,4,1,0,-3,0 };
    private static readonly int[] IdleRoll = { 0,0,2,3,4,4,2,1 };
    private static readonly int[] ReloadRoll = { 0,-5,-6,-4,2,5,-5,0 };
    private static readonly int[] FallRoll = { 0,8,10,5,4,3,0,1 };

    private sealed class Pose
    {
        private readonly int frame;
        private readonly string action;
        private readonly int offset;
        private readonly Vector2 hat, stripe;
        private readonly float roll;
        private readonly bool feet;

        public Pose(string weapon, string action, int frame, Color32[] source, Color32[] mask)
        {
            this.action = action;
            this.frame = frame;
            feet = weapon == "Feet";
            if (feet || action == "Death") return;
            offset = weapon == "DoubleBarrel" ? 4 : weapon == "Handgun" ? 0 : 6;
            roll = action switch {
                "Idle" => IdleRoll[frame], "Movement" => WalkRoll[frame],
                "Backward" => BackRoll[frame], "Hit" => HitRoll[frame],
                "Reload" => ReloadRoll[frame], _ => 0
            };
            // The cap and the light diagonal bag stripe move independently.
            // Measure their centers per frame, including weapon-specific recoil.
            Vector2 capSum = default, stripeSum = default;
            int caps = 0, stripes = 0;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int n = Index(frame, x, y);
                Color32 c = source[n];
                if (Region(mask[n]) == 1 && x >= 26 && x <= 53 && y < 56)
                {
                    capSum += new Vector2(x, y);
                    caps++;
                }
                if (x < 48 && y > 42 && c.a > 128 && c.r > 170 && c.g > 170 && c.b > 155)
                {
                    stripeSum += new Vector2(x, y);
                    stripes++;
                }
            }
            if (caps == 0) throw new InvalidDataException($"Missing cap in {weapon} {action} {frame}");
            hat = capSum / caps;
            stripe = stripes > 0 ? stripeSum / stripes : hat + Rotate(Stripe - Hat, -roll);
        }

        public Vector2 Map(Vector2 p, int region)
        {
            if (feet) return Foot(p, region, action, frame);
            if (action == "Death") return Fall(p, frame);
            Vector2 torso = Hat + Rotate(p - hat, roll);
            if (region == 1) return torso;
            if (action == "Hit") return torso;

            if (action == "Reload" && frame > 0 && frame < 7)
            {
                Vector2 q = p - new Vector2(0, offset);
                if (q.x < 30 && q.y < 56 && region == 2)
                {
                    Vector2 elbow = ReachElbow[frame], wrist = ReachWrist[frame];
                    Vector2 shoulder = new Vector2(30, frame == 1 || frame == 6 ? 39 : 38);
                    float upper = Distance(q, shoulder, elbow);
                    float lower = Distance(q, elbow, wrist);
                    if (Mathf.Min(upper, lower) <= 30)
                        return upper < lower
                            ? Segment(q, shoulder, elbow, LeftShoulder, LeftElbow)
                            : Segment(q, elbow, wrist, LeftElbow, LeftWrist);
                }
            }

            if (region == 5 && p.y > 60)
                return Boot(p, p.x < 40, new Vector2(p.x < 40 ? 30 : 49, 64 + offset));
            if (region == 3 || (torso.y >= 48 && p.x < 44))
                return Stripe + Rotate(p - stripe, roll * .6f);
            return torso;
        }
    }

    // Knee and ankle positions in each half-stride. Phase 4 swaps the load-bearing leg.
    private readonly struct Leg
    {
        public readonly Vector2 Knee, Ankle;
        public Leg(int kx, int ky, int ax, int ay)
        {
            Knee = new Vector2(kx, ky);
            Ankle = new Vector2(ax, ay);
        }
    }

    private static readonly Leg[] Forward = {
        new(31,32,29,21), new(31,31,30,28), new(31,34,30,47), new(31,40,30,55),
        new(30,47,30,63), new(30,43,30,57), new(31,31,29,46), new(31,31,27,24)
    };
    private static readonly Leg[] Backward = {
        new(30,47,30,63), new(31,40,30,55), new(31,34,30,47), new(31,31,30,28),
        new(31,32,29,21), new(31,31,27,26), new(31,32,29,47), new(30,45,30,60)
    };
    private static readonly Leg[] StrafeL = {
        new(23,39,13,38), new(24,35,19,38), new(28,33,24,38), new(33,32,34,46),
        new(35,33,38,49), new(32,31,32,45), new(27,30,23,37), new(24,34,16,38)
    };
    private static readonly Leg[] StrafeR = {
        new(56,40,66,46), new(55,37,62,45), new(51,35,54,45), new(47,35,44,49),
        new(45,37,42,50), new(48,36,47,49), new(52,36,55,46), new(55,39,60,46)
    };

    private static Vector2 Boot(Vector2 p, bool left, Vector2 ankle)
    {
        return new Vector2(left ? 27 : 53, 51) + p - ankle;
    }

    private static Vector2 Foot(Vector2 p, int region, string action, int i)
    {
        bool left = p.x < 40;
        int sign = left ? -1 : 1;
        Leg leg;
        if (action == "Idle")
            leg = left ? new Leg(31,32,30,46) : new Leg(50,37,50,51);
        else if (action == "StrafeLeft" || action == "StrafeRight")
        {
            bool mirror = action == "StrafeRight";
            leg = (left != mirror ? StrafeL : StrafeR)[i];
            if (mirror)
                leg = new Leg(80-(int)leg.Knee.x, (int)leg.Knee.y, 80-(int)leg.Ankle.x, (int)leg.Ankle.y);
        }
        else
        {
            leg = (action == "Forward" ? Forward : Backward)[(i + (left ? 0 : 4)) % 8];
            if (!left) leg = new Leg(80-(int)leg.Knee.x, (int)leg.Knee.y, 80-(int)leg.Ankle.x, (int)leg.Ankle.y);
        }
        if (region == 5) return Boot(p, left, leg.Ankle);
        Vector2 hip = new Vector2(40 + 6 * sign, 43);
        Vector2 knee = new Vector2(40 + 10 * sign, 33);
        Vector2 ankle = new Vector2(40 + 13 * sign, 48);
        // The thigh occludes the shin during the passing poses.
        if (Distance(p, hip, leg.Knee) < 27)
            return Segment(p, hip, leg.Knee, hip, knee);
        return Segment(p, leg.Knee, leg.Ankle, knee, ankle);
    }

    private static readonly Vector2[] FallHat = {
        new(41,38), new(40,40), new(39,39), new(39,38),
        new(40,22), new(40,16), new(40,12), new(40,13)
    };
    private static readonly Vector2[] FallStripe = {
        new(32,59), new(33,61), new(34,61), new(33,60),
        new(35,42), new(39,36), new(40,31), new(40,32)
    };
    private static readonly Vector2[] FallHands = {
        new(23,30),new(28,18),new(18,19),new(18,20)
    };
    private static readonly Vector2[] FallElbows = {
        new(25,36),new(26,25),new(25,24),new(25,25)
    };

    private static Vector2 Fall(Vector2 p, int i)
    {
        Vector2 relative = p - FallHat[i];
        if (relative.sqrMagnitude < 115 || relative.y < -4)
            return Hat + Rotate(relative, FallRoll[i]);
        if (i < 4)
        {
            if (relative.y > 14 && p.x < 45)
                return Stripe + Rotate(p - FallStripe[i], FallRoll[i]);
            if (i >= 2 && p.x < 29)
                return Segment(p, new Vector2(26,46), new Vector2(24,38), LeftElbow, LeftWrist);
            return Hat + Rotate(relative, FallRoll[i]);
        }
        bool left = p.x < 40;
        int sign = left ? -1 : 1;
        if (p.y >= (i == 4 ? 47 : i == 5 ? 42 : 38))
        {
            Vector2 hip = new Vector2(40 + sign*5, i == 4 ? 47 : i == 5 ? 42 : 38);
            Vector2 knee = new Vector2(40 + sign*(i == 7 ? 9 : 7), i == 4 ? 51 : 49);
            Vector2 ankle = new Vector2(40 + sign*(i == 7 ? 10 : i == 4 ? 5 : 7), i == 4 ? 57 : 59);
            if (p.y >= ankle.y) return Boot(p, left, ankle);
            Vector2 referenceKnee = new Vector2(40 + sign*10, 33);
            return p.y < knee.y
                ? Segment(p, hip, knee, new Vector2(40 + sign*6,43), referenceKnee)
                : Segment(p, knee, ankle, referenceKnee, new Vector2(40 + sign*13,48));
        }
        if (Mathf.Abs(relative.x) > 9 && p.y < FallStripe[i].y)
        {
            Vector2 shoulder = new Vector2(40 + sign*9, FallStripe[i].y - 5);
            Vector2 elbow = FallElbows[i-4], hand = FallHands[i-4];
            if (!left) { elbow.x = 80 - elbow.x; hand.x = 80 - hand.x; }
            return Distance(p, shoulder, elbow) < Distance(p, elbow, hand)
                ? Segment(p, shoulder, elbow, left ? LeftShoulder : RightShoulder, left ? LeftElbow : RightElbow)
                : Segment(p, elbow, hand, left ? LeftElbow : RightElbow, left ? LeftWrist : RightWrist);
        }
        return Stripe + (p - FallStripe[i]);
    }
}
