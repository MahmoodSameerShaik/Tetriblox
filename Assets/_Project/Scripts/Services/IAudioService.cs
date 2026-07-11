namespace Tetriblox.Services
{
    /// <summary>
    /// Manages game sound effects and background music tracks.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>
        /// Plays a sound effect by its identifier key.
        /// </summary>
        void PlaySFX(string clipKey);

        /// <summary>
        /// Starts background music playback, looping it automatically.
        /// </summary>
        void PlayMusic(string trackKey, bool loop = true);

        /// <summary>
        /// Stops the currently playing background music.
        /// </summary>
        void StopMusic();

        /// <summary>
        /// Configures master sound effects volume.
        /// </summary>
        void SetSFXVolume(float volume);

        /// <summary>Configures master background music volume.</summary>
        void SetMusicVolume(float volume);

        #region Audio Hooks (Sprint 3 Architecture)
        void PlayButton();
        void PlayDrop();
        void PlayRotate();
        void PlayHold();
        void PlayClear();
        void PlayCombo();
        void PlayVictory();
        void PlayFailure();
        void PlayMenu();
        #endregion

        #region Audio Hooks (Sprint 4 Extensions)
        /// <summary>Plays a popup open sound.</summary>
        void PlayPopupOpen();

        /// <summary>Plays a popup close/dismiss sound.</summary>
        void PlayPopupClose();

        /// <summary>Plays a world map node unlock sound.</summary>
        void PlayNodeUnlock();

        /// <summary>Plays a single star reveal chime (used per-star in animations).</summary>
        void PlayStarEarned();

        /// <summary>Plays a line clear effect sound (more pronounced than PlayClear).</summary>
        void PlayLineClear();
        #endregion
    }
}
