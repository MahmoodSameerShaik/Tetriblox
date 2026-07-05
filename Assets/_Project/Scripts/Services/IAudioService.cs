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

        /// <summary>
        /// Configures master background music volume.
        /// </summary>
        void SetMusicVolume(float volume);
    }
}
