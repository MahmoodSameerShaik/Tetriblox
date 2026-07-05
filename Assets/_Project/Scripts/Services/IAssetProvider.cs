using System;
using UnityEngine;

namespace Tetriblox.Services
{
    /// <summary>
    /// Abstract asset loading service mapping system keys to actual Unity assets.
    /// Decoupled to support Addressable assets integration.
    /// </summary>
    public interface IAssetProvider
    {
        /// <summary>
        /// Loads a Sprite asset by key identifier.
        /// </summary>
        void LoadSprite(string assetKey, Action<Sprite> onLoaded);

        /// <summary>
        /// Loads an AudioClip asset by key identifier.
        /// </summary>
        void LoadAudio(string assetKey, Action<AudioClip> onLoaded);

        /// <summary>
        /// Loads a Prefab GameObject by key identifier.
        /// </summary>
        void LoadPrefab(string assetKey, Action<GameObject> onLoaded);
    }
}
