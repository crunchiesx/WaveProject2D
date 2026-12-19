using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ZombiePaletteBaker
{
    private const string Source = "Assets/Assets/Sprites/Zombie";
    private const string Data = Source + "/Palette";
    private const string MaskName = "_ZombieMask";

    private static readonly int[,] Ramps = {
        { 0x141925, 0x324e72, 0x7597b6 }, // denim
        { 0x2b1815, 0xc46a24, 0xffbd56 }, // workwear
        { 0x241320, 0x862d40, 0xda7363 }, // burgundy
        { 0x201e16, 0x7c7047, 0xc8bc83 }, // field khaki
        { 0x222836, 0x9aafb0, 0xe5e7d6 }, // hospital
        { 0x221f2c, 0x827986, 0xd4baba }, // ash
        { 0x1d2516, 0x799345, 0xd9db73 }, // sickly
        { 0, 0, 0 }
    };

    private static Color32 RGB(int n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);

    private static Texture2D Save(string name, int width, int height, Color32[] pixels, bool mask)
    {
        string path = Data + "/" + name + ".png";

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = !mask;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Color32 Classify(Color32 pixel, int zombieType, float flash)
    {
        if (pixel.a == 0) return default;

        // Remove the baked red overlay only for region detection.
        float r = (pixel.r - 255 * flash) / (1 - flash);
        float g = (pixel.g - 92 * flash) / (1 - flash);
        float b = (pixel.b - 64 * flash) / (1 - flash);

        if (g < 22 || r > 2.8f * g) return default;

        bool cloth, skin;
        float clothingMidtone, skinMidtone;

        switch (zombieType)
        {
            case 0: // dark teal jacket
                cloth = g >= r + 5 && b > r + 2 && g >= b - 3;
                skin = g > b + 10 && r > b && g >= r - 5;
                clothingMidtone = 52;
                skinMidtone = 114;
                break;
            case 1: // orange vest, keep reflective stripes and dark undershirt
                cloth = r > 70 && r > g * 1.55f && g > b * 1.6f;
                skin = g > b + 12 && g > r * .78f && r < 186;
                clothingMidtone = 95;
                skinMidtone = 141;
                break;
            default: // faded tan shirt
                cloth = r > g + 9 && g > b + 8 && b > g * .58f && r < g * 1.65f;
                skin = g > b + 10 && g >= r - 10 && r >= b + 8;
                clothingMidtone = 135;
                skinMidtone = 103;
                break;
        }

        if (!cloth && !skin) return default;

        float value = (.30f * r + .58f * g + .12f * b) / (cloth ? clothingMidtone : skinMidtone);
        float shade = Mathf.Clamp01(value * .62f - .09f);

        return new Color32((byte)Mathf.RoundToInt(shade * 255), cloth ? (byte)128 : (byte)255,
            (byte)Mathf.RoundToInt(flash * 1.65f * 255), 255);
    }

    [MenuItem("Tools/Zombies/Rebuild palette textures")]
    public static void Bake()
    {
        if (!AssetDatabase.IsValidFolder(Data)) AssetDatabase.CreateFolder(Source, "Palette");

        BakePalette();

        foreach (string file in Directory.GetFiles(Source, "Zombie_*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            if (path.StartsWith(Data + "/", StringComparison.Ordinal)) continue;

            BakeMask(path);
        }
    }

    private static void BakePalette()
    {
        var colors = new Color32[32 * 8];

        for (int row = 0; row < 8; row++)
        {
            for (int x = 0; x < 32; x++)
            {
                int segment = x < 16 ? 0 : 1;
                Color32 start = RGB(Ramps[row, segment]);
                Color32 end = RGB(Ramps[row, segment + 1]);
                float progress = (x - segment * 16) / 16f;

                colors[row * 32 + x] = Color32.Lerp(start, end, progress);
            }
        }

        Save("ZombiePalette", 32, 8, colors, false);
    }

    private static void BakeMask(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        int zombieType = int.Parse(name.Split('_')[1]);
        bool isHit = name.EndsWith("_Hit");
        bool isDeath = name.EndsWith("_Death");

        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        Texture2D mask;

        try
        {
            source.LoadImage(File.ReadAllBytes(path));
            Color32[] pixels = source.GetPixels32();

            for (int i = 0; i < pixels.Length; i++)
            {
                // Each sheet has three columns of 48px frames, starting at the top left.
                int row = (source.height - 1 - i / source.width) / 48;
                int column = (i % source.width) / 48;
                float flash = GetFlash(row * 3 + column, isHit, isDeath);

                pixels[i] = Classify(pixels[i], zombieType, flash);
            }

            mask = Save(name + "_Mask", source.width, source.height, pixels, true);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(source);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var secondary = importer.secondarySpriteTextures ?? Array.Empty<SecondarySpriteTexture>();

        importer.secondarySpriteTextures = secondary
            .Where(entry => entry.name != MaskName)
            .Append(new SecondarySpriteTexture { name = MaskName, texture = mask })
            .ToArray();

        importer.SaveAndReimport();
    }

    private static float GetFlash(int frame, bool isHit, bool isDeath)
    {
        if (isHit)
        {
            return frame switch
            {
                1 => 0.5f,
                2 => 0.27f,
                3 => 0.08f,
                _ => 0f
            };
        }

        if (isDeath)
        {
            return frame switch
            {
                1 => 0.29f,
                2 => 0.065f,
                _ => 0f
            };
        }

        return 0f;
    }
}
