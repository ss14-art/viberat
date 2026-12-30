namespace Content.Server.GameTicking;

public sealed partial class ServerGameTicker
{
    // A failed opted-in Adventure rule pauses the current lobby until the normal round restart.
    // These guards only run at round flow boundaries; no game-map selection is changed here.
    internal bool AdventureSectorLoadFailed { get; set; }

    private bool AbortFailedAdventureRound()
    {
        if (!AdventureSectorLoadFailed)
            return false;

        ReplayEndRound();
        _startingRound = false;
        return true;
    }
}
