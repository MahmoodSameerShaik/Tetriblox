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
        public Sprite EmptyCellSprite;
        public Sprite BackgroundSprite;
        public Sprite BoardFrameSprite;

        [Header("Materials & Rendering")]
        public Material BlockMaterial;
        public Color BloomColor = Color.cyan;

        [Header("Particles & Effects")]
        public GameObject ClearLineParticlePrefab;
        public GameObject SpawnPieceParticlePrefab;

        [Header("Audio Tracks")]
        public AudioClip BackgroundMusic;
        public AudioClip ClearLineSFX;
        public AudioClip BlockLockSFX;
    }
}
