using System;
using System.Reflection;
using _00_WorkFolder.JUN.Script.Music;

// The timeline drawer expects GetCueLeadSeconds, but MusicPlayer exposes no public
// timing method. Reuse its existing calculation, including the player's early window.
internal static class MusicPlayerCueExtensions
{
    private static readonly Func<MusicPlayer, PatternMarker, float> CueLead =
        (Func<MusicPlayer, PatternMarker, float>)typeof(MusicPlayer)
            .GetMethod("CueLead", BindingFlags.Instance | BindingFlags.NonPublic)
            .CreateDelegate(typeof(Func<MusicPlayer, PatternMarker, float>));

    internal static float GetCueLeadSeconds(this MusicPlayer player, PatternMarker marker)
        => CueLead(player, marker);
}
