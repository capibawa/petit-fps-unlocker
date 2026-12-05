namespace PetitFpsUnlocker.Game;

internal enum SessionState
{
    Waiting,
    Active,
    Error,
}

internal readonly record struct SessionStatus(SessionState State, string Text);
