using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ZombiePaletteBaker
{
    const string Source = "Assets/Assets/Sprites/Zombie";
    const string Data = Source + "/Palette";
    const string MaskName = "_ZombieMask";
    static readonly int[,] Ramps = {
        {0x141925,0x324e72,0x7597b6}, // denim
        {0x2b1815,0xc46a24,0xffbd56}, // workwear
        {0x241320,0x862d40,0xda7363}, // burgundy
        {0x201e16,0x7c7047,0xc8bc83}, // field khaki
        {0x222836,0x9aafb0,0xe5e7d6}, // hospital
        {0x221f2c,0x827986,0xd4baba}, // ash
        {0x1d2516,0x799345,0xd9db73}, // sickly
        {0,0,0}
    };

    static Color32 RGB(int n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);

    static Texture2D Save(string name, int width, int height, Color32[] pixels, bool mask)
    {
        string path = Data + "/" + name + ".png";
        var t = new Texture2D(width,height,TextureFormat.RGBA32,false,true);
        t.SetPixels32(pixels);
        t.Apply();
        File.WriteAllBytes(path,t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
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

    static Color32 Classify(Color32 pixel, int type, float flash)
    {
        if (pixel.a == 0) return default;
        // Remove the baked red overlay only for region detection.
        float r = (pixel.r - 255 * flash) / (1 - flash);
        float g = (pixel.g - 92 * flash) / (1 - flash);
        float b = (pixel.b - 64 * flash) / (1 - flash);
        if (g < 22 || r > 2.8f*g) return default;
        bool cloth, skin;
        float clothMid, skinMid;
        switch(type)
        {
            case 0: // dark teal jacket
                cloth = g >= r + 5 && b > r + 2 && g >= b - 3;
                skin = g > b + 10 && r > b && g >= r - 5;
                clothMid = 52; skinMid = 114;
                break;
            case 1: // orange vest, keep reflective stripes and dark undershirt
                cloth = r > 70 && r > g * 1.55f && g > b * 1.6f;
                skin = g > b + 12 && g > r * .78f && r < 186;
                clothMid = 95; skinMid = 141;
                break;
            default: // faded tan shirt
                cloth = r > g + 9 && g > b + 8 && b > g * .58f && r < g * 1.65f;
                skin = g > b + 10 && g >= r - 10 && r >= b + 8;
                clothMid = 135; skinMid = 103;
                break;
        }
        if (!cloth && !skin) return default;
        float value = (.30f*r + .58f*g + .12f*b) / (cloth ? clothMid : skinMid);
        float shade = Mathf.Clamp01(value * .62f - .09f);
        return new Color32((byte)Mathf.RoundToInt(shade*255),cloth ? (byte)128 : (byte)255,
            (byte)Mathf.RoundToInt(flash * 1.65f * 255),255);
    }

    [MenuItem("Tools/Zombies/Rebuild palette textures")]
    public static void Bake()
    {
        if (!AssetDatabase.IsValidFolder(Data)) AssetDatabase.CreateFolder(Source,"Palette");
        var colors = new Color32[32*8];
        for (int row=0;row<8;row++)
        for (int x=0;x<32;x++)
        {
            int segment=x<16?0:1;
            colors[row*32+x]=Color32.Lerp(RGB(Ramps[row,segment]),RGB(Ramps[row,segment+1]),(x-segment*16)/16f);
        }
        Save("ZombiePalette",32,8,colors,false);
        foreach (var file in Directory.GetFiles(Source,"Zombie_*.png",SearchOption.AllDirectories))
        {
            string path=file.Replace('\\','/');
            if (path.StartsWith(Data+"/",StringComparison.Ordinal)) continue;
            string name=Path.GetFileNameWithoutExtension(path);
            int type=int.Parse(name.Split('_')[1]);
            var src=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            src.LoadImage(File.ReadAllBytes(path));
            var pixels=src.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
            {
                // Source sheets use a 3x3 grid of 48px cells, starting at the top left.
                int cell = (src.height - 1 - i / src.width) / 48 * 3 + (i % src.width) / 48;
                float flash=0;
                if (name.EndsWith("_Hit")) flash = cell == 1 ? .5f : cell == 2 ? .27f : cell == 3 ? .08f : 0;
                if (name.EndsWith("_Death")) flash = cell == 1 ? .29f : cell == 2 ? .065f : 0;
                pixels[i]=Classify(pixels[i],type,flash);
            }
            var map=Save(name+"_Mask",src.width,src.height,pixels,true);
            UnityEngine.Object.DestroyImmediate(src);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            var secondary=importer.secondarySpriteTextures ?? Array.Empty<SecondarySpriteTexture>();
            importer.secondarySpriteTextures=secondary.Where(s=>s.name!=MaskName)
                .Append(new SecondarySpriteTexture {name=MaskName,texture=map}).ToArray();
            importer.SaveAndReimport();
        }
    }
}
