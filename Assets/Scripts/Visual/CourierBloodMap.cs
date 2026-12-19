using System;
using UnityEngine;

/// <summary>One player-local stain map, shared by the Courier's feet and all weapon poses.</summary>
internal sealed class CourierBloodMap : IDisposable
{
    // The Courier uses centered 80px frames. Keep this in sync with CourierPalette.shader.
    private const int Size = 80;

    private readonly Color32[] pixels = new Color32[Size * Size];
    private readonly System.Random random = new System.Random();

    private bool pendingUpload;
    private float lastLevel;

    public Texture2D Texture { get; } = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true)
    {
        name = "Courier blood",
        filterMode = FilterMode.Point,
        wrapMode = TextureWrapMode.Clamp,
        hideFlags = HideFlags.DontSave
    };

    public void Dispose() => UnityEngine.Object.Destroy(Texture);

    public void Clear()
    {
        Array.Clear(pixels, 0, pixels.Length);
        lastLevel = 0f;
        pendingUpload = true;
    }

    // A whole wave of hits in one frame still needs only one upload.
    public void Flush()
    {
        if (!pendingUpload) return;

        Texture.SetPixels32(pixels);
        Texture.Apply(false, false);
        pendingUpload = false;
    }

    private float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

    // Scatter one batch per nine percentage points, independent of slider drag speed.
    // The shader reveals individual pixels as the level rises within each batch.
    public void FillTo(float before, float target)
    {
        float level = Mathf.Max(before, lastLevel);

        while (level < target)
        {
            float next = Mathf.Min(1f, level + .09f);
            Splash(Vector2.zero, next - level, level, next);
            level = next;
        }
    }

    public void Splash(Vector2 direction, float amount, float before, float after)
    {
        if (before < lastLevel)
        {
            RemoveFadedPixels(before);
        }

        lastLevel = after;

        // Local +Y is the front. The jacket and bag extend farther behind the pivot.
        float angle = direction.sqrMagnitude > .000001f
            ? Mathf.Atan2(direction.y, direction.x)
            : Range(-Mathf.PI, Mathf.PI);

        float strength = Mathf.Clamp01(amount / .09f);

        StampCore(angle, strength, before, after);
        StampSpray(angle, strength, before, after);
        pendingUpload = true;
    }

    // Decay happens in the shader. Discard hidden marks before increasing the level.
    private void RemoveFadedPixels(float level)
    {
        float cutoff = level * 255f;

        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].b > cutoff || level <= 0f)
            {
                pixels[i] = default;
            }
        }
    }

    private void StampCore(float angle, float strength, float before, float after)
    {
        // The outer spray can miss the silhouette, especially near the weapon.
        // Put a compact core inside the same side of the reference pose.
        float coreAngle = angle + Range(-.22f, .22f);
        int coreX = Size / 2 + Mathf.RoundToInt(8f * Mathf.Cos(coreAngle));
        int coreY = Size / 2 - 3 + Mathf.RoundToInt(7f * Mathf.Sin(coreAngle));

        Stamp(coreX, coreY, strength < .35f ? 2 : 3, before, after);
    }

    private void StampSpray(float angle, float strength, float before, float after)
    {
        int clusters = 1 + Mathf.RoundToInt(3f * strength);

        for (int i = 0; i < clusters; i++)
        {
            float spread = i == 0 ? .30f : .95f;
            float clusterAngle = angle + Range(-spread, spread);

            float radius = i == 0 ? Range(.83f, 1f) : Range(.47f, 1.12f);
            int x = Size / 2 + Mathf.RoundToInt(16f * Mathf.Cos(clusterAngle) * radius);
            int y = Size / 2 - 4 + Mathf.RoundToInt(14f * Mathf.Sin(clusterAngle) * radius);
            int size = i == 0 ? Mathf.RoundToInt(1 + 3 * strength) : random.Next(1, 4);

            Stamp(x, y, size, before, after);

            for (int j = 0; j < size; j++)
            {
                Stamp(x + random.Next(-5, 6), y + random.Next(-5, 6), 0, before, after);
            }
        }
    }

    private void Stamp(int x, int y, int radius, float before, float after)
    {
        // RGB store patch opacity, overlap and the blood level at which the pixel fades.
        // The largest possible offset from the center is 25px, inside the 40px half-frame.
        byte density = (byte)random.Next(16, 256);

        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int distance = dx * dx + dy * dy;
                if (distance > radius * radius || (distance > 0 && random.Next(5) == 0)) continue;

                int index = (y + dy) * Size + x + dx;
                Color32 old = pixels[index];

                if (old.a != 0)
                {
                    old.g = (byte)Math.Min(255, old.g + random.Next(45, 96));
                    pixels[index] = old;
                    continue;
                }

                float threshold = Mathf.Lerp(before, after, Range(.05f, .95f));

                // Even at the cap, new marks have a range of lifetimes.
                if (before >= 1f) threshold = Range(.72f, .99f);

                pixels[index] = new Color32(density, 0, (byte)(threshold * 255f), 255);
            }
        }
    }
}
