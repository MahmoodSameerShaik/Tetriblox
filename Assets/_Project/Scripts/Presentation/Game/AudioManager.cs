using UnityEngine;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// No real audio assets exist in this project (Assets/_Project/Audio is empty) - this stays a
    /// stub until real sound content is produced, tracked in RELEASE_CHECKLIST.md.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager? Instance { get; private set; }

        private ITetribloxLogger? _logger;

        private void Awake()
        {
            Instance = this;
            _logger = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<ITetribloxLogger>();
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
            _logger?.Log(LogSeverity.Verbose, $"Playing sound effect: {name}", "AUDIO");
        }
    }
}
