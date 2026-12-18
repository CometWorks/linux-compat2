using HarmonyLib;
using Keen.VRage.Library.Diagnostics;
using Keen.VRage.Library.Localization;
using Keen.VRage.Library.Utils;

namespace ClientPlugin.Patches.UIDisplay;

// The main menu's quit button and its confirmation dialog say "Exit to Windows". Name the
// distribution instead, in every language whose text contains the word. Every localization
// file passes through LoadTextsToTarget, so the two entries are rewritten once as they load
// and GetText stays untouched.
[HarmonyPatch(typeof(LocalizationPackage), nameof(LocalizationPackage.LoadTextsToTarget))]
[HarmonyPatchCategory("Finish")]
internal static class LocalizationPackageExitLabelPatch
{
    private static readonly StringId[] Ids =
    [
        StringId.Get("MenuQuit"),
        StringId.Get("ExitToWindowsDialogTitle"),
    ];

    private const int MaxNameLength = 24;

    private static string osName;

    // The texts may have loaded before the patch is applied, so rewrite whatever the text
    // manager holds already. TryGet does not instantiate the singleton early.
    static bool Prepare()
    {
        if (
            SingletonManager.TryGet<TextManager>(out var manager)
            && manager.TextSource is LocalizationPackage package
        )
        {
            Postfix(package._baseLanguageStrings);
            Postfix(package._localizedStrings);
        }
        return true;
    }

    static void Postfix(Dictionary<StringId, ContentText> target)
    {
        foreach (var id in Ids)
        {
            if (
                !target.TryGetValue(id, out var text)
                || text.Text?.Contains("Windows", StringComparison.Ordinal) != true
            )
                continue;
            osName ??= ReadOsName("/etc/os-release");
            text.Text = text.Text.Replace("Windows", osName, StringComparison.Ordinal);
            target[id] = text;
            Log.Default?.WriteLine($"[LinuxCompat] {id}: \"{text.Text}\"");
        }
    }

    // Some PRETTY_NAMEs carry the release and edition, too long for a button.
    private static string ReadOsName(string path)
    {
        string pretty = null,
            name = null;
        try
        {
            foreach (var line in File.ReadLines(path))
            {
                if (line.StartsWith("PRETTY_NAME=", StringComparison.Ordinal))
                    pretty = line[12..].Trim('"', '\'', ' ');
                else if (line.StartsWith("NAME=", StringComparison.Ordinal))
                    name = line[5..].Trim('"', '\'', ' ');
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }

        return !string.IsNullOrEmpty(pretty) && pretty.Length <= MaxNameLength ? pretty
            : !string.IsNullOrEmpty(name) ? name
            : "Linux";
    }
}
