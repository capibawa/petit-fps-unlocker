using System.IO.MemoryMappedFiles;

namespace PetitFpsUnlocker.Game;

/// <summary>The DLL that versions up to 1.2.1 loaded into the game.</summary>
internal static class LegacyStub
{
    /// <summary>Whether a running game still has it loaded. It can't be unloaded, and would fight over the frame rate.</summary>
    public static bool IsLoaded()
    {
        try
        {
            using var shared = MemoryMappedFile.OpenExisting(@"Global\PetitFpsUnlocker.SharedState.v2", MemoryMappedFileRights.Read);
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }

    public static void DeleteFiles()
    {
        if (!Directory.Exists(AppPaths.DataDirectory))
            return;

        foreach (var file in Directory.EnumerateFiles(AppPaths.DataDirectory, "petit_fps_unlocker-*.dll"))
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use. Tried again next launch.
            }
        }
    }
}
