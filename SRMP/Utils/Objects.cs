using System;
using System.Collections.Generic;

namespace SRMultiplayer
{
    /// <summary>
    /// Used marking the game time movement status
    /// </summary>
    public enum PauseState
    {
        Pause,
        Playing
    }

    /// <summary>
    /// Handles basic user data to be used for connection communication
    /// The UUID and ignored mod list persist across releases.
    /// </summary>
    [Serializable]
    public struct UserData
    {
        public Guid UUID;
        public List<string> IgnoredMods;
    }
}
