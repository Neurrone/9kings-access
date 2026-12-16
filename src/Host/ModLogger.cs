using BepInEx.Logging;

namespace NineKingsAccess
{
    /// <summary>
    /// The mod's logger. Writes through BepInEx, so lines land in <c>BepInEx/LogOutput.log</c> beside
    /// the game. Call sites use <c>Main.Log?.Log(...)</c>.
    /// </summary>
    public sealed class ModLogger
    {
        private readonly ManualLogSource _source;

        public ModLogger(ManualLogSource source) { _source = source; }

        public void Log(string message) => _source.LogInfo(message);
        public void Warning(string message) => _source.LogWarning(message);
        public void Error(string message) => _source.LogError(message);
    }
}
