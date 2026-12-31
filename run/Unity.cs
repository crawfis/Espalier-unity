using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>
/// What this edition of Espalier knows of Unity. An application here is a Unity game, so the pack it is built on is
/// the same for all of them. It is started from a text kept in Espalier's folder (unity/pack.md), since a pack is
/// written to and so cannot live there itself. The platform it names is several repositories in one folder.
/// </summary>
static class UnityPack
{
    /// <summary>The name of the pack's folder, among the packs there are.</summary>
    public const string Name = "unity";

    /// <summary>What the page and a message call it, for someone who has not seen a pack.</summary>
    public const string Called = "Unity, with EventsPublisher";

    /// <summary>The text a new Unity pack is started from.</summary>
    public static string Seed(string root) => Path.Combine(root, "unity", "pack.md");

    /// <summary>Where the Unity pack is, or is started: beside the packs there are, or in a folder "packs" beside Espalier's.</summary>
    public static string Folder(string root)
    {
        var packs = Setup.Packs(root);
        if (packs.FirstOrDefault(p => Path.GetFileName(p.Folder).Equals(Name, StringComparison.OrdinalIgnoreCase)).Folder is { Length: > 0 } there) return there;
        string beside = packs.Select(p => Path.GetDirectoryName(p.Folder)).OfType<string>().FirstOrDefault() ?? Path.Combine(Beside(root), "packs");
        return Path.Combine(beside, Name);
    }

    /// <summary>The folder Espalier's own folder is in. The repositories of the platform are looked for there first.</summary>
    static string Beside(string root) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))) ?? root;

    /// <summary>The repositories the text names, each with the address its notes give for it in brackets after its name, or an empty one.</summary>
    public static List<(string Name, string From)> Repositories(List<string> seed)
    {
        var names = (T.Get(seed, "REPOSITORIES") ?? "").Split(',', ';').Select(x => x.Trim()).Where(x => x.Length > 0 && !x.StartsWith('<')).ToList();
        return names.Select(n => (n, seed.Select(l => Regex.Match(l, @"^\s*-\s*`?" + Regex.Escape(n) + @"`?\s*\((https?://[^\s)]+)\)"))
            .Where(m => m.Success).Select(m => m.Groups[1].Value).FirstOrDefault() ?? "")).ToList();
    }

    /// <summary>
    /// Starts the Unity pack in a folder: the text, with the folder that holds the repositories and the maintainer
    /// filled in. Every repository has to be there to be read, so one that is missing stops it, with what to type.
    /// </summary>
    /// <param name="holds">The folder the repositories are in. Without it, the folder Espalier's own is in.</param>
    public static string Start(string root, string pack, string owner, string? holds)
    {
        string seedFile = Seed(root);
        if (!File.Exists(seedFile)) throw new EspalierError($"There is no pack at {pack}, and {seedFile}, which a Unity pack is started from, is missing.");
        var seed = T.Read(seedFile);
        string platform = Path.GetFullPath(holds is { Length: > 0 } ? holds : Beside(root));
        var missing = Repositories(seed).Where(r => !Directory.Exists(Path.Combine(platform, r.Name))).ToList();
        if (missing.Count > 0)
            throw new EspalierError(
                $"A Unity game is built on {Repositories(seed).Count} repositories, which are read from one folder. In {platform}, {(missing.Count == 1 ? "this one is" : "these are")} missing:\n" +
                string.Join("\n", missing.Select(r => r.From.Length > 0 ? $"  git clone {r.From} \"{Path.Combine(platform, r.Name)}\"" : $"  {r.Name}")) +
                "\nClone what is missing and set the application up again. Where they are in another folder, say so: espalier init --repositories <that folder>");
        string Filled(string line) =>
            line.StartsWith("PACK:", StringComparison.Ordinal) ? $"PACK: {Path.GetFileName(pack)}"
            : line.StartsWith("PLATFORM:", StringComparison.Ordinal) ? $"PLATFORM: {platform.Replace('\\', '/')}"
            : line.StartsWith("MAINTAINER:", StringComparison.Ordinal) ? $"MAINTAINER: {owner}"
            : line;
        T.Write(Path.Combine(pack, "pack.md"), seed.Select(Filled).ToList());
        return $"Started the Unity pack at {Path.Combine(pack, "pack.md")}, from {seedFile}. The first run reads the repositories in {platform} into it.\n";
    }
}

/// <summary>
/// The Unity Editors a role call left open. An Editor that a call started with no window goes on by itself when the
/// call ends, and holds its project's files, so the folder it is in can be neither removed nor copied. The programs a
/// call left are found by the folders they name, and a builder works in a folder that stays: its version's.
/// </summary>
static class UnityEditors
{
    /// <summary>
    /// The folder a call worked in, where that is a piece's folder under the application's code and so is not one that
    /// is removed when the call ends. Null for a call that worked elsewhere, or in the whole of the code.
    /// </summary>
    public static string? WorkedIn(App a, string callDir)
    {
        if (a.Code.Length == 0) return null;
        var m = T.Read(Path.Combine(callDir, "task.md")).Select(l => Regex.Match(l, @"^WORKING FOLDER: (.+?)\. ")).FirstOrDefault(x => x.Success);
        if (m == null) return null;
        try
        {
            string folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(m.Groups[1].Value));
            string code = Path.TrimEndingDirectorySeparator(Path.GetFullPath(a.Code));
            return folder.StartsWith(code + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? folder : null;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
    }
}
