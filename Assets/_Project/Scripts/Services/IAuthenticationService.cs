using System;

namespace Tetriblox.Services
{
    /// <summary>
    /// Governs player identity/sign-in. The default implementation only supports anonymous
    /// (locally-generated id) sign-in - platform sign-in methods honestly report unavailable
    /// rather than faking success, since no SDK is integrated.
    /// </summary>
    public interface IAuthenticationService
    {
        void SignInAnonymously(Action<bool> onComplete);
        void SignInWithGooglePlayGames(Action<bool> onComplete);
        void SignInWithGameCenter(Action<bool> onComplete);

        string? PlayerId { get; }
        bool IsAuthenticated { get; }
    }
}
