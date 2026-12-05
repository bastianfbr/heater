using System.Runtime.CompilerServices;

namespace Heater.App;

internal static class SingleFile
{
    /// <summary>
    /// En exécutable unique, le Windows App SDK est extrait dans un dossier
    /// temporaire : il faut lui indiquer où se trouvent ses fichiers.
    /// </summary>
    [ModuleInitializer]
    internal static void Initialize() =>
        Environment.SetEnvironmentVariable("MICROSOFT_WINDOWSAPPRUNTIME_BASE_DIRECTORY", AppContext.BaseDirectory);
}
