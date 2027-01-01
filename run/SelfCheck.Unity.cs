namespace Espalier;

/// <summary>What this edition adds for Unity: the pack an application gets, a platform of several repositories, and the text each role is given.</summary>
static partial class SelfCheck
{
    static void OnUnity(string tmp, string espalier, Action<bool, string> Check)
    {
        // Unity 1. The Unity pack. An application that names neither a pack nor a platform is a Unity game. Its pack is
        // started from the text kept with Espalier, with the folder that holds the repositories filled in, and only
        // where every repository it names is there to be read.
        string holds = Path.Combine(tmp, "unity-repositories"), game = Path.Combine(tmp, "unity-game");
        string packDir = UnityPack.Folder(espalier);
        var seed = T.Read(UnityPack.Seed(espalier));
        var named = UnityPack.Repositories(seed);
        Directory.CreateDirectory(holds);
        Directory.CreateDirectory(game);
        var opt = new Dictionary<string, string> { ["owner"] = "Tester", ["repositories"] = holds };
        string refused = "";
        try { Setup.Init(espalier, game, opt); } catch (EspalierError e) { refused = e.Message; }
        bool nothingMade = !File.Exists(Path.Combine(packDir, "pack.md")) && !File.Exists(Path.Combine(game, App.StateFolder, "app.md"));
        foreach (var r in named) Directory.CreateDirectory(Path.Combine(holds, r.Name));
        string said = Setup.Init(espalier, game, opt);
        var made = T.Read(Path.Combine(packDir, "pack.md"));
        var a = new App(espalier, game);
        Check(named.Count >= 2 && named.All(r => r.From.StartsWith("https://", StringComparison.Ordinal) && refused.Contains($"git clone {r.From} ")) && nothingMade
              && said.Contains("Started the Unity pack") && T.Get(made, "PLATFORM") == holds.Replace('\\', '/') && T.Get(made, "MAINTAINER") == "Tester" && T.Get(made, "PACK") == UnityPack.Name
              && made.Count == seed.Count && a.Repositories.SequenceEqual(named.Select(r => r.Name)) && a.PlatformFolders().Count == named.Count
              && a.PlatformFolders().All(f => Path.GetDirectoryName(f) == holds) && a.BuildOutput() is { } leave && leave.Contains("Library") && a.Pack().Blank().Count == 0,
            "an application set up with neither a pack nor a platform gets the Unity pack, started from Espalier's own text with the folder of the repositories and the maintainer filled in; " +
            "while a repository is missing nothing is made, and what to clone is said; a role is let into each repository and not into the folder that holds them");

        // Unity 2. A platform of several repositories. Its commit is the commits of all of them, a file is named from the
        // folder that holds them, and what changed is asked of each repository that moved.
        var (commitOf, changedFiles, trackedFiles) = (App.CommitOf, App.ChangedFiles, App.TrackedFiles);
        try
        {
            App.CommitOf = null; App.ChangedFiles = null; App.TrackedFiles = null;
            string two = Path.Combine(tmp, "two-repositories"), home = Path.Combine(tmp, "on-two"), pack = Path.Combine(tmp, "pack-of-two");
            var machine = new Machine(espalier);
            bool Git(string repository, params string[] args) => App.Git(machine, Path.Combine(two, repository), new[] { "-c", "user.name=Tester", "-c", "user.email=tester@example.invalid", "-c", "commit.gpgsign=false" }.Concat(args).ToArray()) != null;
            bool Commit(string repository, string file, string text)
            {
                T.WriteText(Path.Combine(two, repository, file.Replace('/', Path.DirectorySeparatorChar)), text);
                return Git(repository, "add", file) && Git(repository, "commit", "-q", "-m", "a change");
            }
            bool git = true;
            foreach (string r in new[] { "One", "Two" })
            {
                Directory.CreateDirectory(Path.Combine(two, r));
                git &= Git(r, "init", "-q") && Commit(r, $"Runtime/{r}.cs", "// first\n");
            }
            T.Write(Path.Combine(pack, "pack.md"), new[] { "PACK: two", $"PLATFORM: {two}", "REPOSITORIES: One, Two", "MAINTAINER: Tester", "RULES: NONE", "BUILD: NONE", "BUILD OUTPUT: NONE", "", "Two repositories." });
            T.Write(Path.Combine(home, App.StateFolder, "app.md"), new[] { "APP: on-two", $"PACK: {pack}", "CODE: code" });
            T.Write(Path.Combine(home, App.StateFolder, "roles.md"), new[] { "owner: Tester" });
            var b = new App(espalier, home);
            string was = b.PlatformAt();
            var tracked = b.Tracked() ?? new();
            git &= Commit("Two", "Runtime/Two.cs", "// second\n");
            string now = new App(espalier, home).PlatformAt();
            var changed = b.Changed(was, now);
            Check(!git || (was.Split('+').Length == 2 && was.Split('+').All(c => c.Length == 12) && now != was && now.Split('+')[0] == was.Split('+')[0]
                           && tracked.OrderBy(x => x).SequenceEqual(new[] { "One/Runtime/One.cs", "Two/Runtime/Two.cs" }) && changed != null && changed.SequenceEqual(new[] { "Two/Runtime/Two.cs" })
                           && b.Changed(was, was)!.Count == 0 && b.Changed("one-commit-only", now) == null && b.RepositoryOf("Two/Runtime/Two.cs") == "Two" && b.RepositoryOf("elsewhere/x.cs") == "One"),
                "a platform of several repositories is at the commits of all of them, joined; its files are named from the folder that holds them; and when one repository moves, only its files are said to have changed" +
                (git ? "" : " (not tried: git made no repository here)"));
        }
        finally { App.CommitOf = commitOf; App.ChangedFiles = changedFiles; App.TrackedFiles = trackedFiles; }

        // Unity 3. What holds on Unity is given to every role, after the rules all roles follow, and a role's own part
        // after its text. A builder's version folder is where a Unity Editor it left open would be looked for.
        string builder = Roles.RoleText(a, "builder"), triage = Roles.RoleText(a, "triage");
        string callDir = Path.Combine(a.Dir, "calls", "0001-builder-tree-play-jump-s-opus"), version = Path.Combine(a.Code, "play", "jump", "v1");
        T.WriteText(Path.Combine(callDir, "task.md"), $"ROLE: builder\nWORKING FOLDER: {version.Replace('\\', '/')}. It is yours.\n");
        string elsewhere = Path.Combine(a.Dir, "calls", "0002-framer-app-s-opus");
        T.WriteText(Path.Combine(elsewhere, "task.md"), $"ROLE: framer\nWORKING FOLDER: {Path.Combine(elsewhere, "work").Replace('\\', '/')}. It is yours.\n");
        string whole = Path.Combine(a.Dir, "calls", "0003-examiner-tree-s-opus");
        T.WriteText(Path.Combine(whole, "task.md"), $"ROLE: examiner\nWORKING FOLDER: {a.Code.Replace('\\', '/')}. It holds all the code.\n");
        Check(builder.Split("## On Unity").Length == 3 && builder.IndexOf("## On Unity", StringComparison.Ordinal) < builder.IndexOf("# Builder", StringComparison.Ordinal)
              && builder.LastIndexOf("## On Unity", StringComparison.Ordinal) > builder.IndexOf("## Reply ends with", StringComparison.Ordinal) && triage.Split("## On Unity").Length == 2
              && UnityEditors.WorkedIn(a, callDir) == Path.GetFullPath(version) && UnityEditors.WorkedIn(a, elsewhere) == null && UnityEditors.WorkedIn(a, whole) == null,
            "every role is given what holds on Unity after the rules all roles follow, and a role that has a part of its own is given that after its text; " +
            "the folder a builder worked in is found from its task, so that a Unity Editor left open there is ended with the call, and the whole code folder is not taken for one");
    }
}
