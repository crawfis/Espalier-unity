using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>
/// Setting a folder up as an application, from the command line or from the page, and what this machine already has
/// to choose from: the applications that were opened here, and the packs they are built on.
/// </summary>
static class Setup
{
    /// <summary>
    /// Sets a folder up as an application, or points one that already is at this espalier again.
    /// Everything it writes goes into the application's folder. Nothing is written to Espalier. Returns what to say of it.
    /// </summary>
    public static string Init(string root, string home, Dictionary<string, string> opt)
    {
        if ((home + Path.DirectorySeparatorChar).StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new EspalierError("An application lives in its own folder, outside Espalier. Go to that folder and run init there.");
        var dir = Path.Combine(home, App.StateFolder);
        string name = opt.GetValueOrDefault("name") ?? Path.GetFileName(home);
        string owner = opt.GetValueOrDefault("owner") ?? Environment.UserName;
        static string Slash(string p) => p.Replace('\\', '/');
        string started = "";

        if (!File.Exists(Path.Combine(dir, "app.md")))
        {
            string code = opt.GetValueOrDefault("code") ?? "code";
            // A project that is there already may have a folder of that name. Espalier clears up in its own, so it takes another.
            if (!opt.ContainsKey("code") && Directory.Exists(Path.Combine(home, code)) && Directory.EnumerateFileSystemEntries(Path.Combine(home, code)).Any()) code = "espalier-code";
            // An application here is a Unity game unless it is said to be built on something else, so the Unity pack
            // is the one it gets where neither a pack nor a platform is named.
            string pack = Path.GetFullPath(opt.GetValueOrDefault("pack") ?? (opt.ContainsKey("platform") ? throw new EspalierError(
                "'init' needs --pack <folder> with --platform: the folder the pack for that platform is, or is started, in.") : UnityPack.Folder(root)));
            if ((pack + Path.DirectorySeparatorChar).StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new EspalierError("A pack is written to as the platform is surveyed, so it cannot live inside Espalier's folder.");
            var packFile = Path.Combine(pack, "pack.md");
            if (!File.Exists(packFile) && !opt.ContainsKey("platform"))
                started = UnityPack.Start(root, pack, owner, opt.GetValueOrDefault("repositories"));
            else if (!File.Exists(packFile))
            {
                string platform = opt["platform"];
                T.Write(packFile, new[]
                {
                    $"PACK: {Path.GetFileName(pack)}", $"PLATFORM: {Slash(Path.GetFullPath(platform))}", $"MAINTAINER: {owner}",
                    "RULES: <the file in the platform that says how to work in it, if it has one>",
                    "BUILD: <how to build it>", "BUILD OUTPUT: <the folders a build writes inside a version's folder, such as bin, obj>", "", "Anything else a role should know before it touches this platform goes here.",
                });
                started = $"Started a pack at {packFile}. The cataloger drafts RULES, BUILD and the notes at the first run. Read them afterward.\n";
            }
            T.Write(Path.Combine(dir, "app.md"), new[] { $"APP: {name}", $"PACK: {Slash(pack)}", $"CODE: {code}" });
            T.Write(Path.Combine(dir, "description.md"), new[]
            {
                "> Write what you want built, in your own words, below these lines. What it is for and who will use",
                "> it matter most. Leave out how to build it. Lines that start with > are ignored.", "",
            });
            // Who holds each seat was said for this computer, or is worked out from the models whose tool is here.
            var machine = new Machine(root);
            var here = Here(machine);
            string Held(string seat) => $"{seat}: " + (machine.Seat(seat) ?? (Computer.Suggest(Computer.Seats.First(s => s.Name == seat), machine, here.Contains) is { Count: > 0 } who ? string.Join(", ", who)
                : machine.Models.Keys.FirstOrDefault() ?? "<a model from machine.md>"));
            T.Write(Path.Combine(dir, "roles.md"), new[]
            {
                $"owner: {owner}", $"platform-maintainer: {owner}", "",
                Held("cataloger"), Held("framer"), Held("surveyor"), Held("decomposer"), Held("binder"), Held("question-writer"), Held("pushback"), Held("collision"),
                Held("answer-writer"), Held("builder"), Held("builder small"), "small plan: 5", Held("comparer"), Held("overseer"), Held("outfitter"), Held("repair"), "hold: repair", "",
                $"tech-lead: {owner}", "", "ask: shape", Held("stand-in"), "",
                "A seat holds models from Espalier's machine.md, people, or both. A point marked FOR a seat that holds a",
                "person waits for that person, and is built on meanwhile. A point for a seat that holds only models is",
                "settled without anyone. Add seats as the application needs them, for example:   database-designer: claude-opus",
                "The tech-lead seat answers how the application is built: its language, its tools and its libraries. Give it a",
                "model in place of a person where the owner should not be asked such things.",
                "ask: says what still reaches a person. 'shape': every point that changes what the application is. 'critical':",
                "only the frame, the targets and architecture, the kind of program and its language, and a change to what one",
                "system offers another. 'nothing': no point. A detail never does. The stand-in answers the rest as the owner",
                "would, from their record. Add 'wait: 2h' to have it answer, after that long, a point that waits for a person.",
                "Add 'new build: when quiet', 'new build: every 3h' or 'new build: at 02:00' to have the whole application built again",
                "by itself once a build is kept, where pieces have changed. Without it one is made when you ask.",
                "Roles named after 'hold:' are never started by the scheduler; someone starts them by hand.",
                "The cataloger reads the platform part by part, and the parts are shared out among the models in its seat.",
            });
            foreach (var d in new[] { "tree", "points", "flags", "requests", "evidence", "issues", "calls" }) Directory.CreateDirectory(Path.Combine(dir, d));
            T.Write(Path.Combine(dir, ".gitignore"), new[]
            {
                "# Written by \"espalier init\". The record of each call is kept. Its scratch, the tools' own logs,",
                "# and the two files that say where Espalier is on this machine are not.",
                ".lock", ".running", ".stop", ".pause", ".build", "espalier.cmd", "espalier.sh", "calls/scratch/", "calls/ollama-serve.log",
                "calls/*/work/", "calls/*/log.jsonl", "calls/*/stdout.txt", "calls/*/stderr.txt", "calls/*/settings.json",
            });
        }

        // The application's own way in. These two files are the pointer to Espalier on this machine.
        var a = new App(root, home);
        File.WriteAllText(a.Rel("espalier.cmd"),
            "@echo off\r\nrem Points this application at Espalier on this machine. Written by \"espalier init\"; not kept in git.\r\n" +
            $"call \"{Path.Combine(root, "espalier.cmd")}\" --app \"%~dp0..\" %*\r\n");
        File.WriteAllText(a.Rel("espalier.sh"),
            "#!/usr/bin/env bash\n# Points this application at Espalier on this machine. Written by \"espalier init\"; not kept in git.\n" +
            $"exec \"{Slash(Path.Combine(root, "espalier.sh"))}\" --app \"$(cd \"$(dirname \"$0\")/..\" && (pwd -W 2>/dev/null || pwd))\" \"$@\"\n");

        // A Claude Code session started in the application's folder can read the platform, the pack and the method.
        AlsoReach(Path.Combine(home, ".claude", "settings.local.json"), a.PlatformFolders().Append(a.PackDir).Append(root).ToArray());
        var claudeMd = Path.Combine(home, "CLAUDE.md");
        var had = T.ReadText(claudeMd);
        if (!had.Contains("<!-- espalier -->"))
            T.WriteText(claudeMd, (had.Trim().Length > 0 ? had.TrimEnd() + "\n\n" : $"# {a.Name}\n\n") + string.Join("\n", new[]
            {
                "<!-- espalier -->",
                "## Built with Espalier",
                "",
                "**If your task names a ROLE and a WORKING FOLDER, you are a role call.** Your role text and your task",
                "govern, and the rest of this section is not for you.",
                "",
                "This application is built by a fixed method. What to build and why is in `.espalier/`: the frame, the spec",
                $"tree, the points and their answers. The code is in `{Slash(Path.GetRelativePath(home, a.Code))}/`, one folder per piece and one per version inside it.",
                "",
                "- Read anything. Change `.espalier/` only through Espalier: `.espalier\\espalier.cmd <command>` in",
                "  PowerShell, `./.espalier/espalier.sh <command>` in a Bash shell. `help` lists the commands. Never edit a",
                "  spec, a point, an answer, a version or the board by hand.",
                "- To do a role's work, run `begin <role> <target>` and follow the steps it prints.",
                "- Record an owner's answer word for word with `answer`. Never reword it, and never treat it as final:",
                "  it is read back and pushed back on.",
                "- A version is not edited after it is built. A change means a new version, asked for through Espalier.",
                $"- The platform is at `{Slash(a.Platform)}`{(a.Repositories.Count > 0 ? $" ({string.Join(", ", a.Repositories)})" : "")}. Use it. Do not copy from it or write beside it. If it is",
                "  wrong, say so. Never change it from here.",
                "<!-- /espalier -->",
            }));

        Remember(home);
        return started + $"{a.Name} is set up in {home}\n  state: {dir}\n  code:  {a.Code}\n  pack:  {a.PackDir}\n" +
                          $"Next: check {a.Rel("roles.md")}, then say what you want built on the answering page: .espalier\\espalier ask\n" +
                          $"  Or write it in {a.Rel("description.md")} and run here: .espalier\\espalier run";
    }

    /// <summary>Adds folders to permissions.additionalDirectories in a Claude Code settings file, keeping what is there.</summary>
    static void AlsoReach(string settingsFile, params string[] folders)
    {
        var json = File.Exists(settingsFile) ? System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(settingsFile)) as System.Text.Json.Nodes.JsonObject : null;
        json ??= new System.Text.Json.Nodes.JsonObject();
        var perms = json["permissions"] as System.Text.Json.Nodes.JsonObject ?? new System.Text.Json.Nodes.JsonObject();
        json["permissions"] = perms;
        var dirs = perms["additionalDirectories"] as System.Text.Json.Nodes.JsonArray ?? new System.Text.Json.Nodes.JsonArray();
        perms["additionalDirectories"] = dirs;
        foreach (var f in folders.Where(Directory.Exists).Select(Path.GetFullPath))
            if (!dirs.Any(d => string.Equals(d?.ToString(), f, StringComparison.OrdinalIgnoreCase))) dirs.Add(f);
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        var indented = new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true, TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver(),
        };
        File.WriteAllText(settingsFile, json.ToJsonString(indented) + "\n");
    }

    // ---------- what this machine has ----------

    /// <summary>The models whose tool is found on this machine, in the order machine.md lists them.</summary>
    public static List<string> Here(Machine machine)
    {
        var found = machine.Models.Values.Select(m => m.Via).Distinct().ToDictionary(via => via, via => Callers.Found(machine, via));
        return machine.Models.Values.Where(m => found[m.Via]).Select(m => m.Name).ToList();
    }

    /// <summary>
    /// Where the applications opened on this machine are listed, one folder to a line. It is outside Espalier's folder,
    /// which nothing is written to, and outside every application. The self-check keeps its own, and ESPALIER_LIST names another.
    /// </summary>
    public static string ListFile = Environment.GetEnvironmentVariable("ESPALIER_LIST") is { Length: > 0 } named ? named : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Espalier", "applications.txt");

    static bool IsApplication(string folder) => File.Exists(Path.Combine(folder, App.StateFolder, "app.md"));

    static bool SameFolder(string a, string b) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>Puts an application first on the list. The list is a convenience: where it cannot be written, nothing is said.</summary>
    public static void Remember(string home)
    {
        try
        {
            var was = File.Exists(ListFile) ? File.ReadAllLines(ListFile).Where(l => l.Trim().Length > 0).ToList() : new List<string>();
            if (was.Count > 0 && SameFolder(was[0], home)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ListFile)!);
            File.WriteAllLines(ListFile, was.Where(l => !SameFolder(l, home)).Prepend(Path.GetFullPath(home)).Take(50));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
    }

    /// <summary>The applications known here: those opened before, the last one first, then any other that lies beside Espalier's folder.</summary>
    public static List<string> Applications(string root)
    {
        var all = new List<string>();
        void Add(string folder) { if (IsApplication(folder) && !all.Any(x => SameFolder(x, folder))) all.Add(Path.GetFullPath(folder)); }
        try
        {
            if (File.Exists(ListFile)) foreach (string l in File.ReadAllLines(ListFile).Where(l => l.Trim().Length > 0)) Add(l.Trim());
            if (Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))) is { } beside)
                foreach (string d in Directory.GetDirectories(beside).OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) Add(d);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        return all;
    }

    /// <summary>The packs the known applications are built on, and any other pack that lies beside one of them: the folder of each, and its platform.</summary>
    public static List<(string Folder, string Platform)> Packs(string root)
    {
        var all = new List<(string Folder, string Platform)>();
        void Add(string folder)
        {
            if (File.Exists(Path.Combine(folder, "pack.md")) && !all.Any(x => SameFolder(x.Folder, folder)))
                all.Add((Path.GetFullPath(folder), (T.Get(T.Read(Path.Combine(folder, "pack.md")), "PLATFORM") ?? "").Trim()));
        }
        foreach (string home in Applications(root))
            if (T.Get(T.Read(Path.Combine(home, App.StateFolder, "app.md")), "PACK") is { Length: > 0 } pack)
                try { Add(Path.GetFullPath(Path.Combine(home, pack))); } catch (Exception e) when (e is IOException or ArgumentException or NotSupportedException) { }
        foreach (string parent in all.Select(x => Path.GetDirectoryName(x.Folder)).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            try { foreach (string d in Directory.GetDirectories(parent)) Add(d); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return all;
    }

    /// <summary>
    /// The pack for a platform: the one there is, or where one is started: beside the packs there are, or in a folder
    /// "packs" beside Espalier's. It is named after the platform's folder.
    /// </summary>
    public static string PackFor(string root, string platform)
    {
        foreach (var p in Packs(root))
            try { if (p.Platform.Length > 0 && SameFolder(p.Platform, platform)) return p.Folder; } catch (Exception e) when (e is ArgumentException or NotSupportedException) { }
        string name = Regex.Replace(Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(platform))).ToLowerInvariant(), @"[^a-z0-9.]+", "-").Trim('-');
        string beside = Packs(root).Select(p => Path.GetDirectoryName(p.Folder)).OfType<string>().FirstOrDefault()
                        ?? Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))) ?? root, "packs");
        string at = Path.Combine(beside, name.Length > 0 ? name : "platform");
        // Not in a folder that holds something else, such as the platform itself where it lies beside the packs.
        return Directory.Exists(at) && !File.Exists(Path.Combine(at, "pack.md")) ? at + "-pack" : at;
    }

    /// <summary>Has git keep an application's folder, where it is in no repository yet. Returns what to say of it.</summary>
    public static string KeepInGit(App a)
    {
        if (Flow.InGit(a.Home)) return "Its history is kept in the git repository its folder is in.";
        return a.GitIn(a.Home, "init", "-q") != null ? "Its history is kept in git: a repository was started in its folder." : "Git was not found, or would not start a repository there, so no history is kept.";
    }
}
