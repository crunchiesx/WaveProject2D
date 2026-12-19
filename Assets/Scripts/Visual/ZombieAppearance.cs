using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ZombieAppearance : MonoBehaviour
{
    public enum Clothing { Original, Denim, Workwear, Burgundy, FieldKhaki, Hospital }
    public enum Skin { Original, Ash, Sickly }

    [SerializeField] private bool randomizeClothing = true;
    [SerializeField] private bool randomizeSkin = true;
    [SerializeField] private Clothing clothing;
    [SerializeField] private Skin skin;

    private static readonly int ClothingId = Shader.PropertyToID("_Clothing");
    private static readonly int SkinId = Shader.PropertyToID("_Skin");

    // Cosmetic choices should not advance the game's spawn or weapon RNG.
    private static readonly System.Random Randomizer = new System.Random();
    private static MaterialPropertyBlock properties;

    private SpriteRenderer sprite;

    private void OnEnable()
    {
        Clothing outfit = randomizeClothing
            ? (Clothing)Randomizer.Next((int)Clothing.Hospital + 1)
            : clothing;

        Skin complexion = randomizeSkin
            ? (Skin)Randomizer.Next((int)Skin.Sickly + 1)
            : skin;

        Apply(outfit, complexion);
    }

    public void Apply(Clothing outfit, Skin complexion)
    {
        if (!sprite) sprite = GetComponent<SpriteRenderer>();

        properties ??= new MaterialPropertyBlock();
        sprite.GetPropertyBlock(properties);
        properties.SetFloat(ClothingId, (int)outfit);
        properties.SetFloat(SkinId, (int)complexion);
        sprite.SetPropertyBlock(properties);
    }
}

