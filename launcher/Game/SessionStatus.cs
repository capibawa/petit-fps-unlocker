namespace PetitFpsUnlocker.Game;

internal enum SessionState
{
    Waiting,
    Active,
    Error,
}

/// <summary>What <see cref="UnlockerSession"/> is doing, for the status line.</summary>
internal readonly record struct SessionStatus(SessionState State, string Text);
