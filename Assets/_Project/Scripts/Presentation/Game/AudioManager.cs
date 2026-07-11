using UnityEngine;

namespace Tetriblox.Presentation.Game
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager? Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        public void PlayBooster() => PlaySFX("sfx_booster_activate");
        public void PlayExplosion() => PlaySFX("sfx_bomb_explosion");
        public void PlayHammer() => PlaySFX("sfx_hammer_impact");
        public void PlayShuffle() => PlaySFX("sfx_shuffle_queue");
        public void PlayFreeze() => PlaySFX("sfx_freeze_time");
        public void PlayHint() => PlaySFX("sfx_hint_calc");
        public void PlayUndo() => PlaySFX("sfx_undo_rewind");

        private void PlaySFX(string name)
        {
            // Logging audio triggers as stubs for future sprint asset bindings
            Debug.Log($"[AUDIO] Playing sound effect: {name}");
        }
    }
}
