using UnityEngine;

namespace Tetriblox.Presentation.Theme
{
    /// <summary>
    /// Configuration asset containing visual assets defining a thematic skin.
    /// ScriptableObject to decouple asset configuration from code.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTheme", menuName = "Tetriblox/Theme Data")]
    public class ThemeData : ScriptableObject
    {
        public string ThemeId = "Default";
        
        [Header("Sprites")]
        public Sprite[] BlockSprites = new Sprite[7]; // Blocks corresponding to the 7 tetromino types
        public Sprite EmptyCellSprite = default!;
        public Sprite BackgroundSprite = default!;
        public Sprite BoardFrameSprite = default!;

        [Header("Materials & Rendering")]
        public Material BlockMaterial = default!;
        public Color BloomColor = Color.cyan;

        [Header("Particles & Effects")]
        public GameObject ClearLineParticlePrefab = default!;
        public GameObject SpawnPieceParticlePrefab = default!;

        [Header("Audio Tracks")]
        public AudioClip BackgroundMusic = default!;
        public AudioClip ClearLineSFX = default!;
        public AudioClip BlockLockSFX = default!;
    }
}
