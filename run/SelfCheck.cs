using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>
/// Runs a small made-up application through the scheduler with scripted replies in place of
/// models. It checks the orchestration: what becomes ready when, how replies become state,
/// and how an answer spreads. It says nothing about how well any model plays a role.
/// </summary>
static partial class SelfCheck
{
    public static async Task<int> Run(string root)
    {
        // The state each check makes is kept, to look at on the page. Those of days before are not.
        Scratch.OldTries();
        // Three folders, as in real use: a copy of Espalier, a platform with its pack, and the application.
        var tmp = Path.Combine(Path.GetTempPath(), "espalier-selfcheck-" + Guid.NewGuid().ToString("N")[..8]);
        Scratch.TempRoot = Path.Combine(tmp, "temp");
        var espalier = Path.Combine(tmp, "espalier");
        CopyDir(Path.Combine(root, "method"), Path.Combine(espalier, "method"));
        // The text a Unity pack is started from is Espalier's own, and is read from its folder.
        T.WriteText(UnityPack.Seed(espalier), T.ReadText(UnityPack.Seed(root)));
        T.Write(Path.Combine(espalier, "machine.md"), new[]
        {
            "PARALLEL: script 4",
            "| name | via | id | tools | limit |", "|---|---|---|---|---|",
            "| s-opus | script | - | yes | 60 |", "| s-codex | script | - | yes | 60 |", "| s-small | script | - | no | 60 |",
            // A model on a tool that cannot be called. It holds no seat until the last part of the check.
            "| s-far | far | - | yes | 60 |",
        });
        var platform = Path.Combine(tmp, "platform");
        var platformFiles = new List<string> { "Draw/Draw.cs", "Grid/Grid.cs", "docs/draw.md", "tests/T.cs", "samples/Demo.cs", "README.md" };
        foreach (var f in platformFiles)
            T.WriteText(Path.Combine(platform, f.Replace('/', Path.DirectorySeparatorChar)), "// the platform\n");
        // A pack as "init --platform" starts it: RULES, BUILD and the notes are still blank.
        T.Write(Path.Combine(tmp, "pack", "pack.md"), new[]
        {
            "PACK: demo", $"PLATFORM: {platform}", "MAINTAINER: Tester", "RULES: <the file in the platform that says how to work in it, if it has one>",
            "BUILD: <how to build it>", "BUILD OUTPUT: <the folders a build writes inside a version's folder, such as bin, obj>", "",
            "Anything else a role should know before it touches this platform goes here.",
        });
        // The applications opened on this machine are the person's own list. The check keeps one of its own.
        Setup.ListFile = Path.Combine(tmp, "applications.txt");
        // So is the file that says what this computer has.
        Computer.MachineFile = Path.Combine(tmp, "this-computer", "machine.md");
        // And so is the list of who is let in from elsewhere.
        People.Folder = Path.Combine(tmp, "this-computer", "people");
        // The platform is not under git here. These stand in for its commit and for what changed between two.
        string commit = "c1";
        var changedFiles = new List<string>();
        App.CommitOf = _ => commit;
        App.ChangedFiles = (_, _, _) => changedFiles;
        App.TrackedFiles = _ => platformFiles;
        var home = Path.Combine(tmp, "maze");
        var dir = Path.Combine(home, App.StateFolder);
        T.Write(Path.Combine(dir, "app.md"), new[] { "APP: maze", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir, "description.md"), new[] { "> ignored", "A tool that draws a maze so a player can see where the walls are." });
        T.Write(Path.Combine(dir, "roles.md"), new[]
        {
            "owner: Tester", "platform-maintainer: Tester", "cataloger: s-opus, s-codex",
            "framer: s-opus", "surveyor: s-opus", "decomposer: s-opus", "binder: s-codex",
            "question-writer: s-opus, s-codex", "pushback: s-small, s-codex", "collision: s-opus, s-codex",
            "answer-writer: s-small", "builder: s-opus, s-codex", "builder small: s-small", "small plan: 5",
            "comparer: s-codex", "repair: s-opus", "hold: repair",
        });
        var a = new App(espalier, home);
        string EspalierFiles() => string.Join("|", Directory.GetFiles(espalier, "*", SearchOption.AllDirectories)
            .OrderBy(f => f).Select(f => $"{f}:{new FileInfo(f).Length}:{File.GetLastWriteTimeUtc(f).Ticks}"));
        string before = EspalierFiles();
        Callers.Script = (job, task) => Reply(a, job, task);
        var log = new StringWriter();
        var checks = new List<(bool Ok, string What)>();
        void Check(bool ok, string what) => checks.Add((ok, what));
        Node N(string key) => a.FindNode(key) ?? new Node(a, "tree/missing");
        Point P(string id) => new(a, id);
        string Lines() => log.ToString();

        // A call that another console has running is not started a second time: not by a run, and not by a second call by hand.
        var sameCall = Flow.Ready(a, new List<string>()).First(j => j.Role == "framer");
        string otherConsole = a.NewCallDir(sameCall.Role, sameCall.Target, sameCall.Model);
        T.Write(Path.Combine(otherConsole, "call.md"), new[]
        {
            $"ROLE: {sameCall.Role}", $"TARGET: {sameCall.Target}", $"MODEL: {sameCall.Model}", $"VARIANT: {sameCall.Variant}",
            $"STARTED: {T.Now()}", "RESULT: running", "NOTE: launched by process 4242",
        });
        Scheduler.AliveCheck = pid => pid == 4242;
        var notesMeanwhile = new List<string>();
        bool leftToFinish = Flow.Ready(a, notesMeanwhile).All(j => j.Role != "framer") && notesMeanwhile.Any(n => n.Contains("framer on app is already running"));
        bool notOpened = false;
        try { await Scheduler.Start(a, sameCall, CancellationToken.None); } catch (AlreadyRunning) { notOpened = true; }
        int callFolders = Directory.GetDirectories(a.Rel("calls")).Length;
        Scheduler.AliveCheck = _ => false;
        bool offeredAgain = Flow.Ready(a, new List<string>()).Any(j => j.Key == sameCall.Key);
        Scheduler.AliveCheck = null;
        Directory.Delete(otherConsole, true);
        Check(leftToFinish && notOpened && callFolders == 1 && offeredAgain,
            "a call that another console has running is not started a second time, by a run or by hand; when that console is gone it is ready again");

        // 1. From a description to everything that can be built without the platform request.
        await Scheduler.Run(a, 8, null, false, log);
        int CallNumber(string dir) => int.Parse(Path.GetFileName(dir)[..4]);
        List<string> Catalogings() => Directory.GetDirectories(a.Rel("calls"), "*-cataloger-*").OrderBy(d => d).ToList();
        string CallBy(string target) => a.Calls().Last(c => c.Role == "cataloger" && c.Target == target).Model;
        PackPart Part(string name) => a.Pack().Find(name) ?? new PackPart();
        List<string> Index(string part) => a.Pack().Section("purpose-index.md", part);
        var packMd = T.Read(Path.Combine(a.PackDir, "pack.md"));
        string listing = a.Calls().First(c => c.Role == "cataloger" && c.Target == "pack").Result;
        Check(a.Pack().Parts.Select(p => p.Name).SequenceEqual(new[] { "Draw", "Grid", "Samples" }) && a.Pack().LeftOut.SequenceEqual(new[] { "tests" }),
            "the cataloger listed the platform's parts, and what it left out");
        Check(listing.Contains("bin and obj folders") && listing.Contains("NoSuchFolder") && Part("Draw").Files.SequenceEqual(new[] { "Draw", "docs/draw.md" }),
            "what the list named that is not a folder or file of the platform was dropped, and the result says so");
        Check(listing.Contains("1 tracked file is in no part"), "the result says how many of the platform's files the list placed nowhere");
        Check(Part("Draw").ReadAt == "c1" && Part("Grid").ReadAt == "c1" && Part("Samples").ReadAt == "c1" && a.Pack().PartsAt == "c1" && Index("Grid").Count == 1,
            "each part was read, has its section of the purpose index, and records the commit it was read at");
        Check(CallBy("pack/Draw") != CallBy("pack/Grid"), "the two parts were read by two models");
        Check(T.Get(packMd, "RULES") == "README.md" && T.Get(packMd, "BUILD") == "make" && packMd.Contains("Guides are in docs/.") && T.Get(packMd, "DRAFTED BY")!.StartsWith("s-opus"),
            "what pack.md lacked was drafted, and the draft is marked as unread");
        Check(T.Get(packMd, "MAINTAINER") == "Tester" && T.Get(packMd, "PLATFORM") == platform, "the lines a person wrote in pack.md were kept, whatever the draft said");
        Check(a.Has("frame.md") && a.Has("survey.md"), "the frame and the survey are written");
        var surveyCall = Directory.GetDirectories(a.Rel("calls"), "*-surveyor-*").First();
        Check(Catalogings().Count == 4 && Catalogings().All(c => CallNumber(c) < CallNumber(surveyCall)), "the survey began only after every part had been read");
        Check(Index("Draw").Count == 2 && Index("Draw")[0].Contains("`Lib.Draw.Line`") && Index("Draw")[1] == "- Draw a wall as a run of lines: Lib.Draw.Path" && Index("Grid").Count == 1,
            "the survey's new line was added to its part's section; lines the pack already had were not added twice, and none was replaced");
        var aboutDocs = a.Items("requests", "R").Where(r => T.Get(r.L, "KIND") == "documents").ToList();
        (string Id, string File, List<string> L) docs = aboutDocs.Count > 0 ? aboutDocs[0] : ("none", "", new List<string>());
        Check(docs.Id == "R0001" && T.Get(docs.L, "STATE") == "open" && docs.L.Any(l => l.StartsWith("- docs/draw.md:3")) && aboutDocs.Count == 1,
            "the cataloger wrote one request for the documents that disagree with the source");
        string missing = a.Items("requests", "R").First(r => T.Get(r.L, "KIND") == "missing").Id;
        Check(File.Exists(Path.Combine(surveyCall, "out", "survey.md")) && !Directory.Exists(Path.Combine(surveyCall, "work", "_out")),
            "a role with tools left its files in its working folder, and they were moved into place");
        Check(T.ReadText(Path.Combine(surveyCall, "task.md")).Contains("/frame.md : frame.md") && !T.ReadText(Path.Combine(surveyCall, "task.md")).Contains("STATED:"),
            "its task names the files to read and does not paste them");
        var pushCall = Directory.GetDirectories(a.Rel("calls"), "*-pushback-*").First();
        Check(T.ReadText(Path.Combine(pushCall, "task.md")).Contains("--- brief by s-opus ---"), "a role without tools is given its text in full");
        Check(N("tree").L.Count > 0 && N("tree/grid").L.Count > 0 && N("tree/draw").L.Count > 0, "the application and its two systems have specs");
        Check(N("tree/grid/cells").State == "chosen", "a leaf with two specs was built twice, compared and chosen: " + N("tree/grid/cells").Chosen);
        Check(T.Get(N("tree/grid/cells").L, "EVIDENCE") == "E0001", "the comparison is recorded as evidence E0001");
        Check(T.Get(T.Read(N("tree/grid/cells").VersionFile("v1")), "BUILT BY") == "s-small", "the short-plan leaf went to the small model, which has no tools");
        Check(File.Exists(Path.Combine(N("tree/grid/cells").SrcDir, "Cells.cs")), "that model's code came back in the reply, was written to the code folder, and the version chosen is in the piece's src folder");
        Check(N("tree/grid").State == "chosen", "the system above it was assembled once its part was chosen");
        Check(P("P0002").State == "answered" && P("P0002").Last is { ByMethod: true, Status: "current" }, "P0002: both writers said settled, a third model accepted, nobody was asked");
        Check(P("P0002").Last!.PushedBy("s-small"), "the model that pushed back on P0002 wrote neither brief");
        Check(P("P0001").State == "open" && P("P0001").Route == "ask", "P0001: the writers disagreed on its kind, so it waits for the owner");
        Check(P("P0001").RuleNow == "Walls are thin lines." && T.ReadText(a.Rel("frame.md")).Contains("2. PROPOSED (P0001)"),
            "P0001 is built on at what the framer proposed, and the frame names the point on that statement");
        Check(T.ReadText(Path.Combine(surveyCall, "task.md")).Contains("/method/layout.md : how every state file is laid out"), "a role's task points it at the layout of the state files");
        Check(N("tree/draw").State == "bound" && N("tree/draw").Live().Count == 0, $"draw is bound and not built: it waits on request {missing}");
        Check(T.Get(a.Items("requests", "R").First(r => r.Id == missing).L, "WAITING") == "tree/draw"
              && Requests.WaitingPieces(new[] { "WAITING: draw, `tree/grid/cells`." }).SequenceEqual(new[] { "draw", "grid/cells" })
              && Requests.WaitingPieces(new[] { "WAITING: NONE" }).Count == 0,
            "a piece waits on a request whether the request names it as its path or with tree/ before it, as a model did");
        Check(N("tree/grid").State == "chosen" && T.ReadText(a.Rel("board.md")).Contains("R0001 [open] documents"), "the request about documents holds no piece, and the board lists it for the maintainer");
        string handOver = T.ReadText(a.Rel(Requests.FileName));
        int At(string text) => handOver.IndexOf(text, StringComparison.Ordinal);
        Check(T.Get(docs.L, "RAISED BY") == "cataloger on pack/Draw" && T.Get(docs.L, "PLATFORM AT") == "c1",
            "a request records who raised it, and the commit the platform was at when its lines were read");
        Check(T.ReadText(a.Rel("board.md")).Contains("    - Where: docs/draw.md") && T.ReadText(a.Rel("board.md")).Contains($"`{Requests.FileName}`"),
            "the board gives a request one line with where it applies, and names the file that holds every request in full");
        Check(handOver.Contains("- **R0001.2** docs/draw.md:5 says Line returns its length. Draw/Draw.cs:2 returns nothing.")
              && handOver.Contains("- **R0001.3** Old/Gone.md:1") && handOver.Contains("    - File name: no file of the platform is at `Old/Gone.md`."),
            "requests.md numbers every item and writes a shortened file name in full where one tracked file fits; where none does it says so and changes nothing");
        Check(At("A piece of the application is waiting on these") > 0 && At($"### {missing}:") > At("A piece of the application is waiting on these")
              && At("the source is believed wrong") > At($"### {missing}:") && At("could not be told which is wrong") > At("the source is believed wrong")
              && At("the document is believed wrong") > At("could not be told which is wrong") && At("- **R0001.1** docs/draw.md:3") > At("the document is believed wrong"),
            "requests.md puts first what a piece waits on, then what documents and source disagree on, by which of the two is believed wrong");
        Check(N("tree").State is "bound" or "draft" && N("tree").Live().Count == 0, "the application is not assembled while a system is unbuilt");
        Check(!Lines().Contains("start   repair"), "repair is on hold and was not started");
        Check(T.ReadText(a.Rel("board.md")).Contains("Waiting on Tester (owner)"), "the board lists what waits on the owner");

        // 2. The maintainer merges the request: draw is released, then the application assembles.
        Owner.Decide(a, false, missing, "merged", "Tester");
        await Scheduler.Run(a, 8, null, false, log);
        Check(N("tree/draw").State == "chosen" && N("tree/draw").Versions().Count == 2 && N("tree/draw").Live().Count == 1,
            "draw was built twice by two different models and one was chosen, and the other set aside: " + N("tree/draw").Chosen);
        Check(!T.ReadText(a.Rel(Requests.FileName)).Contains($"### {missing}:") && T.ReadText(a.Rel(Requests.FileName)).Contains("1 more is decided"),
            "a merged request is left out of requests.md, which is written again when a request changes");
        Check(N("tree/draw").Versions().Select(v => T.Get(v.L, "BUILT BY")).Distinct().Count() == 2, "the two versions came from two models");
        Check(N("tree").State == "chosen", "the application is assembled");
        var noted2 = new List<string>();
        bool again2 = Flow.Ready(a, noted2).Any(j => j.Role == "examiner");
        string examined2 = T.Get(N("tree").L, "EXAMINED") ?? "";
        Check(examined2.StartsWith(N("tree").Chosen + " E") && examined2.EndsWith("faults 1") && !again2 && noted2.Any(n => n.Contains("The assembled application was examined")),
            "the assembled application was tried as a whole, the spec says which version was tried and where the evidence is, and it is not tried again");
        var calls2 = a.Calls();
        int Tried2(string system) => calls2.FindIndex(c => c is { Role: "examiner" } && c.Target == system && c.Result.StartsWith("ok"));
        int assembled2 = calls2.FindIndex(c => c is { Role: "builder", Target: "tree" });
        string trial2 = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-examiner-tree-grid-*").OrderBy(d => d).First(), "task.md"));
        Check(Tried2("tree/grid") >= 0 && Tried2("tree/draw") > Tried2("tree/grid") && assembled2 > Tried2("tree/draw") && calls2.Count(c => c.Role == "examiner") == 3
              && (T.Get(N("tree/grid").L, Flow.Tried) ?? "").StartsWith(N("tree/grid").Chosen + " E") && (T.Get(N("tree/grid").L, Flow.Tried) ?? "").EndsWith("faults 0")
              && trial2.Contains("ONE SYSTEM: you are trying grid on its own") && trial2.Contains("tree/grid/spec.md, THE SPEC OF grid")
              && trial2.Contains("the chosen code of the system, of its parts and of the pieces it uses") && trial2.Contains("grid/cells: ") && !trial2.Contains("\ndraw: "),
            "each system was tried on its own, once, before the application was assembled on it, and was given its own spec and the code of its parts");
        var first2 = new Issue(a, "I0001");
        var weighed2 = calls2.Where(c => c.Role == "triage").ToList();
        string weighTask2 = weighed2.Count == 0 ? "" : T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-triage-*").OrderBy(d => d).First(), "task.md"));
        Check(a.Issues().Count == 1 && first2.About == "a maze of one cell gives no picture" && T.Get(first2.L, "FOUND BY") == "examiner on maze" && T.Get(first2.L, "NAMED") == "UNKNOWN"
              && first2.SeenOn == N("tree").Chosen && first2.Evidence == examined2.Split(' ')[1] && calls2.Last(c => c is { Role: "examiner", Target: "tree" }).Result == "ok (1 fault, to be weighed: I0001)",
            "the fault the examiner named became an issue, with what was tried and where the evidence is, and nothing was built again on the examiner's word");
        Check(weighed2.Count == 1 && weighed2[0].Result.StartsWith("ok (1 weighed: 0 to fix now, 1 for later, 0 for the owner, 0 merged or dropped")
              && first2.State == "later" && first2.Weight == "minor" && first2.On.Count == 0 && first2.Rank == 1 && T.Get(first2.L, "BECAUSE") == "a maze of one cell is rare"
              && weighTask2.Contains("--- the issues to weigh ---\nI0001\n    WHAT: a maze of one cell gives no picture\n    FOUND BY: examiner on maze, trying maze/v1\n    IT NAMED: UNKNOWN\n    EVIDENCE: evidence/")
              && weighTask2.Contains("--- the issues already open ---\nNone.") && weighTask2.Contains("grid (has parts): ") && weighTask2.Contains("maze (the application) (has parts)")
              && weighTask2.Contains("STATED is the owner's own words") && weighTask2.Contains("You write no files."),
            "the issue was weighed in one call that was given the frame, the evidence and the pieces; weighed as minor it is kept for later, in the order triage gave");
        var kept2 = Flow.LatestKept(a);
        string board2 = T.ReadText(a.Rel("board.md"));
        Check(kept2 is { } build2 && build2.Version == N("tree").Chosen && build2.Why.Contains("nothing was left to fix") && build2.Why.Contains("1 issue was kept for later")
              && Lines().Contains($"  KEPT    {N("tree").Chosen}: a build to try.") && board2.Contains("## A build to try") && board2.Contains("Open against it: 1 issue kept for later, and 1 held guess.")
              && board2.Contains("- I0001 (minor): a maze of one cell gives no picture. Evidence: `evidence/") && board2.Contains("It names no piece, so no run takes it up.")
              && T.Read(a.Rel("ledger.md")).Count(l => l.Contains("| espalier |") && l.Contains("kept: nothing was left to fix")) == 1,
            "the assembled version was kept once it was examined and nothing was left to fix; the run said so and went on, and the board leads with it and lists the issue kept for later");
        var order2 = a.Calls().Select(c => c.Role).ToList();
        string firstSplit = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-decomposer-tree-s-opus").OrderBy(d => d).First(), "task.md"));
        string firstBuild = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-builder-tree-grid-cells-*").OrderBy(d => d).First(), "task.md"));
        string firstOutfit = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-outfitter-*").OrderBy(d => d).First(), "task.md"));
        Check(order2.Count(r => r == "architect") == 1 && order2.IndexOf("architect") > order2.IndexOf("surveyor") && order2.IndexOf("architect") < order2.IndexOf("outfitter")
              && order2.IndexOf("outfitter") < order2.IndexOf("decomposer") && T.Get(T.Read(a.Rel("architecture.md")), "ARCHITECTURE") == "maze"
              && firstOutfit.Contains("architecture.md, how the application is delivered") && firstOutfit.Contains("survey.md")
              && firstSplit.Contains("architecture.md, the layers") && firstSplit.Contains("are the ones architecture.md gives") && firstBuild.Contains("architecture.md, the layers"),
            "how the application is delivered and what each system offers were set once, after the survey and before the outfit and the breakdown, and the outfitter, the breakdown and the builders were given the architecture");
        string page2 = File.Exists(a.Rel(Architecture.PageName)) ? T.ReadText(a.Rel(Architecture.PageName)) : "";
        var drawn2 = Architecture.Parse(T.Read(a.Rel("architecture.md")));
        Check(page2.Contains("A maze is made as cells") && page2.Split("<svg").Length == 5 && page2.Contains("<h2>Inside: which system uses which</h2>") && page2.Split("<rect class=\"box\"").Length == 3 && page2.Split("<circle").Length == 5 && page2.Contains("<h2>From outside</h2>") && page2.Contains("<td>player</td><td>draw</td><td>a size</td>") && page2.Split("<path d=\"M").Length >= 5 && page2.Contains(">the cells</text>") && page2.Contains(">player</text>")
              && page2.Contains("layer: view") && page2.IndexOf("layer: view") < page2.IndexOf("layer: model") && page2.Contains("<h3>one system</h3>") && page2.Contains("Less to join up.")
              && drawn2.Proposed.Systems.Count == 2 && drawn2.Proposed.Flows.Count == 3 && drawn2.Others.Count == 1 && drawn2.Others[0].Systems.Count == 1,
            "the architecture is also written for a person: in short, a drawing of which system uses which, a diagram with a circle for each system and an arrow for what passes, the highest layer at the top, and the other shape it could take");
        Check(a.Items("flags", "F").Count == 1, "one builder guessed and wrote a flag");

        // 3. The owner answers P0001 differently from what was built on.
        string drawChosen2 = N("tree/draw").Chosen ?? "";
        Owner.Answer(a, P("P0001"), "blocks", "Tester");
        await Scheduler.Run(a, 8, null, false, log);
        var ans = P("P0001").Last!;
        Check(ans.Get("RULE AS READ").Contains("blocks") && ans.Get("ADDED") == "NONE", "the answer was read back as a rule");
        Check(ans.PushedBy("s-small") && ans.PushedBy("s-codex"), "both pushback models judged the owner's answer");
        int Number(string role, string model) => CallNumber(Directory.GetDirectories(a.Rel("calls"), $"*-{role}-P0001-{model}").OrderBy(d => d).Last());
        string pushTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-pushback-P0001-s-codex").OrderBy(d => d).Last(), "task.md"));
        Check(Number("answer-writer", "s-small") < Math.Min(Number("pushback", "s-small"), Number("pushback", "s-codex")) && pushTask.Contains("AS READ BACK TO THE PERSON") && pushTask.Contains("RULE AS READ: Walls are drawn as filled blocks."),
            "the pushback came after the read-back, and was given the answer as read back");
        Check(P("P0001").RuleNow.Contains("blocks"), "the rule in force is now the owner's");
        Check(N("tree/draw").Versions().Count == 4 && (T.Get(T.Read(N("tree/draw").VersionFile(drawChosen2.Split('/')[^1])), "SUPERSEDED") ?? "").StartsWith("P0001 changed")
              && N("tree/draw").Live() is [{ } drawNow] && Node.VersionNumber(drawNow.Name) > 2,
            "draw rests on P0001: the version chosen is superseded, and two new ones were built and compared");
        Check(T.ReadText(N("tree/draw").SpecPath).Contains("blocks"), "draw's spec was written again for the new rule");
        var drawTasks3 = Directory.GetDirectories(a.Rel("calls"), "*-builder-tree-draw-*").OrderBy(d => d).Select(d => T.ReadText(Path.Combine(d, "task.md"))).ToList();
        Check(drawTasks3.Count == 4 && drawTasks3.Take(2).All(t => !t.Contains("REPLACES:")) && drawChosen2.Length > 0
              && drawTasks3.Skip(2).All(t => t.Contains($"REPLACES: {drawChosen2}\n") && t.Contains("SET ASIDE BECAUSE: P0001 changed")
                                             && t.Contains($"CODE: {N("tree/draw").SrcDir.Replace('\\', '/')}\n") && t.Contains($"versions/{drawChosen2.Split('/')[^1]}/version.md"))
              && T.Get(T.Read(N("tree/draw").VersionFile(drawChosen2.Split('/')[^1])), Node.WasChosen) == "yes"
              && N("tree/draw").Versions().Count(v => T.Get(v.L, Node.WasChosen) != null) == 1,
            "a first build is written from the spec; a piece built again is given the version that was chosen before, where its code is and why it was set aside, to mend it");
        Check(N("tree/grid/cells").Versions().Count == 1, "cells does not rest on P0001 and was not rebuilt");
        // A build of the application has been kept, so a run does not assemble it again for draw. Draw's new code is in
        // its chosen folder, and the board says how to publish.
        var notes3 = new List<string>();
        Flow.Ready(a, notes3);
        Check(N("tree").State == "chosen" && N("tree").Versions().Count == 1 && T.Get(N("tree/draw").L, Node.InSrc) == N("tree/draw").Chosen
              && File.Exists(Path.Combine(N("tree/draw").SrcDir, "Piece.cs")) && N("tree/draw").Versions().All(v => !Directory.Exists(N("tree/draw").CodeDir(v.Name)))
              && notes3.Any(x => x.Contains("been chosen since") && x.Contains("espalier run --publish")),
            "once a build has been kept, a run does not assemble the application again for a piece built again: the piece's src folder holds its new code, the folders its versions were built in are gone, and the board says how to publish");
        await Scheduler.Run(a, 8, null, false, log, publish: true);
        var root3 = T.Read(N("tree").VersionFile("v2"));
        string rootTask3 = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-builder-tree-s-*").OrderBy(d => d).Last(), "task.md"));
        Check(N("tree").State == "chosen" && N("tree").Versions().Count == 2 && T.Get(root3, Node.RefersTo) == "src" && T.Get(root3, "CODE") == N("tree").SrcDir
              && T.All(root3, Node.MadeOf).Contains(N("tree/draw").Chosen!) && !Directory.Exists(N("tree").CodeDir("v2"))
              && rootTask3.Contains("Change it here, in place") && rootTask3.Contains($"CODE: {N("tree/draw").SrcDir.Replace('\\', '/')}")
              && (T.Get(T.Read(N("tree").VersionFile("v1")), "SUPERSEDED") ?? "").StartsWith("published again"),
            "published, the application was assembled again in place, on the src folder of each piece, and its record says which version of each was there");
        var clashes = a.Points().Where(p => p.RaisedByRole == "collision").ToList();
        var clash = clashes.FirstOrDefault() ?? P("none");
        Check(clashes.Count == 1 && clash.Touches.SequenceEqual(new[] { "P0001", "P0002" }) && clash.About.StartsWith("How big is a block") && clash.Text().Contains("(b) Draw one block.")
              && T.Get(clash.L, "FOUND BY") == "s-opus, s-codex" && T.All(P("P0001").L, "COLLISION").Count == 0,
            "the collision became one question of its own, with its case and choices, though both models reported it");
        // One check ran on the first rules, in step 1, and one on this batch: two models each time.
        var batch = Directory.GetDirectories(a.Rel("calls"), "*-collision-*").OrderBy(d => d).ToList();
        Check(batch.Count == 4 && !T.ReadText(Path.Combine(batch[2], "task.md")).Contains(clash.Id) && T.ReadText(Path.Combine(batch[3], "task.md")).Contains($"{clash.Id} (between P0001, P0002)")
              && T.Get(T.Read(Path.Combine(batch[2], "call.md")), "VARIANT") == T.Get(T.Read(Path.Combine(batch[3], "call.md")), "VARIANT"),
            "the collision models ran one after the other, once for the batch, and the second was shown what the first had raised");
        Check(P("P0002").State == "answered" && clash.State == "open" && clash.Route == "ask" && T.ReadText(a.Rel("board.md")).Contains("It arises between your answers to P0001, P0002"),
            "the answers it arises between stayed as they were, and the new question waits for the owner");
        // A different question between the same two answers is a question of its own, and keeps its case and choices.
        string another = Roles.Apply(a, new Job("collision", "app", "s-codex", "extra"), "COLLISION: P0001, P0002\nQUESTION: What color is a block in an empty maze?\nCASE: Nothing says.\nCHOICES:\n(a) Black.\n(b) None.\n", a.NewCallDir("collision", "app", "s-codex"));
        var other = a.Points().Where(p => p.RaisedByRole == "collision" && p.Id != clash.Id).ToList();
        Check(another == "ok (1 question raised)" && other.Count == 1 && other[0].Touches.SequenceEqual(clash.Touches) && other[0].Text().Contains("(b) None.") && T.All(P(clash.Id).L, "ALSO").Count == 0,
            "a second, different question between the same answers became a question of its own");
        foreach (var extra in other) Directory.Delete(extra.Dir, true);
        File.Delete(a.Rel("points/collisions/extra-s-codex.md"));
        Check(ans.Status == "read back", "the owner's answer is built on, and still waits to be confirmed");
        Check(a.Calls().Count(c => c.Role == "framer") == 2 && a.Calls().Last(c => c.Role == "framer").Variant == "revise"
              && T.ReadText(a.Rel("frame.md")).Contains("2. ANSWERED (P0001): Walls are drawn as filled blocks.") && a.FrameStale().Count == 0,
            "the answer was to a point raised on the frame, so the frame was written again, once, with the answer in it");

        // 4. The owner confirms.
        Owner.Confirm(a, P("P0001"), "Tester");
        Check(P("P0001").State == "answered" && P("P0001").Last!.Status == "current", "confirming makes it the current answer");
        var again = new List<string>();
        Flow.Tidy(a);
        Check(Flow.Ready(a, again).Count == 0, "nothing is ready: the run is idle, not looping");
        string quiet4 = Owner.Onward(a);
        Check(T.Read(a.Rel("ledger.md")).Count(l => l.Contains("| owner |")) == 2, "the owner's two actions are in the ledger");

        // 5. What a piece offers changes: the piece that uses it is written again, and only that one.
        var cells = N("tree/grid/cells");
        string cellsChosen5 = cells.Chosen ?? "";
        cells.Supersede("marked stale by hand");
        cells.Set("STATE", "stale");
        await Scheduler.Run(a, 8, null, false, log);
        Check(N("tree/grid/cells").State == "chosen" && T.Get(N("tree/grid/cells").L, "OFFERS")!.Contains("neighbors"), "cells was written again with a wider offer, rebuilt and chosen");
        var cellsTasks5 = Directory.GetDirectories(a.Rel("calls"), "*-builder-tree-grid-cells-*").Where(d => !d.EndsWith("-s-small")).OrderBy(d => d)
            .Select(d => T.ReadText(Path.Combine(d, "task.md"))).ToList();
        string mend5 = cellsTasks5.LastOrDefault(t => t.Contains("REPLACES:")) ?? "";
        string fresh5 = cellsTasks5.LastOrDefault(t => t.Contains("VERSION: grid/cells/v")) ?? "";
        Check(cellsChosen5.Contains("/alt-") && mend5.Contains($"REPLACES: {cellsChosen5}\n") && mend5.Contains("SET ASIDE BECAUSE:") && mend5.Contains("Start from that code")
              && mend5.Contains($"CODE: {N("tree/grid/cells").SrcDir.Replace('\\', '/')}\n") && !mend5.Contains($"--- the code of {cellsChosen5}") && fresh5.Length > 0 && !fresh5.Contains("REPLACES:"),
            "a spec whose version is in the piece's src folder is mended from it, and a model with tools is given where that code is, not the code; a spec whose version lost is written afresh, since its code is gone");
        Check(N("tree/grid/cells/alt-2").Versions().Count == 2 && N("tree/grid/cells").Chosen!.EndsWith("v2"), "the different spec for cells was written again and rebuilt too, and a new version was chosen: " + N("tree/grid/cells").Chosen);
        Check(T.Get(N("tree/grid").L, "REVISED") == "1", "grid uses cells, so it was written again once");
        Check(N("tree/grid").State == "chosen" && N("tree/grid").Versions().Count == 2, "grid was assembled again");
        Check(T.Get(N("tree/draw").L, "REVISED") == "1" && N("tree/draw").Versions().Count == 4 && N("tree/draw").State == "chosen" && N("tree/draw").Live().Count == 1
              && T.Get(N("tree/grid").L, Node.InSrc) == N("tree/grid").Chosen && a.Issues().All(i => !i.On.Contains("draw")),
            "draw uses grid, whose offer did not change: draw's spec was left alone, and its code was not built again, since it refers to grid's src folder, which holds the grid built again; " +
            "its builder said a piece that uses it sees nothing different, so no issue was raised on draw");
        Check(N("tree").State == "chosen" && N("tree").Versions().Count == 2, "the application was not assembled again: it waits to be published");
        Flow.Tidy(a);
        Check(Flow.Ready(a, new List<string>()).Count == 0, "nothing is ready after that either");

        // 5b. What a piece offers changes again, in a way the piece that uses it does not depend on. That spec is read
        // again, shown what changed, and left standing: it is not written again, and nothing that uses it is touched.
        int gridRewritings = a.Calls().Count(c => c.Role == "decomposer" && c.Target == "tree/grid");
        int gridBuilds = N("tree/grid").Versions().Count, drawBuilds = N("tree/draw").Versions().Count;
        int gridBindings = a.Calls().Count(c => c.Role == "binder" && c.Target == "tree/grid");
        int gridTrials = a.Calls().Count(c => c.Role == "examiner" && c.Target == "tree/grid");
        cells = N("tree/grid/cells");
        cells.Supersede("marked stale by hand");
        T.Set(cells.L, "STALE BECAUSE", "marked by hand: row order");
        cells.Set("STATE", "stale");
        bool beforeKept = T.Get(N("tree/grid/cells").L, "STATE BEFORE") == "chosen";
        await Scheduler.Run(a, 8, null, false, log);
        var gridCalls = Directory.GetDirectories(a.Rel("calls"), "*-decomposer-tree-grid-s-*").OrderBy(d => d).ToList();
        string gridTask = T.ReadText(Path.Combine(gridCalls[^1], "task.md"));
        var gridRead = a.Calls().Last(c => c.Role == "decomposer" && c.Target == "tree/grid");
        Check(beforeKept && T.Get(N("tree/grid/cells").L, "OFFERS")!.EndsWith("in row order") && T.Get(N("tree/grid/cells").L, "REVISED") == "2",
            "what a spec was before it went stale is kept, and Espalier counts its rewritings although the role's own text has no such line");
        Check(gridTask.Contains("WAS: each cell's walls, and which cells are its neighbors\nNOW: each cell's walls, and which cells are its neighbors, in row order"),
            "a spec that is stale because a piece it uses offers something different is shown what that piece offered before and what it offers now");
        Check(gridRead.Result.StartsWith("ok (left standing: grid takes only the cells") && a.Calls().Count(c => c.Role == "decomposer" && c.Target == "tree/grid") == gridRewritings + 1
              && T.Get(N("tree/grid").L, "REVISED") == "1" && T.Get(N("tree/grid").L, "STALE BECAUSE") == null && T.Get(N("tree/grid").L, "STATE BEFORE") == null
              && T.Get(N("tree/grid").L, "OFFERS") == "The cells, and which walls each has.",
            "the decomposer answered that the spec stands: it was not written again, and that is not counted as a rewriting");
        Check(N("tree/grid").State == "chosen" && N("tree/grid").Versions().Count == gridBuilds + 1 && a.Calls().Count(c => c.Role == "binder" && c.Target == "tree/grid") == gridBindings
              && N("tree/draw").Versions().Count == drawBuilds && T.Get(N("tree/draw").L, "REVISED") == "1" && N("tree").State == "chosen"
              && T.Get(N("tree/grid").L, Node.InSrc) == N("tree/grid").Chosen && a.Calls().Count(c => c.Role == "examiner" && c.Target == "tree/grid") == gridTrials + 1
              && T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-builder-tree-grid-s-*").OrderBy(d => d).Last(), "task.md")).Contains("Change it here, in place"),
            "a spec left standing is not bound again; it is built again in place, since its versions were set aside when what cells offers changed, and the system is tried again. " +
            "Draw, which uses it, is not built again: it refers to grid's src folder");
        Flow.Tidy(a);
        Check(Flow.Ready(a, new List<string>()).Count == 0, "nothing is ready after a spec was left standing");

        // 6. The platform moves on. One file of Draw changed, and one that was left out.
        commit = "c2";
        changedFiles = new List<string> { "Draw/Draw.cs", "tests/T.cs" };
        int before6 = a.Calls().Count;
        await Scheduler.Run(a, 8, null, false, log);
        var ran6 = a.Calls().Skip(before6).ToList();
        Check(Catalogings().Count == 5 && ran6.Count(c => c.Role == "cataloger") == 1 && ran6.Any(c => c is { Role: "cataloger", Target: "pack/Draw", Variant: "refresh" })
              && ran6.Count(c => c.Role == "follow-up") == 1 && ran6.Last() is { Role: "follow-up", Target: "R0001" } && ran6.Last().Result.StartsWith("ok (0 of") && ran6.Count == 2,
            "the platform moved: the one part whose file changed was read again, then the open request that names the file was looked at again, and nothing else ran");
        Check(Part("Grid").ReadAt == "c2" && a.Pack().PartsAt == "c2" && Part("Draw").ReadAt == "c2", "the part that did not change, and the list of parts, moved to the new commit with no call");
        Check(Index("Draw").Count == 2 && Index("Draw")[0].Contains("of a given width") && Index("Draw")[1].Contains("Lib.Draw.Path"),
            "Draw's section was written again in full, and it kept the line a survey had added");

        // 7. A file appears that belongs to no part: the list of parts is made again, and the new part is read.
        //    The new list also says that Samples is examples, where the first list had it as a library.
        string asLibrary = string.Join(" ", Index("Samples"));
        T.WriteText(Path.Combine(platform, "Sound", "Sound.cs"), "// the platform\n");
        platformFiles.Add("Sound/Sound.cs");
        commit = "c3";
        changedFiles = new List<string> { "Sound/Sound.cs" };
        await Scheduler.Run(a, 8, null, false, log);
        Check(a.Pack().Parts.Count == 4 && Part("Sound").ReadAt == "c3" && Index("Sound").Count == 1 && Catalogings().Count == 8,
            "a file outside every part had the list of parts made again, and the new part was read");
        Check(Part("Draw").ReadAt == "c3" && Index("Draw").Count == 2 && a.Calls().Count(c => c.Target == "pack/Draw") == 2 && a.Calls().Count(c => c.Target == "pack/Grid") == 1,
            "the parts that were already read kept their sections and were not read again");
        string samples = T.ReadText(Path.Combine(a.PackDir, "purpose-index.md"));
        Check(asLibrary.Contains("Demo.Main") && Part("Samples").Examples && Part("Samples").ReadAt == "c3" && Index("Samples").Count == 1 && Index("Samples")[0].Contains("See how")
              && !samples.Contains("Demo.Main") && samples.Contains("## Samples (examples to read, not members to call: samples)"),
            "a part the new list calls examples lost its library section, was read again as examples, and its heading says it cannot be called");

        // 7b. Points made by hand, to try the rest without depending on the order the scheduler works in.
        T.Write(a.Rel("points/P0009/point.md"), new[]
        {
            "POINT: P0009", "ABOUT: How thick is a wall?", "FOR: owner", "INTERRUPT: no", "PROPOSED: One unit.", "RAISED BY: framer on app", "RULE NOW: One unit.", "STATE: open",
            "", "(a) One unit, which the frame builds on.", "(b) Two units.",
        });
        var early = new List<string>();
        string boardNow = Board.Write(a, Flow.Ready(a, early), Array.Empty<Job>(), early);
        Check(boardNow.Contains("Asked of Tester (owner), with fuller briefs still to come") && boardNow.Contains("(b) Two units.") && boardNow.Contains("espalier answer P0009"),
            "the board puts a framer's question, with its choices, before any brief is written");

        // The answering page: the same question as boxes to tick, and an answer sent to it over a socket.
        string page = Ask.Page(a, "tok", true, "P0009");
        Check(page.Contains("<h1><span class=\"id\">P0009</span>") && page.Contains("name=\"choice\" value=\"b\"") && page.Contains("Built on until you answer:</b> One unit.")
              && page.Contains($"<a href=\"/{clash.Id}\">") && page.Contains("<a href=\"/P0009\" class=\"cur\">") && !page.Contains($"<h1><span class=\"id\">{clash.Id}</span>"),
            "the answering page shows one question, with a box to tick for every choice, and lists the others beside it");
        using var closePage = new CancellationTokenSource();
        string? url = null;
        var serving = Ask.Run(a, false, null, 0, false, closePage.Token, u => url = u, TextWriter.Null);
        for (int i = 0; i < 200 && url == null; i++) await Task.Delay(25);
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        var front = await http.GetAsync(url);
        string served = await http.GetStringAsync(url + "P0009");
        string token = Regex.Match(served, "name=\"token\" value=\"([0-9a-f]+)\"").Groups[1].Value;
        var sent = await http.PostAsync(url + "answer", new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("token", token), new("id", "P0009"), new("choice", "b"), new("text", "unsure, really & truly"),
        }));
        var refused = await http.PostAsync(url + "answer", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("token", "stale"), new("id", "P0009"), new("text", "no") }));
        closePage.Cancel();
        await serving;
        Check((int)front.StatusCode == 303 && Regex.IsMatch(front.Headers.Location?.ToString() ?? "", @"^/[PF]\d+$"), "the page's front address leads to the first point that waits on the person");
        Check((int)sent.StatusCode == 303 && Regex.IsMatch(sent.Headers.Location?.ToString() ?? "", @"^/[PF]\d+\?done=P0009\.answered$") && !sent.Headers.Location!.ToString().StartsWith("/P0009?")
              && P("P0009").Answers.Count == 1 && P("P0009").Last!.Get("AS TYPED") == "b. unsure, really & truly",
            "an answer sent from the page over a socket was recorded as ticked and typed, and the page went on to the next point");
        Check((int)refused.StatusCode == 200 && (await refused.Content.ReadAsStringAsync()).Contains("out of date") && P("P0009").Answers.Count == 1, "a page that is out of date records nothing");

        // The owner left the choice open: what was proposed stands, and nobody is asked again.
        await Scheduler.Run(a, 8, new HashSet<string> { "answer-writer", "pushback" }, false, log);
        Check(P("P0009").State == "answered" && P("P0009").Last is { Deferred: true, Status: "current" } && P("P0009").RuleNow == "One unit."
              && a.Calls().All(c => !(c.Role == "pushback" && c.Target == "P0009")) && a.FrameStale().Count == 0,
            "an answer that leaves the choice open keeps what was proposed, with no pushback and nothing built again");

        // A rule settled without the owner that differs from what the framer proposed.
        T.Write(a.Rel("points/P0010/point.md"), new[] { "POINT: P0010", "ABOUT: How tall is a wall?", "FOR: owner", "INTERRUPT: no", "PROPOSED: One unit.", "RAISED BY: framer on app", "RULE NOW: One unit.", "STATE: open" });
        var tenth = P("P0010");
        var settled = tenth.NewAnswer("method (s-opus, s-codex)", "Two units.", "proposed");
        settled.Put("RULE AS READ", "Two units.");
        tenth.SaveAnswers();
        tenth.Set("ROUTE", "settle");
        string accept = Roles.Apply(a, new Job("pushback", "P0010", "s-small", "a1"), "RULE AS READ: Two units.\nVERDICT: ACCEPT\nCHANGES: A wall is drawn twice as thick as before.\nFOLLOW-UP: NONE\n", a.NewCallDir("pushback", "P0010", "s-small"));
        Check(accept == "ok" && P("P0010").RuleNow == "Two units." && P("P0010").State == "answered" && a.FrameStale().Any(l => l.StartsWith("P0010")),
            "a rule settled without the owner replaced the framer's proposal, and the frame is to be written again for it");
        File.Delete(a.Rel("frame-stale.md"));
        // A change a model names is shown whatever its verdict. In the two-day build 11 of the 70 pushbacks that accepted an answer named one, and none of those was shown.
        var noted = new Answer { L = { "ANSWER 1", "AS TYPED: grey", "PUSHBACK: s-small ACCEPT | changes: The floor can no longer be told from the walls.", "PUSHBACK: s-codex NOTICE | changes: Doors stay black.", "PUSHBACK: s-opus ACCEPT", "PUSHBACK: s-far CLARIFY | changes: Windows turn grey.", "STATUS: new" } };
        Check(P("P0010").Last!.Pushbacks.SequenceEqual(new[] { "s-small ACCEPT | changes: A wall is drawn twice as thick as before." })
              && Board.Notes(P("P0010").Last!).Changes.SequenceEqual(new[] { ("s-small", "A wall is drawn twice as thick as before.") })
              && string.Join("|", Board.Pushes(noted)) == "s-small notes what changes: The floor can no longer be told from the walls.|s-codex notes what changes: Doors stay black.|s-far notes what changes: Windows turn grey.|Accepted as read by s-small, s-opus"
              && Board.Notes(noted).Changes.Select(c => c.Model).SequenceEqual(new[] { "s-small", "s-codex", "s-far" }) && Board.Notes(noted).Accepted.SequenceEqual(new[] { "s-small", "s-opus" }),
            "a change a pushback model names is shown whatever its verdict: one that accepts the answer and names a change has still named it");

        // A question from a pushback model is shown beside the read-back and holds nothing back. An objection sends the answer back.
        foreach (var (id, verdict) in new[] { ("P0011", "CLARIFY"), ("P0012", "OBJECT") })
        {
            T.Write(a.Rel($"points/{id}/point.md"), new[] { $"POINT: {id}", "ABOUT: What color is a wall?", "FOR: owner", "INTERRUPT: no", "RAISED BY: framer on app", "RULE NOW: Black.", "ROUTE: ask", "STATE: open" });
            T.Write(a.Rel($"points/{id}/answers.md"), new[]
            {
                "ANSWER 1", "BY: Tester    ON: 2026-12-13", "AS TYPED: grey", "RULE AS READ: Walls are grey.", "ADDED: NONE",
                $"PUSHBACK: s-small ACCEPT", $"PUSHBACK: s-codex {verdict} | follow-up: Which grey, for example the grey of the floor? | choices: (a) The floor's grey. (b) A lighter grey.", "STATUS: new",
            });
        }
        Flow.Tidy(a);
        Check(P("P0011").Last!.Status == "read back" && P("P0011").RuleNow == "Walls are grey." && P("P0012").Last!.Status == "sent back" && P("P0012").RuleNow == "Black.",
            "a question from a pushback model does not hold an answer back, and an objection does");
        Check(string.Join("|", Board.Pushes(P("P0011").Last!)) == "s-codex asks: Which grey, for example the grey of the floor?|Accepted as read by s-small", "the board gives the question a model asked, and who accepted the answer");

        // What a model asks about an answer is what its page leads with: its choices as boxes to tick, and one box to type in.
        T.WriteText(Path.Combine(P("P0012").Dir, "pushback-a1-s-codex.md"), "Grey was never offered, and the floor is grey too.\n\nRULE AS READ: Walls are grey.\nVERDICT: OBJECT\n");
        string asked = Ask.Page(a, "tok", true, "P0011"), objected = Ask.Page(a, "tok", true, "P0012");
        Check(Board.Stage(P("P0011")) == "asked" && asked.Contains("<h2>Asked about your answer</h2>") && asked.Contains("name=\"pick-s-codex\" value=\"(a) The floor&#39;s grey.\"") && asked.Contains("Which grey, for example the grey of the floor?")
              && asked.Contains("it is right as read") && !Regex.IsMatch(asked, @"<textarea[^>]*>[^<]") && Regex.Matches(asked, "name=\"more\"").Count == 1 && !asked.Contains("name=\"reply-")
              && asked.IndexOf("Asked about your answer") < asked.IndexOf("The question, as it was asked"),
            "a point's page leads with what a model asked, with its choices as boxes to tick and one box to type in, and nothing is filled in beforehand");
        Check(Board.Stage(P("P0012")) == "asked" && objected.Contains("s-codex objects") && objected.Contains("Grey was never offered") && !objected.Contains("it is right as read") && objected.Contains("It is not built on yet.")
              && objected.Contains("name=\"pick-s-codex\" value=\"The objection is right.\""),
            "an objection to the answer is shown with its reasons and a box to tick to agree with it, and cannot be confirmed past");
        var replied = Ask.Respond(a, "POST", "/reply", "token=tok&id=P0011&n=1&pick-s-codex=%28a%29+The+floor%27s+grey.&more=", "tok", true);
        var eleventh = P("P0011").Last!;
        Check(replied.Status.StartsWith("303") && replied.Location == "/P0012?done=P0011.replied" && eleventh.N == 2 && eleventh.Status == "new" && eleventh.Get("AS TYPED") == "grey"
              && eleventh.Replies.SequenceEqual(new[] { ("s-codex asked: Which grey, for example the grey of the floor?", "(a) The floor's grey.") }),
            "a tick is recorded as a reply in the words of the choice: a new answer, as it was typed, with the question and the reply under it");
        Check(Ask.Respond(a, "POST", "/reply", "token=tok&id=P0012&n=1&more=", "tok", true).Content.Contains("tick something, strike something, or write in the box") && P("P0012").Answers.Count == 1
              && Ask.Respond(a, "POST", "/reply", "token=tok&id=P0011&n=1&more=late", "tok", true).Content.Contains("a newer answer was recorded") && P("P0011").Answers.Count == 2,
            "an empty reply records nothing, and neither does a reply to an answer that has since been replaced");
        // What the read-back added is struck part by part, with a button that is not a choice.
        var twelfth = P("P0012");
        twelfth.Last!.Put("ADDED", "You may strike these. (1) Doors are grey too. (2) Grey means the floor's grey.");
        twelfth.SaveAnswers();
        string parts = Ask.Page(a, "tok", true, "P0012");
        var struck = Ask.Respond(a, "POST", "/reply", "token=tok&id=P0012&n=1&strike=%281%29&more=", "tok", true);
        Check(parts.Contains("name=\"strike\" value=\"(1)\"") && parts.Contains("name=\"strike\" value=\"(2)\"") && parts.Contains("class=\"strikebtn\"") && parts.Contains("<p class=\"q\">You may strike these.</p>") && struck.Status.StartsWith("303")
              && P("P0012").Last is { N: 2 } second && second.Replies.Count == 1 && second.Replies[0].To.StartsWith("the read-back added: You may strike these.") && second.Replies[0].Text == "Strike (1).",
            "where the read-back numbers what it added, each part has a button to strike it, and a strike is recorded as a reply in words");
        var undo = P("P0012");
        undo.Answers.RemoveAt(1);
        undo.Last!.Put("ADDED", "NONE");
        undo.SaveAnswers();

        // The owner agrees with the objection by ticking. That is their one reply: what a model objects to after it is a doubt.
        Ask.Respond(a, "POST", "/reply", "token=tok&id=P0012&n=1&pick-s-codex=The+objection+is+right.&more=", "tok", true);
        // A model objected to the read-back, not to the answer. That is between the models.
        T.Write(a.Rel("points/P0013/point.md"), new[] { "POINT: P0013", "ABOUT: What color is a door?", "FOR: owner", "INTERRUPT: no", "RAISED BY: framer on app", "RULE NOW: Black.", "ROUTE: ask", "STATE: open" });
        T.Write(a.Rel("points/P0013/answers.md"), new[]
        {
            "ANSWER 1", "BY: Tester    ON: 2026-12-14", "AS TYPED: grey", "RULE AS READ: Doors are grey, and so are windows.", "ADDED: Windows are grey too.",
            "PUSHBACK: s-small ACCEPT", "PUSHBACK: s-codex OBJECT | objects to: read-back | changes: windows turn grey", "STATUS: new",
        });
        T.WriteText(Path.Combine(P("P0013").Dir, "pushback-a1-s-codex.md"), "Windows were never mentioned.\n\nRULE AS READ: Doors are grey, and so are windows.\nVERDICT: OBJECT\nOBJECTS TO: READ-BACK\n");
        Flow.Tidy(a);
        var reread = new List<string>();
        Check(P("P0013").Last!.Status == "new" && Board.Stage(P("P0013")) == "reading" && Flow.Ready(a, reread).Any(j => j is { Role: "answer-writer", Target: "P0013", Variant: "a1r" }),
            "an objection to the read-back does not go to the owner: the answer writer is to write the read-back again");

        await Scheduler.Run(a, 8, new HashSet<string> { "answer-writer", "pushback" }, false, log);
        string readTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-answer-writer-P0011-*").OrderBy(d => d).Last(), "task.md"));
        Check(readTask.Contains("Put to the person (s-codex asked: Which grey, for example the grey of the floor?)") && readTask.Contains("The person replied: (a) The floor's grey.")
              && P("P0011").Last is { N: 2, Status: "read back" } && P("P0011").RuleNow == "Walls are the grey of the floor." && P("P0011").Answers[0].Status == "superseded by 2" && Board.Stage(P("P0011")) == "confirm",
            "the reply is read back as part of the answer, and with nothing more asked the point waits only to be confirmed");
        string againTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-answer-writer-P0013-*").OrderBy(d => d).Last(), "task.md"));
        var thirteenth = P("P0013");
        Check(againTask.Contains("YOUR READ-BACK OF IT, WHICH WAS OBJECTED TO") && againTask.Contains("Windows were never mentioned.") && thirteenth.Last is { Reread: true, Status: "read back" }
              && thirteenth.RuleNow == "Doors are grey." && T.All(thirteenth.Last.L, "EARLIER PUSHBACK").Count == 1 && File.Exists(Path.Combine(thirteenth.Dir, "pushback-a1-s-codex-first.md"))
              && a.Calls().Count(c => c.Role == "answer-writer" && c.Target == "P0013") == 1 && a.Calls().Count(c => c.Role == "pushback" && c.Target == "P0013") == 1,
            "the read-back was written again with the objection in hand, once, and only the model that objected judged it again");
        var still = Board.Doubts(thirteenth, thirteenth.Last!);
        Check(still.Count == 1 && still[0].Text == "It still says more than the answer." && Board.Stage(thirteenth) == "confirm" && Ask.Page(a, "tok", true, "P0013").Contains("What the models still doubt"),
            "what that model still objects to in the second read-back is listed as a doubt, and nobody is asked");
        var afterReply = P("P0012");
        Check(afterReply.Last is { N: 2, Replied: true, Status: "read back" } && afterReply.Last.Objections.Any(o => !o.ReadBack) && Board.Stage(afterReply) == "confirm"
              && Board.Doubts(afterReply, afterReply.Last).Any(d => d.Text == "It is still not a color that was offered.") && Board.Asks(afterReply, afterReply.Last).Count == 0,
            "the owner is asked once: an objection to an answer they have replied about is a doubt, and the answer is built on");
        File.Delete(a.Rel("frame-stale.md"));

        // A collision that is a detail is decided at the choice its finder takes, and is not asked.
        string minor = Roles.Apply(a, new Job("collision", "app", "s-codex", "minor"),
            "COLLISION: P0001, P0002\nLEVEL: detail\nQUESTION: Which corner of a block is drawn first?\nCASE: Two blocks meet.\nCHOICES:\n(a) The top left.\n(b) The bottom left,\n    as the platform does.\nTAKE: (b)\n", a.NewCallDir("collision", "app", "s-codex"));
        var corner = a.Points().Last();
        Check(minor == "ok (1 question raised, 1 of them decided as details)" && corner.Decided && corner.RuleNow == "The bottom left, as the platform does." && Board.Stage(corner) == "decided"
              && !Flow.Ready(a, new List<string>()).Any(j => j.Target == corner.Id) && Ask.Page(a, "tok", true, corner.Id).Contains("It was decided for you and not asked"),
            "a collision marked as a detail is decided at the choice its finder took, listed for the owner, and no brief is written for it");
        Directory.Delete(corner.Dir, true);
        File.Delete(a.Rel("points/collisions/minor-s-codex.md"));

        // The owner says something about the whole application: once in an answer to a point, once in the box for it.
        T.Write(a.Rel("points/P0014/point.md"), new[] { "POINT: P0014", "ABOUT: What sound does a wall make?", "FOR: owner", "INTERRUPT: no", "PROPOSED: A click.", "RAISED BY: framer on app", "RULE NOW: A click.", "ROUTE: ask", "STATE: open" });
        Owner.Answer(a, P("P0014"), "This is too detailed. I only want the picture.", "Tester");
        await Scheduler.Run(a, 8, new HashSet<string> { "answer-writer", "pushback" }, false, log);
        string described = T.ReadText(a.Rel("description.md"));
        Check(P("P0014").Last is { Deferred: true } beyond && beyond.Get("BEYOND") == "I only want the picture." && described.Contains("Said later by Tester about the whole application") && described.Contains("in answer to P0014")
              && described.TrimEnd().EndsWith("I only want the picture.") && a.FrameStale().Count(l => l.StartsWith(Owner.Said)) == 1,
            "what an answer says about the whole application is not made a rule of the point: it goes into the description, and the frame is to be written again");
        var saidOnPage = Ask.Respond(a, "POST", "/say", "token=tok&id=P0011&whole=No+sound+at+all.", "tok", true);
        Check(saidOnPage.Location == "/?done=APP.said" && T.ReadText(a.Rel("description.md")).TrimEnd().EndsWith("No sound at all.") && a.FrameStale().Count(l => l.StartsWith(Owner.Said)) == 2
              && Owner.Say(a, "no sound at all", "Tester").Contains("already") && Ask.Page(a, "tok", true, "P0011").Contains("action=\"/say\""),
            "the page has a box for saying something about the whole application, and the same words are not recorded twice");
        // While the frame is written again for it, the page says so and asks for nothing.
        var waitingPage = Ask.Respond(a, "GET", "/?done=APP.said", "", "tok", true);
        string heldPage = Ask.Page(a, "tok", true, "P0011");
        Check(waitingPage.Location == null && waitingPage.Content.Contains("The questions are being rethought. You do not need to answer anything now.")
              && waitingPage.Content.Contains("Nothing is needed from you right now") && waitingPage.Content.Contains("It is about to start.") && waitingPage.Content.Contains("<body data-hold=\"1\"")
              && heldPage.Contains("<nav class=\"held\" id=\"points\">") && heldPage.Contains("<li class=\"onhold\"><a href=\"/P0011\"") && heldPage.Contains("<details class=\"onhold\"><summary>Show it anyway</summary>")
              && heldPage.IndexOf("<details class=\"onhold\">") < heldPage.IndexOf("<form method=\"post\" action=\"/confirm\""),
            "while the questions are rethought the front address leads to no question, and a question that waits is dimmed in the list and folded away on its page");
        string earlier = a.NewCallDir("framer", "app", "s-opus");
        T.Write(Path.Combine(earlier, "call.md"), new[] { "ROLE: framer", "TARGET: app", "MODEL: s-opus", "VARIANT: revise", $"STARTED: {T.Now()}", "RESULT: ok (0 points raised)", "SECONDS: 481" });
        string busy = a.NewCallDir("framer", "app", "s-opus");
        T.Write(Path.Combine(busy, "call.md"), new[] { "ROLE: framer", "TARGET: app", "MODEL: s-opus", "VARIANT: revise", $"STARTED: {T.Now()}", "RESULT: running" });
        string runningPage = Ask.Page(a, "tok", true);
        var staleWas = T.Read(a.Rel("frame-stale.md"));
        File.Delete(a.Rel("frame-stale.md"));
        string stripPage = Ask.Page(a, "tok", true, "P0011");
        Directory.Delete(busy, true);
        Directory.Delete(earlier, true);
        T.Write(a.Rel("frame-stale.md"), staleWas);
        Check(Regex.IsMatch(runningPage, @"It has been running for <span data-since=""[^""]+"">\d+ s</span>\. The last time it took about 8 minutes\.")
              && stripPage.Contains("<b>Working now:</b> writing the frame again, <span data-since=") && !stripPage.Contains("class=\"onhold\"") && !stripPage.Contains("data-hold"),
            "the page says how long the rethinking has been running and how long it took the last time, and any other call that is running is named in a strip under the header");
        await Scheduler.Run(a, 8, new HashSet<string> { "framer" }, false, log);
        var pivot = a.Points().FirstOrDefault(p => p.ReadsBack) ?? P("none");
        var margin = a.Points().FirstOrDefault(p => p.About == "How wide is the margin?") ?? P("none");
        string pivotTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-framer-*").OrderBy(d => d).Last(), "task.md"));
        Check(pivotTask.Contains("THE OWNER HAS SAID THIS ABOUT THE WHOLE APPLICATION") && pivotTask.Contains("I only want the picture.") && pivotTask.Contains("No sound at all.") && a.FrameStale().Count == 0,
            "the framer is given what the owner said, and writes the frame again from the description");
        Check(P("P0014").Dropped && T.Get(P("P0014").L, "DROPPED")!.StartsWith("sound is no longer wanted") && Board.Stage(P("P0014")) == "dropped" && !a.RulesText().Contains("P0014")
              && !P("P0001").Dropped && a.Calls().Last(c => c.Role == "framer").Result.Contains("1 dropped"),
            "a question that no longer arises was dropped, nothing is built on it, and a point the framer named that does not exist changed nothing");
        string asidePage = Ask.Page(a, "tok", true, "P0009");
        Check(P("P0009").Aside && Board.Stage(P("P0009")) == "aside" && P("P0010").Aside && !P("P0002").Dropped && !P("P0011").Dropped && !P("P0001").Dropped && !P("P0014").Aside
              && !a.RulesText().Contains("P0009") && a.Calls().Last(c => c.Role == "framer").Result.Contains("1 dropped, 2 set aside")
              && pivot.Text().Contains("2 earlier answers and questions were set aside, because what you now want does not rest on them. They are kept, they are no longer rules, and any of them can be brought back from the list of what was set aside:")
              && pivot.Text().Contains("- P0009: How thick is a wall? You had answered: b. unsure, really & truly") && pivot.Text().Contains("- P0010: How tall is a wall?")
              && pivot.Text().Contains("One answer of yours still stands, because what you now want rests on it:") && pivot.Text().Contains("- P0001"),
            "on a change of course an earlier answer stays a rule only where the new frame names it or the framer keeps it; the rest are set aside, and the read-back lists them");
        var ninthBack = Ask.Respond(a, "POST", "/restore", "token=tok&id=P0009", "tok", true);
        Check(asidePage.Contains("Set aside <span class=\"n\">2</span>") && asidePage.Contains("Set aside when you changed course") && asidePage.Contains("action=\"/restore\"") && asidePage.Contains("b. unsure, really &amp; truly")
              && ninthBack.Status.StartsWith("303") && P("P0009") is { Aside: false, Dropped: false, State: "answered" } && T.Get(P("P0009").L, "SET ASIDE") == null && a.RulesText().Contains("P0009"),
            "what was set aside has a list and a page of its own, with what the owner had answered, and bringing it back makes it a rule again");
        File.Delete(a.Rel("frame-stale.md"));
        Check(pivot.State == "open" && pivot.Route == "ask" && pivot.RuleNow == "You want only the picture of the maze, with no sound." && pivot.Text().Contains("- P0014: What sound does a wall make? Dropped because: sound is no longer wanted.")
              && pivot.Text().Contains("(a) Yes, that is what I want now.") && Ask.Respond(a, "GET", "/", "", "tok", true).Location == "/" + pivot.Id,
            "what the owner's words were taken to mean is read back to them as the first question, with what was dropped");
        // The owner says more before answering it: that read-back will be replaced, so it is on hold too.
        T.Append(a.Rel("frame-stale.md"), Owner.Said + " And no margin.");
        bool heldBack = Ask.Respond(a, "GET", "/", "", "tok", true).Location == null && Ask.Page(a, "tok", true, pivot.Id).Contains("You have said more since this was written");
        File.Delete(a.Rel("frame-stale.md"));
        Check(heldBack && !Ask.Page(a, "tok", true, pivot.Id).Contains("class=\"onhold\"") && Ask.Page(a, "tok", true, "P0011").Contains($"<a href=\"/{pivot.Id}\">{pivot.Id}</a> reads something back to you. Answer it first"),
            "a read-back of what the owner said is on hold while the frame is written again for something said after it; otherwise it is answered before any look over the questions");
        // Answering that read-back takes no model: yes settles it, and anything else is the owner saying it again.
        int callsBefore = a.Calls().Count;
        Ask.Respond(a, "POST", "/answer", $"token=tok&id={pivot.Id}&choice=b&text=I+want+the+sound+back.", "tok", true);
        Check(P(pivot.Id).Dropped && T.ReadText(a.Rel("description.md")).TrimEnd().EndsWith("I want the sound back.") && a.FrameStale().Any(l => l.StartsWith(Owner.Said) && l.Contains("I want the sound back.")),
            "answering no to that read-back, with words, records the words as said about the whole application");
        File.Delete(a.Rel("frame-stale.md"));
        var reopened = P(pivot.Id);
        T.Remove(reopened.L, "DROPPED");
        reopened.Answers.Clear();
        reopened.SaveAnswers();
        reopened.Set("STATE", "open");
        Ask.Respond(a, "POST", "/answer", $"token=tok&id={pivot.Id}&choice=a&text=", "tok", true);
        Check(P(pivot.Id) is { State: "answered", Last.Status: "current" } && a.Calls().Count == callsBefore && Flow.Ready(a, new List<string>()).All(j => j.Target != pivot.Id),
            "answering yes settles it at once, and no model is called for either answer");
        Check(margin.Decided && margin.RuleNow == "One cell wide." && Board.Stage(margin) == "decided" && T.ReadText(a.Rel("board.md")).Contains("## Decided for you") && T.ReadText(a.Rel("board.md")).Contains("## Dropped"),
            "a point the framer marked as a detail is decided at what it proposed, and the board lists it and what was dropped");
        string withDropped = Ask.Page(a, "tok", true, "P0014");
        var back = Ask.Respond(a, "POST", "/restore", "token=tok&id=P0014", "tok", true);
        Check(withDropped.Contains("Dropped <span class=\"n\">") && withDropped.Contains("action=\"/restore\"") && back.Status.StartsWith("303") && P("P0014") is { Dropped: false, State: "answered" }
              && a.FrameStale().Any(l => l.StartsWith("P0014 was brought back")),
            "a dropped question can be brought back from the page, and the frame is to be written again for it");
        File.Delete(a.Rel("frame-stale.md"));

        // A second change of course. What the owner wanted before is replaced although they had said yes to it, a detail
        // decided since is set aside, and the framer, shown what was set aside the first time, brings one answer back.
        Owner.Say(a, "Also draw a margin.", "Tester");
        await Scheduler.Run(a, 8, new HashSet<string> { "framer" }, false, log);
        string courseTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-framer-*").OrderBy(d => d).Last(), "task.md"));
        var newest = a.Points().LastOrDefault(p => p.ReadsBack && !p.Dropped) ?? P("none");
        string scratch = a.NewCallDir("collision", "app", "s-codex");
        string collisionTask = Roles.Prepare(a, new Job("collision", "app", "s-codex", "x"), scratch).Message;
        Directory.Delete(scratch, true);
        Check(courseTask.Contains("SET ASIDE WHEN THE OWNER CHANGED COURSE EARLIER") && courseTask.Contains("P0010: How tall is a wall?") && courseTask.Contains("THE RULE IT HAD: Two units.")
              && courseTask.Contains("a KEEP line naming every") && P("P0010") is { Aside: false, State: "answered" } && a.FrameStale().Count == 0
              && a.Calls().Last(c => c.Role == "framer").Result.Contains("1 set aside, 1 brought back"),
            "the framer is shown what was set aside before, and an answer the new frame rests on is brought back without making the frame stale");
        Check(newest.Id != pivot.Id && newest.RuleNow == "You want the picture of the maze, with a margin." && P(pivot.Id).Dropped && !P(pivot.Id).Aside
              && T.Get(P(pivot.Id).L, "DROPPED")!.StartsWith($"replaced by {newest.Id}") && !a.RulesText().Contains("with no sound") && P(margin.Id).Aside
              && collisionTask.Contains("answered before the owner changed course, and set aside") && collisionTask.Contains($"{margin.Id}: How wide is the margin?"),
            "what the owner now wants replaces what they wanted before, even where they had said yes to it, and the collision check is shown what was set aside");
        Ask.Respond(a, "POST", "/answer", $"token=tok&id={newest.Id}&choice=a&text=", "tok", true);

        // The collision check and the frame rewrite both raise questions, so they go one after the other.
        string covered = a.Rel("points/collisions/covered.txt");
        string coveredWas = File.Exists(covered) ? T.ReadText(covered) : "";
        File.Delete(covered);
        T.Write(a.Rel("frame-stale.md"), new[] { "P0001 was answered" });
        var orderNotes = new List<string>();
        var inOrder = Flow.Ready(a, orderNotes);
        Check(inOrder.Any(j => j.Role == "collision") && inOrder.All(j => j.Role != "framer") && orderNotes.Any(n => n.Contains("once the collision check has run"))
              && Flow.Ready(a, new List<string>(), new HashSet<string> { "script" }).Any(j => j.Role == "framer"),
            "the frame is written again after the collision check of the same answers, not beside it, and does not wait for a check whose tool cannot run");
        T.Append(a.Rel("frame-stale.md"), Owner.Said + " Only the picture.");
        orderNotes.Clear();
        inOrder = Flow.Ready(a, orderNotes);
        Check(inOrder.Any(j => j.Role == "framer") && inOrder.All(j => j.Role != "collision") && orderNotes.Any(n => n.Contains("once the frame has been written again for what the owner said")),
            "where the owner has said something about the whole application the frame goes first, and the collision check waits for it");
        File.Delete(a.Rel("frame-stale.md"));
        T.WriteText(covered, coveredWas);
        // Every answer so far counts as read by a collision check, so that the look below has nothing to wait for.
        foreach (var e in Flow.CollisionBatch(a).Entries) T.Append(covered, e);

        // The overseer: every answer and every open question are read together, when the owner asks.
        string Raise(string about, string proposed, string by = "framer on app")
        {
            string id = a.NewId("P");
            T.Write(a.Rel($"points/{id}/point.md"), new[] { $"POINT: {id}", $"ABOUT: {about}", "FOR: owner", "INTERRUPT: no", $"PROPOSED: {proposed}", $"RAISED BY: {by}",
                $"RULE NOW: {proposed}", "ROUTE: ask", "STATE: open", "", "(a) One way.", "(b) Another way." });
            return id;
        }
        string gate = Raise("What color is a gate?", "Gates are brown."), gateAgain = Raise("Which color are gates drawn in?", "Gates are brown.", "collision on app");
        string thick = Raise("How thick is a wall line?", "One pixel."), echo = Raise("Does a gate echo?", "No."), roof = Raise("Is there a roof?", "No roof.");
        string north = Raise("Is the north edge drawn?", "Yes."), south = Raise("Is the south edge drawn?", "Yes."), floor = Raise("What color is the floor?", "The floor is white.");
        T.Write(a.Rel($"points/{floor}/answers.md"), new[]
        {
            "ANSWER 1", "BY: Tester    ON: 2026-12-13", "AS TYPED: Grey, like the walls.", "RULE AS READ: The floor is grey.", "ADDED: NONE",
            "PUSHBACK: s-small ACCEPT", "PUSHBACK: s-codex OBJECT | objects to: answer | changes: the floor and the walls cannot be told apart", "STATUS: sent back",
        });
        string withButton = Ask.Page(a, "tok", true, gate);
        var askedFor = Ask.Respond(a, "POST", "/oversee", $"token=tok&id={gate}", "tok", true);
        var waitNotes = new List<string>();
        T.Write(a.Rel("frame-stale.md"), new[] { "P0001 was answered" });
        bool waits = Flow.Ready(a, waitNotes).All(j => j.Role != "overseer") && waitNotes.Any(n => n.Contains("The questions are looked over once"));
        File.Delete(a.Rel("frame-stale.md"));
        var look = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j.Role == "overseer");
        var lookWait = Ask.Respond(a, "GET", "/", "", "tok", true);
        Check(Regex.IsMatch(withButton, @"action=""/oversee"".*Have the \d+ questions looked over together") && askedFor.Location == "/?done=APP.oversee" && a.Has("oversee.md")
              && lookWait.Location == null && lookWait.Content.Contains("The questions are being looked over together. You do not need to answer anything now.")
              && Ask.Page(a, "tok", true, gate).Contains("<details class=\"onhold\">") && !Ask.Page(a, "tok", true, gate).Contains("action=\"/oversee\"") && waits && look is { Target: "app", Model: "s-opus" },
            "the page has a button to have the questions looked over together; the look waits for the frame, and goes to the framer's model where no overseer is seated");
        int beforeLook = a.Calls().Count;
        await Scheduler.Run(a, 8, new HashSet<string> { "overseer" }, false, log);
        string lookTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-overseer-*").OrderBy(d => d).Last(), "task.md"));
        Check(lookTask.Contains("EVERY ANSWER IN FORCE") && lookTask.Contains("P0001") && lookTask.Contains("answered before the owner changed course, and set aside. None is a rule.") && lookTask.Contains($"{gateAgain} [not answered yet]: Which color are gates drawn in?")
              && lookTask.Contains($"{floor} [the owner answered, a model objected, and it was sent back to them]") && lookTask.Contains("THE OWNER ANSWERED: Grey, like the walls.")
              && lookTask.Contains("PUT TO THE OWNER (s-codex objects)") && lookTask.Contains("BUILT ON MEANWHILE: The floor is white."),
            "the overseer is given every answer in force and every open question, with what the owner answered and what was put to them");
        var wide = a.Points().FirstOrDefault(x => x.About == "Which edges of the maze are drawn?") ?? P("none");
        var looked = a.Points().FirstOrDefault(x => x.Oversaw) ?? P("none");
        Check(P(gateAgain).Dropped && T.Get(P(gateAgain).L, "DROPPED")!.StartsWith($"it asks what {gate} asks") && Board.Stage(P(gate)) == "question"
              && P(echo).Dropped && T.Get(P(echo).L, "DROPPED")!.StartsWith("sound was dropped") && Board.Stage(P(roof)) == "question" && Board.Stage(P("P0011")) == "confirm",
            "a question that asks what another asks is dropped, one that no longer arises is dropped, and what the overseer keeps or does not name is left as it was");
        Check(P(thick) is { Decided: true, Detail: true, RuleNow: "One pixel wide." } && P(floor) is { Decided: true, RuleNow: "The floor is grey, like the walls.", Last.Status: "sent back" }
              && Board.Stage(P(floor)) == "decided" && a.RulesText().Contains("The floor is grey, like the walls.") && a.FrameStale().Any(l => l.StartsWith(floor + " was decided by the overseer"))
              && Ask.Page(a, "tok", true, floor).Contains("Decided when the questions were looked over together") && Ask.Page(a, "tok", true, floor).Contains("What you had answered"),
            "what the owner's own words settle is decided at the rule they state, a detail is decided, and each is listed for the owner with what they had answered");
        Check(wide.State == "open" && wide.RaisedByRole == "overseer" && Board.Stage(wide) == "question" && wide.Text().Contains("(a) All four.") && P(north).Dropped && P(south).Dropped
              && T.Get(P(north).L, "DROPPED")!.StartsWith($"replaced by {wide.Id}"),
            "one wider question the overseer wrote stands in place of the narrower ones it names");
        string lookResult = a.Calls().Last(c => c.Role == "overseer").Result;
        Check(!a.Has("oversee.md") && a.Calls().Count == beforeLook + 1 && lookResult.Contains("1 the same as another, 1 settled by an answer already given, 1 decided as details, 1 no longer arise, 1 wider question asked")
              && looked.State == "open" && looked.Text().Contains($"- {gateAgain}, which asks what {gate} asks: Which color are gates drawn in?") && looked.Text().Any(l => l.StartsWith("Left for you: "))
              && looked.Text().Contains("(a) That is fine.") && !a.RulesText().Contains(looked.Id) && Ask.Respond(a, "GET", "/", "", "tok", true).Location == "/" + looked.Id
              && Ask.Page(a, "tok", true, looked.Id).Contains("what was done with your questions"),
            "what the overseer did is read back to the owner as the first question, and it is not a rule of the application");
        File.Delete(a.Rel("frame-stale.md"));

        // The owner says the look was not right: the questions are looked over again with those words, and that look can undo the first.
        string describedBefore = T.ReadText(a.Rel("description.md"));
        var notRight = Ask.Respond(a, "POST", "/answer", $"token=tok&id={looked.Id}&choice=b&text=The+echo+matters+to+me%2C+and+the+floor+is+mine+to+decide.", "tok", true);
        Check(notRight.Location!.EndsWith($"?done={looked.Id}.again") && P(looked.Id).Dropped && T.Get(T.Read(a.Rel("oversee.md")), "AFTER") == looked.Id && T.ReadText(a.Rel("description.md")) == describedBefore && a.FrameStale().Count == 0,
            "answering no to that read-back asks for another look with the owner's words, and the words are not taken as said about the whole application");
        await Scheduler.Run(a, 8, new HashSet<string> { "overseer" }, false, log);
        string secondTask = T.ReadText(Path.Combine(Directory.GetDirectories(a.Rel("calls"), "*-overseer-*").OrderBy(d => d).Last(), "task.md"));
        var lookedAgain = a.Points().LastOrDefault(x => x.Oversaw && !x.Dropped) ?? P("none");
        Check(secondTask.Contains("THE OWNER SAID THIS ABOUT IT") && secondTask.Contains("The echo matters to me, and the floor is mine to decide.") && secondTask.Contains("WHAT THE LAST LOOK OVER THE QUESTIONS DID")
              && secondTask.Contains("No longer arise, and dropped:") && P(echo) is { Dropped: false, State: "open" } && P(floor) is { Decided: false, Route: "ask" } && T.Get(P(floor).L, "DECIDED") == null
              && Board.Stage(P(floor)) == "asked" && lookedAgain.Id != looked.Id && lookedAgain.Text().Contains($"- {echo}, brought back: Does a gate echo?") && P(thick).Decided,
            "the second look is given the owner's words and what the first did; it brings back a dropped question and gives a decided one back to the owner");
        File.Delete(a.Rel("frame-stale.md"));
        int beforeYes = a.Calls().Count;
        var fine = Ask.Respond(a, "POST", "/answer", $"token=tok&id={lookedAgain.Id}&choice=a&text=", "tok", true);
        Owner.Answer(a, P(thick), "Two pixels.", "Tester");
        Check(fine.Location!.EndsWith($"?done={lookedAgain.Id}.stands") && P(lookedAgain.Id) is { State: "answered" } && a.Calls().Count == beforeYes && P(thick) is { Decided: false, Route: "ask", Last.Status: "new" } && T.Get(P(thick).L, "DECIDED") == null,
            "answering yes takes no model, and answering a question that was decided makes it the owner's again");
        foreach (var id in new[] { gate, gateAgain, thick, echo, roof, north, south, floor, wide.Id, looked.Id, lookedAgain.Id }) Directory.Delete(a.Rel($"points/{id}"), true);

        // A call that a run launched and left as running was cut off. The next run says so in its record. One opened for someone else to hand in is left alone.
        string[] Running(string note) => new[] { "ROLE: framer", "TARGET: app", "MODEL: s-opus", "VARIANT: revise", $"STARTED: {T.Now()}", "RESULT: running", $"NOTE: {note}" };
        string cutOff = a.NewCallDir("framer", "app", "s-opus");
        T.Write(Path.Combine(cutOff, "call.md"), Running("launched by process 999999999"));
        string older = a.NewCallDir("framer", "app", "s-opus");
        T.Write(Path.Combine(older, "call.md"), Running(""));
        T.WriteText(Path.Combine(older, "command.txt"), "claude -p\n");
        string handedOut = a.NewCallDir("framer", "app", "s-opus");
        T.Write(Path.Combine(handedOut, "call.md"), Running(""));
        string framerKey = new Job("framer", "app", "s-opus", "revise").Key;
        int triesBefore = Flow.Failures(a.Calls().Where(c => c.Result != "running").ToList(), framerKey);
        bool shownAsRunning = Ask.Page(a, "tok", true).Contains("<b>Working now:</b>");
        await Scheduler.Run(a, 8, new HashSet<string> { "nobody" }, false, log);
        string Result(string dir) => T.Get(T.Read(Path.Combine(dir, "call.md")), "RESULT") ?? "";
        Check(shownAsRunning && Result(cutOff).StartsWith("stopped") && Result(older).StartsWith("stopped") && Result(handedOut) == "running"
              && Flow.Failures(a.Calls(), framerKey) == triesBefore && Regex.Matches(Ask.Page(a, "tok", true), "writing the frame again").Count == 1,
            "a call left as running by a run that has ended is marked as stopped when the next run starts and is not counted as a try; a call handed out to be done by hand is left running");
        foreach (var d in new[] { cutOff, older, handedOut }) Directory.Delete(d, true);

        // While a long call runs, what a person records is taken up without waiting for it to end.
        foreach (var e in Flow.CollisionBatch(a).Entries) T.Append(covered, e);
        string sky = Raise("Is the sky drawn?", "No sky.");
        T.Write(a.Rel("frame-stale.md"), new[] { "P0001 was answered slowly" });
        int ledgerBefore = T.Read(a.Rel("ledger.md")).Count;
        using (var stopWatching = new CancellationTokenSource())
        {
            var watching = Scheduler.Run(a, 8, new HashSet<string> { "framer", "answer-writer" }, false, log, null, watch: true, stop: stopWatching.Token);
            await Task.Delay(800);
            bool framing = a.Calls().Any(c => c.Role == "framer" && c.Result == "running");
            Owner.Answer(a, P(sky), "a", "Tester");
            for (int i = 0; i < 100 && a.Calls().Any(c => c.Result == "running"); i++) await Task.Delay(200);
            for (int i = 0; i < 25 && P(sky).Last!.Get("RULE AS READ").Length == 0; i++) await Task.Delay(200);
            stopWatching.Cancel();
            await watching;
            var since = T.Read(a.Rel("ledger.md")).Skip(ledgerBefore).ToList();
            int readAt = since.FindIndex(l => l.Contains("| answer-writer |") && l.Contains(sky)), framedAt = since.FindIndex(l => l.Contains("| framer |"));
            Check(framing && readAt >= 0 && framedAt > readAt && P(sky).Last!.Get("RULE AS READ").Length > 0,
                "an answer recorded while a long call is running is read back before that call ends, not after it");
        }
        Directory.Delete(a.Rel($"points/{sky}"), true);
        File.Delete(a.Rel("frame-stale.md"));

        // The launcher builds the program once. A source file changed after that is found, so that the page and every command can say so.
        string built = Path.Combine(tmp, "built"), src = Path.Combine(built, "run");
        Directory.CreateDirectory(src);
        T.WriteText(Path.Combine(built, "espalier.dll"), "x");
        T.WriteText(Path.Combine(src, "Old.cs"), "x");
        T.WriteText(Path.Combine(src, "New.cs"), "x");
        File.SetLastWriteTimeUtc(Path.Combine(src, "Old.cs"), DateTime.UtcNow.AddHours(-2));
        File.SetLastWriteTimeUtc(Path.Combine(built, "espalier.dll"), DateTime.UtcNow.AddHours(-1));
        string? changed = Program.NewerThan(Path.Combine(built, "espalier.dll"), src);
        File.SetLastWriteTimeUtc(Path.Combine(src, "New.cs"), DateTime.UtcNow.AddHours(-2));
        Check(changed == "New.cs" && Program.NewerThan(Path.Combine(built, "espalier.dll"), src) == null && Program.NewerSource(root) == null,
            "a source file changed since the program was built is found, and a program that the launcher did not build is not judged");

        // 8. The cataloger on hold: nothing of the platform is read unless someone starts it.
        using (a.PackLock()) { var pk = a.Pack(); pk.Find("Sound")!.ReadAt = ""; pk.Save(); }
        a.Seats.Add("hold: cataloger");
        a.Seats.RemoveAll(l => l == "hold: repair");
        var held = new List<string>();
        Check(Flow.Ready(a, held).All(j => j.Role != "cataloger") && held.Any(n => n.Contains("on hold") && n.Contains("pack/Sound")), "with the cataloger on hold, an unread part is noted and not read");

        // 9. Building in order. A piece is built after the piece it uses, and is given that piece's code. What a model
        // without tools wrote is built and run by the comparer before it can be chosen. A flag and a point may share a number.
        void Spec(string key, params string[] lines)
        {
            Directory.CreateDirectory(a.Rel(key));
            T.Write(Path.Combine(a.Rel(key), "spec.md"), lines);
        }
        Spec("tree/extra", "PIECE: extra", "STATE: bound", "PURPOSE: Count things.", "OFFERS: a count", "USES: piece extra/first : its number",
            "USES: piece extra/second : its total", "SETS: 1 version : it is assembled from its pieces");
        Spec("tree/extra/first", "PIECE: extra/first", "STATE: bound", "PURPOSE: Give a number.", "OFFERS: a number", "USES: platform Lib.Draw.Line : to show the number", "SETS: 1 version : a direct table of calls",
            "PLAN:", "| step | call |", "|---|---|", "| 1 | none |");
        Spec("tree/extra/second", "PIECE: extra/second", "STATE: bound", "PURPOSE: Add numbers up.", "OFFERS: a total", "USES: piece extra/first : the number to add", "USES: platform Lib.Grid : to hold the numbers",
            "SETS: 1 version : a direct table of calls", "PLAN:", "| step | call |", "|---|---|", "| 1 | none |");
        var waitsFor = new List<string>();
        var buildable = Flow.Ready(a, waitsFor);
        Check(buildable.Any(j => j.Role == "builder" && j.Target == "tree/extra/first") && buildable.All(j => j.Target != "tree/extra/second" && j.Target != "tree/extra")
              && waitsFor.Any(n => n.Contains("extra/second is built after extra/first, which it uses")),
            "a piece is not built until the piece it uses has been, and a note says which one it comes after");
        int pointCount = a.Points().Count, flagCount = a.Items("flags", "F").Count;
        await Scheduler.Run(a, 8, new HashSet<string> { "builder", "comparer" }, false, log);
        int Started(string role, string target) => a.Calls().FindIndex(c => c.Role == role && c.Target == target);
        // The folder of the last call that matches. One that does not exist reads as empty, so a check fails where a call is missing.
        string LastCall(string pattern) => Directory.GetDirectories(a.Rel("calls"), pattern).OrderBy(d => d).LastOrDefault() ?? a.Rel("calls/none");
        string usesTask = T.ReadText(Path.Combine(LastCall("*-builder-tree-extra-second-*"), "task.md"));
        Check(T.Get(T.Read(N("tree/extra/first").VersionFile("v1")), "BUILT BY") == "s-small" && Started("comparer", "tree/extra/first") > Started("builder", "tree/extra/first")
              && N("tree/extra/first").State == "chosen" && T.Get(N("tree/extra/first").L, "EVIDENCE") != null,
            "a single version from a model without tools was built and run by the comparer, and only then chosen");
        Check(Started("builder", "tree/extra/second") > Started("comparer", "tree/extra/first") && usesTask.Contains("the code of extra/first, which this piece is written against")
              && usesTask.Contains("=== Cells.cs ===") && usesTask.Contains("pack/pack.md, how the platform is worked with, and how an application on it is written and built"),
            "the piece that uses it was built afterwards, and its builder, which has no tools, was given that piece's code and the pack's file on how an application is built");
        var total = a.Points().LastOrDefault(p => p.About == "Where does the total start?") ?? P("none");
        var guessed = a.Items("flags", "F").LastOrDefault(f => (T.Get(f.L, "ASSUMED") ?? "").Contains("the total starts at zero"));
        Check(a.Points().Count == pointCount + 1 && a.Items("flags", "F").Count == flagCount + 1 && total.Id.StartsWith("P") && T.Get(total.L, "POINT") == total.Id && total.Decided
              && guessed.Id != null && T.Get(guessed.L, "FLAG") == guessed.Id && T.Get(guessed.L, "BY") == "extra/second/v1"
              && a.Calls().LastOrDefault(c => c.Role == "builder" && c.Target == "tree/extra/second") is { } secondBuild && !secondBuild.Result.Contains("not applied"),
            "a flag and a point that the builder gave the same number each got an id of its own kind, and neither was refused");
        // A build has been kept, so the application is assembled again only when it is published. It is then assembled on
        // its systems once each has been tried on its own. No examiner ran here, so it waits.
        var notPublished = new List<string>();
        Flow.Ready(a, notPublished);
        Check(N("tree").State == "chosen" && notPublished.Any(n => n.Contains("been chosen since") && n.Contains("espalier run --publish")),
            "a new system built on its own does not have the application assembled again; the board says what has been chosen since the published build");
        string? published9 = Flow.WhenQuiet(a, publish: true);
        var waitsForTrial = new List<string>();
        var beforeTrial = Flow.Ready(a, waitsForTrial, publish: true);
        int assembliesBefore = N("tree").Versions().Count;
        Check(N("tree/extra").State == "chosen" && a.Calls().Count(c => c.Role == "comparer" && c.Target == "tree/extra") == 0 && (published9 ?? "").Contains("the application is published")
              && N("tree").State != "chosen" && beforeTrial.All(j => j.Target != "tree" || j.Role != "builder") && beforeTrial.Any(j => j is { Role: "examiner", Target: "tree/extra" })
              && waitsForTrial.Any(n => n.Contains("1 piece is built once the systems below it have been tried on their own and what was found is weighed. The first is maze, after extra.")),
            "a system was assembled last, by a model that could run it, and chosen without the comparer; the application is not assembled on a system that has not been tried on its own, and a note says which it waits for");
        await Scheduler.Run(a, 8, new HashSet<string> { "builder", "comparer", "examiner" }, false, log, publish: true);
        Check(N("tree").State == "chosen" && N("tree").Versions().Count == assembliesBefore + 1 && (T.Get(N("tree/extra").L, Flow.Tried) ?? "").StartsWith("extra/v1 E")
              && a.Calls().FindLastIndex(c => c is { Role: "builder", Target: "tree" }) > Started("examiner", "tree/extra"),
            "once the system had been tried, the application was assembled");

        // 10. The platform changes under a binding. A binding names the files it was checked against. The piece whose
        // binding names a changed file goes back to the binder, once the catalog is level with the platform again.
        a.Seats.RemoveAll(l => l == "hold: cataloger");
        using (a.PackLock()) { var pk = a.Pack(); pk.Find("Sound")!.ReadAt = "c3"; pk.Save(); }
        // The binding names the file by its own name only, as a binder does after the first mention.
        T.WriteText(Path.Combine(N("tree/extra/first").Dir, "binding.md"), "USES: platform Lib.Draw.Line: bound as written (`Draw.cs:1-4`).\n");
        N("tree/extra/first").Set("BOUND AT", "c3");
        // A binding made before the commit was kept on the spec says in its own words which commit it was checked at.
        T.WriteText(Path.Combine(N("tree/extra/second").Dir, "binding.md"), "Checked against the platform's source at commit `0abc123`.\nUSES: platform Lib.Grid.Cells: bound as written (`Grid.cs:4`).\n");
        commit = "c4";
        // The same file name changed in a folder the catalog leaves out. A shortened name is not taken for that one.
        changedFiles = new List<string> { "Draw/Draw.cs", "tests/Grid.cs" };
        int firstBuilds = N("tree/extra/first").Versions().Count, secondBuilds = N("tree/extra/second").Versions().Count, extraBuilds = N("tree/extra").Versions().Count;
        Flow.Tidy(a);
        Check(N("tree/extra/first").State == "chosen" && T.Get(N("tree/extra/first").L, "BOUND AT") == "c3",
            "while a part of the platform is still to be read again, no binding is looked at");
        await Scheduler.Run(a, 8, new HashSet<string> { "cataloger" }, false, log);
        Flow.Tidy(a);
        Check(Part("Draw").ReadAt == "c4" && N("tree/extra/first").State == "draft" && T.Get(N("tree/extra/first").L, "PLATFORM CHANGED") == "Draw/Draw.cs" && N("tree/extra/first").Live().Count == 0,
            "a piece whose binding names a file that changed went back to be bound, and what was built from it was set aside");
        var shortNames = Flow.FilesNamed("See `Views/GraphView.cs:132-158`, LoopSkeleton.cs, and src\\Maze\\Maze.cs (`Maze.cs:40`). Not a file: v1.2 of e.g. the plan.");
        Check(Flow.Names(shortNames, "src/GraphAlgorithms/Views/GraphView.cs") && Flow.Names(shortNames, "src/GraphAlgorithms/LoopSkeleton.cs") && Flow.Names(shortNames, "src/Maze/Maze.cs")
              && !Flow.Names(shortNames, "src/Other/GraphView.cs") && !Flow.Names(shortNames, "src/GraphAlgorithms/XLoopSkeleton.cs") && !Flow.Names(shortNames, "src/Maze/MazeBuilder.cs")
              && !Flow.Names(shortNames, "copy/Maze/Maze.cs") && Flow.Names(shortNames, "copy/LoopSkeleton.cs"),
            "a binding names a file by its path, by the end of its path, or by its own name; a name it also gives with its folders means that file only");
        Check(N("tree/extra/second").State == "chosen" && T.Get(N("tree/extra/second").L, "BOUND AT") == "c4" && N("tree/extra/second").Live().Count == 1,
            "a piece whose binding names no changed file kept its binding and its code, and is marked as good for the new commit");
        await Scheduler.Run(a, 8, new HashSet<string> { "binder", "builder", "comparer" }, false, log);
        string againDir = LastCall("*-binder-tree-extra-first-*");
        string reboundTask = T.ReadText(Path.Combine(againDir, "task.md"));
        Check(reboundTask.Contains("THE BINDING AS IT WAS MADE") && reboundTask.Contains("files the binding names that have changed in the platform since") && reboundTask.Contains("Draw/Draw.cs")
              && !reboundTask.Contains("is not known") && reboundTask.Contains("A folder it ignores, such as a second checkout kept inside it, is not the platform")
              && T.Get(T.Read(Path.Combine(againDir, "call.md")), "PLATFORM AT") == "c4",
            "the binder was given the binding as it was made and the files that changed, and its call records the commit it read");
        Check(T.Get(N("tree/extra/first").L, "BOUND AT") == "c4" && T.Get(N("tree/extra/first").L, "PLATFORM CHANGED") == null && N("tree/extra/first").State == "chosen"
              && N("tree/extra/first").Versions().Count == firstBuilds + 1 && N("tree/extra/second").Versions().Count == secondBuilds && N("tree/extra/second").State == "chosen"
              && N("tree/extra").State == "chosen" && N("tree/extra").Versions().Count == extraBuilds && T.Get(N("tree/extra").L, Flow.Tried) == null,
            "the piece was bound at the new commit and built again; the piece that uses it, and their parent, refer to its chosen folder and were not built again, and the system is to be tried again");

        // A binding that says nowhere which commit it was read at is checked again in full, once.
        var noCommit = N("tree/grid/cells");
        T.Remove(noCommit.L, "BOUND AT");
        noCommit.Save();
        int cellBinds = a.Calls().Count(c => c.Role == "binder" && c.Target == "tree/grid/cells");
        Flow.Tidy(a);
        bool sentBack = N("tree/grid/cells").State == "draft" && T.Get(N("tree/grid/cells").L, "PLATFORM CHANGED") == Flow.NotKnown;
        await Scheduler.Run(a, 8, new HashSet<string> { "binder", "builder", "comparer" }, false, log);
        string unknownTask = T.ReadText(Path.Combine(LastCall("*-binder-tree-grid-cells-s-*"), "task.md"));
        Flow.Tidy(a);
        Check(sentBack && unknownTask.Contains("which files changed under it is not known") && !unknownTask.Contains("files the binding names that have changed")
              && a.Calls().Count(c => c.Role == "binder" && c.Target == "tree/grid/cells") == cellBinds + 1 && T.Get(N("tree/grid/cells").L, "BOUND AT") == "c4"
              && N("tree/grid/cells").State == "chosen" && N("tree").State == "chosen",
            "a binding with no commit on record was checked again in full, once, and is then bound at the platform's commit");

        // 11. What the application is built with. It was chosen once the architecture said how the application is
        // delivered, with the survey in hand.
        var folders = Directory.GetDirectories(a.Rel("calls")).OrderBy(d => d).Select(d => Path.GetFileName(d)!).ToList();
        int brokenDown = folders.FindIndex(d => d.Contains("-decomposer-")), framed = folders.FindIndex(d => d.Contains("-framer-"));
        var beforeBreakdown = folders.Take(Math.Max(brokenDown, 0)).Where(d => d.Contains("-outfitter-")).ToList();
        string builtWith = T.ReadText(Path.Combine(LastCall("*-builder-tree-extra-first-*"), "task.md"));
        Check(beforeBreakdown.Count == 1 && folders.IndexOf(beforeBreakdown[0]) > framed && File.Exists(a.Rel($"calls/{beforeBreakdown[^1]}/survey-given.txt"))
              && T.Get(T.Read(a.Rel("outfit.md")), "AFTER SURVEY") == "yes" && T.ReadText(a.Rel("outfit.md")).Contains("The survey marks no need MISSING")
              && a.Points().All(p => p.RaisedByRole != "outfitter"),
            "what the application is built with was chosen once, after the frame and with the survey in hand, before the breakdown began");
        Check(builtWith.Contains("outfit.md, what the application is built with") && builtWith.Contains("Where it and pack.md differ, it is the one to follow"),
            "the builder is given the outfit, and told that it comes before the pack where the two differ");
        // An outfit written before the survey was made is looked at again once there is one, and nothing is built meanwhile.
        var kept = T.Read(a.Rel("outfit.md"));
        T.Write(a.Rel("outfit.md"), kept.Where(l => !l.StartsWith("AFTER SURVEY")));
        var tried = N("tree/extra/first");
        tried.Supersede("to try the outfit");
        tried.Set("STATE", "bound");
        var meanwhile = new List<string>();
        var next = Flow.Ready(a, meanwhile);
        bool waited = next.Any(j => j is { Role: "outfitter", Variant: "survey" }) && next.All(j => j.Role != "builder") && meanwhile.Any(n => n.Contains("Nothing is built while what the application is built with is being written again"));
        await Scheduler.Run(a, 8, new HashSet<string> { "outfitter", "builder", "comparer" }, false, log);
        Check(waited && a.Calls().Last(c => c.Role == "outfitter").Variant == "survey" && Flow.Outfitted(a) && N("tree/extra/first").State == "chosen" && N("tree/extra").State == "chosen",
            "an outfit written before the survey is written again with the survey in hand, and building waits for it and then goes on");
        firstBuilds = N("tree/extra/first").Versions().Count;
        // The owner now wants a choice made in the open: the role raises it as a point, for the seat that answers how it is built.
        T.Append(a.Rel("description.md"), "It may need a second language later.");
        int builtPieces = a.Nodes().Count(n => n.Live().Count > 0);
        var byHand = new Job("outfitter", "app", "s-opus", "");
        var (handDir, handReply) = await Scheduler.Start(a, byHand, CancellationToken.None);
        string handResult = Scheduler.Finish(a, byHand, handDir, handReply);
        var lang = a.Points().FirstOrDefault(p => p.RaisedByRole == "outfitter") ?? P("none");
        string handTask = T.ReadText(Path.Combine(handDir, "task.md"));
        Check(handTask.Contains("the pieces already specified") && handTask.Contains("extra/second: Add numbers up.") && handTask.Contains("THE OUTFIT AS IT STANDS") && handTask.Contains("survey.md"),
            "an outfit written after the breakdown is given the pieces already specified, the outfit as it stands and the survey");
        Check(handResult.StartsWith("ok (1 point raised)") && T.Get(lang.L, "FOR") == "tech-lead" && lang.Decided && T.ReadText(a.Rel("outfit.md")).Contains($"C#. The platform is written in it. ({lang.Id})")
              && T.Get(T.Read(a.Rel("outfit.md")), "AFTER SURVEY") == "yes" && a.Nodes().Count(n => n.Live().Count > 0) == builtPieces,
            "a choice the outfit makes is a point for the tech-lead seat, built on as proposed, and writing the outfit again with nothing replaced rebuilt nothing");
        // It is answered otherwise: the outfit is written again, and what was built is built again.
        Owner.Answer(a, lang, "TypeScript", "Tester");
        await Scheduler.Run(a, 8, new HashSet<string> { "answer-writer", "pushback", "outfitter" }, false, log);
        var rewrite = a.Calls().LastOrDefault(c => c.Role == "outfitter") ?? a.Calls().Last();
        Check(rewrite.Variant == "revise" && a.OutfitStale().Count == 0 && T.ReadText(a.Rel("outfit.md")).Contains("- Language: TypeScript") && rewrite.Result.Contains($"{builtPieces} built pieces to be built again")
              && a.Nodes().All(n => n.Live().Count == 0) && N("tree/extra/first").State == "bound" && N("tree/extra/first").Versions().Count == firstBuilds,
            "an answer that replaces a choice had the outfit written again, once, and every piece that was built goes back to be built again");
        var unbuilt = new List<string>();
        File.Move(a.Rel("outfit.md"), a.Rel("outfit.kept"));
        var without = Flow.Ready(a, unbuilt);
        File.Move(a.Rel("outfit.kept"), a.Rel("outfit.md"));
        Check(without.All(j => j.Role != "builder") && without.Any(j => j.Role == "outfitter") && unbuilt.Any(n => n.Contains("Nothing is built until what the application is built with has been chosen")),
            "with no outfit nothing is built, the role that writes it is next, and a note says why");

        // 12. The maintainer says how a request is to be met. Their words are kept on the request and go to repair.
        string told = Owner.Told(a, "r0001", "Add a member beside it.  Leave the old one as it is.", "Tester");
        var toldOn = T.Read(a.Rel("requests/R0001.md"));
        Requests.Write(a, always: true);
        var mend = new Job("repair", "R0001", "s-opus", "");
        var (mendDir, mendReply) = await Scheduler.Start(a, mend, CancellationToken.None);
        string mendTask = T.ReadText(Path.Combine(mendDir, "task.md"));
        string mended = Scheduler.Finish(a, mend, mendDir, mendReply);
        Check(told.StartsWith("R0001: kept") && T.All(toldOn, Owner.MaintainerSaid).Count == 1 && T.Get(toldOn, Owner.MaintainerSaid)!.StartsWith("Add a member beside it. Leave the old one as it is. (Tester, ")
              && T.Get(toldOn, "STATE") == "open" && toldOn.Any(l => l.StartsWith("- docs/draw.md:3"))
              && T.ReadText(a.Rel("requests.md")).Contains("- The maintainer said: Add a member beside it."),
            "what the maintainer says about a request is kept on it in their words, decides nothing, and is in the file handed to the platform");
        Check(mendTask.Contains("WHAT THE MAINTAINER SAID about how this request is to be met") && mendTask.Contains("Add a member beside it. Leave the old one as it is.")
              && mended == "ok" && T.Get(T.Read(a.Rel("requests/R0001.md")), "STATE") == "sent" && T.Get(T.Read(a.Rel("requests/R0001.md")), "CHANGE") == "branch fix/r0001",
            "repair is given what the maintainer said, and its change is recorded on the request, which is then sent");

        // 13. A comparison that sends nothing forward, one that names a folder, and a model that gives nothing twice.
        async Task<string> ByHand(Job j) { var (d, r) = await Scheduler.Start(a, j, CancellationToken.None); return Scheduler.Finish(a, j, d, r); }
        var faulty = Flow.Ready(a, new List<string>()).First(j => j.Role == "builder" && j.Target == "tree/extra/first");
        await ByHand(faulty);
        forwardAs = "none";
        string sentBackToBuild = await ByHand(new Job("comparer", "tree/extra/first", "s-opus"));
        var afterFault = N("tree/extra/first");
        bool setAside = afterFault.State == "bound" && afterFault.Live().Count == 0 && T.Get(afterFault.L, "FAULTS") is { Length: > 0 }
                        && (T.Get(T.Read(afterFault.VersionFile(faulty.Variant)), "SUPERSEDED") ?? "").StartsWith(Flow.Faulty);
        var next13 = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j.Role == "builder" && j.Target == "tree/extra/first") ?? faulty;
        var (nextDir, nextReply) = await Scheduler.Start(a, next13, CancellationToken.None);
        string nextTask = T.ReadText(Path.Combine(nextDir, "task.md"));
        Scheduler.Finish(a, next13, nextDir, nextReply);
        forwardAs = "";
        if (N("tree/extra/first").State != "chosen") await ByHand(new Job("comparer", "tree/extra/first", "s-opus"));
        Flow.Tidy(a);
        Check(sentBackToBuild.Contains("it is built again") && setAside && next13.Variant != faulty.Variant && next13.Model != faulty.Model
              && nextTask.Contains("WHAT WAS FOUND WRONG with the versions built before this one")
              && N("tree/extra/first").State == "chosen" && T.Get(N("tree/extra/first").L, "CHOSEN") == $"extra/first/{next13.Variant}",
            "a piece whose only version had a fault was built again by the next model, which was shown what was wrong, and that version was chosen");
        var byFolder = Flow.Ready(a, new List<string>()).First(j => j.Role == "builder" && j.Target == "tree/extra/second");
        await ByHand(byFolder);
        forwardAs = "folder";
        string folderResult = await ByHand(new Job("comparer", "tree/extra/second", "s-opus"));
        forwardAs = "";
        bool chosenByFolder = N("tree/extra/second").State == "chosen" && T.Get(N("tree/extra/second").L, "CHOSEN") == $"extra/second/{byFolder.Variant}";
        // As an older program left such a comparison: compared, and nothing chosen. Its reply is still on record.
        var parked = N("tree/extra/second");
        T.Remove(parked.L, "CHOSEN");
        parked.Set("STATE", "compared");
        Flow.Tidy(a);
        Check(folderResult == "ok" && chosenByFolder && N("tree/extra/second").State == "chosen" && T.Get(N("tree/extra/second").L, "CHOSEN") == $"extra/second/{byFolder.Variant}",
            "a FORWARD line that gives the folder of a version's code chooses that version, and a comparison an older program left parked is read again from its reply");
        var leaf = N("tree/extra/first");
        var noCalls = new List<CallRecord>();
        int turn = Enumerable.Range(1, 6).First(k => Flow.PickBuilder(a, leaf, k, noCalls)?.Name == "s-small");
        var empty = new CallRecord("builder", leaf.Key, "s-small", $"v{turn}", "unusable: the reply was empty");
        var twice = new List<CallRecord> { empty, empty };
        Check(Flow.PickBuilder(a, leaf, turn, new List<CallRecord> { empty })?.Name == "s-small" && Flow.PickBuilder(a, leaf, turn, twice) is { } stoodIn && stoodIn.Name != "s-small"
              && Flow.PickBuilder(a, leaf, turn + 1, twice)?.Name == Flow.PickBuilder(a, leaf, turn + 1, noCalls)?.Name,
            "a version that a model twice gave nothing usable for goes to the next model in the seat, and the other versions keep their turn");

        // 14. The whole application is tried once it is assembled; a reply that lacks its last lines leaves nothing
        // behind; and the builder seat's models share the pieces that ask for one version.
        var examinations = a.Calls().Where(c => c is { Role: "examiner", Target: "tree" }).ToList();
        int assembledAt = a.Calls().FindIndex(c => c.Role == "builder" && c.Target == "tree");
        string triedTask = examinations.Count > 0 ? T.ReadText(Path.Combine(LastCall("*-examiner-tree-*"), "task.md")) : "";
        var order14 = a.Calls().Select((c, i) => (c, i)).ToList();
        var triedAt = order14.Where(x => x.c is { Role: "examiner", Target: "tree" }).Select(x => x.i).ToList();
        var builtAt = order14.Where(x => x.c.Role == "builder" && x.c.Target == "tree" && x.c.Result.StartsWith("ok")).Select(x => x.i).ToList();
        bool onceEach = triedAt.Zip(triedAt.Skip(1)).All(p => builtAt.Any(b => b > p.First && b < p.Second));
        Check(examinations.Count >= 2 && examinations[0].Result == "ok (1 fault, to be weighed: I0001)" && examinations.Skip(1).All(e => e.Result == "ok (0 faults)")
              && triedTask.Contains("--- issues already known ---\nI0001 (kept for later): a maze of one cell gives no picture\nDo not name one of these as a FAULT.")
              && a.Issues().Count == 1 && T.Get(new Issue(a, "I0001").L, "CHECKED") is { } check14 && check14.EndsWith("still so") && new Issue(a, "I0001").State == "later"
              && assembledAt >= 0 && triedAt[0] > assembledAt && onceEach
              && triedTask.Contains("frame.md") && triedTask.Contains("the chosen code of the application and of each system") && triedTask.Contains("guesses the builders made"),
            "once assembled the application was tried as a whole against the frame, and not again until it had been assembled again; a later examination is shown the issue that is known, says it is still so, and raises no second one");
        var top14 = N("tree");
        top14.Set("CHOSEN", "demo/v1");
        top14.Set("STATE", "chosen");
        // A piece is ready to be built in place, so the trial of the whole application, which reads it, waits for it.
        var ready14 = Flow.Ready(a, new List<string>());
        bool waits14 = ready14.Any(j => j.Role == "builder" && N(j.Target) is { } w && Flow.InPlace(a, w)) && ready14.All(j => j is not { Role: "examiner", Target: "tree" });
        var offered14 = new Job("examiner", "tree", examinations.Last().Model);
        examinerAsks = true;
        int pointsBefore = a.Points().Count;
        string examined14 = offered14 == null ? "" : await ByHand(offered14);
        examinerAsks = false;
        var asked14 = a.Points().LastOrDefault();
        Check(waits14 && examined14 == "ok (0 faults)" && (T.Get(N("tree").L, "EXAMINED") ?? "").StartsWith("demo/v1 E")
              && a.Points().Count == pointsBefore + 1 && asked14 != null && T.Get(asked14.L, "ABOUT") == "A maze of one cell: should it give an empty picture or be refused?",
            "a trial of the whole application waits while a piece it reads is written in place; the examination is recorded against the version it tried, and a point written without its question line takes its first sentence as the question");
        Flow.Choose(a, N("tree"), "demo/v1");
        Check(T.Get(N("tree").L, "EXAMINED") == null, "a version chosen anew under the name of one that was examined is not taken as examined");
        int evidenceBefore = a.Items("evidence", "E").Count + Directory.GetDirectories(a.Rel("evidence")).Length;
        pointsBefore = a.Points().Count;
        string lacking = Roles.Apply(a, new Job("comparer", "tree/extra/first", "s-opus"),
            File_("evidence/NEW-1/evidence.md", "Ran both.") + File_("points/NEW-2/point.md", "ABOUT: Which one?") + "EVIDENCE: NEW-1\nINPUTS: 0 real, 1 generated\n",
            a.NewCallDir("comparer", "tree/extra/first", "s-opus"));
        Check(lacking.StartsWith("unusable") && a.Points().Count == pointsBefore && a.Items("evidence", "E").Count + Directory.GetDirectories(a.Rel("evidence")).Length == evidenceBefore
              && N("tree/extra/first").State == "chosen",
            "a comparison that came back without its FORWARD line left no point and no evidence behind, and the piece stayed as it was");
        string lackingToo = Roles.Apply(a, new Job("examiner", "tree", "s-codex"),
            File_("evidence/NEW-1/evidence.md", "Tried nothing.") + File_("points/NEW-2/point.md", "Which one?") + "EVIDENCE: NEW-1\nTRIED: 0\n",
            a.NewCallDir("examiner", "tree", "s-codex"));
        Check(lackingToo.StartsWith("unusable") && a.Points().Count == pointsBefore && a.Items("evidence", "E").Count + Directory.GetDirectories(a.Rel("evidence")).Length == evidenceBefore
              && T.Get(N("tree").L, "EXAMINED") == null,
            "an examination that came back without its FAULT line left nothing behind either, and nothing was recorded as examined");
        var oneVersion = a.Nodes().Where(n => !n.IsAlt && !(n.Plan > 0 && n.Plan <= a.SmallPlan)).ToList();
        var firstModels = oneVersion.Select(n => Flow.PickBuilder(a, n, 1, noCalls)?.Name).Distinct().ToList();
        Check(firstModels.Count > 1 && oneVersion.All(n => Flow.PickBuilder(a, n, 1, noCalls)?.Name != Flow.PickBuilder(a, n, 2, noCalls)?.Name),
            "pieces that are not small start at different models of the builder seat, and two versions of one piece still come from two models");
        string packNotes = Path.Combine(a.PackDir, "pack.md");
        var packWas = File.GetLastWriteTimeUtc(packNotes);
        File.SetLastWriteTimeUtc(packNotes, DateTime.UtcNow.AddMinutes(5));
        var packChanged = new List<string>();
        Flow.Ready(a, packChanged);
        File.SetLastWriteTimeUtc(packNotes, packWas);
        Check(packChanged.Any(n => n.Contains("The pack's notes were changed after what the application is built with was chosen")),
            "when the pack's notes change after the outfit was written, a note says the two may disagree");

        // The owner chooses a version by hand, and what was built on the other is built again.
        List<string> Candidates(Node x) => a.Nodes().Where(k => k.Key == x.Key || (k.ParentKey == x.Key && k.IsAlt)).SelectMany(k => k.Live().Select(v => $"{k.Piece}/{v.Name}")).ToList();
        // A piece with two versions that could be chosen, under a piece that has been built on the first of them.
        var up16 = N("tree/extra");
        var pick16 = N("tree/extra/first");
        foreach (var (node, name, by) in new[] { (pick16, "v8", "s-codex"), (up16, "v8", "s-opus") })
        {
            Directory.CreateDirectory(Path.Combine(node.Dir, "versions", name));
            T.Write(Path.Combine(node.Dir, "versions", name, "version.md"), new List<string> { $"VERSION: {node.Piece}/{name}", $"BUILT BY: {by}" });
        }
        up16 = N("tree/extra"); T.Set(up16.L, "CHOSEN", "extra/v8"); up16.Set("STATE", "chosen");
        pick16 = N("tree/extra/first");
        string other16 = Candidates(pick16).First(v => v != pick16.Chosen);
        var users16 = a.Nodes().Where(m => !m.IsAlt && m.Key != pick16.Key && (m.UsesPieces.Contains(pick16.Piece) || m.Key == pick16.ParentKey) && m.Live().Count > 0).Select(m => m.Key).ToList();
        var following16 = users16.Where(k => N(k).Live().All(v => Node.FollowsSrc(v.L))).ToList();
        users16 = users16.Except(following16).ToList();
        string picked16 = Flow.ChooseByHand(a, pick16.Piece, other16, "Tester");
        bool refused16 = false;
        try { Flow.ChooseByHand(a, pick16.Piece, "v99", "Tester"); } catch (EspalierError) { refused16 = true; }
        Check(picked16.StartsWith($"{other16} is now the chosen version") && N(pick16.Key).Chosen == other16 && (T.Get(N(pick16.Key).L, "CHOSEN BY") ?? "").StartsWith("Tester")
              && users16.Count > 0 && users16.All(k => N(k).Live().Count == 0 && N(k).State == "bound") && following16.All(k => N(k).Live().Count > 0) && refused16,
            "the owner chose the other version by hand, the pieces built on the first are built again unless they refer to its src folder, and a version the piece does not have is refused");

        // 15. The architecture is written again when the rule on one of its points changes, and an application
        // broken down before it had one has its top specs read again.
        architectAsks = true;
        string asked15 = await ByHand(new Job("architect", "app", "s-opus", ""));
        var form15 = a.Points().LastOrDefault(p => p.RaisedByRole == "architect");
        Flow.Spread(a, form15?.Id ?? "none", "the rule changed");
        var revise15 = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j.Role == "architect");
        int stale15 = a.ArchitectureStale().Count;
        architectAsks = false;
        string revised15 = revise15 == null ? "" : await ByHand(revise15);
        Check(asked15.StartsWith("ok (1 point raised)") && form15 != null && T.Get(form15.L, "FOR") == "tech-lead" && stale15 == 1 && revise15 is { Variant: "revise" }
              && revised15.StartsWith("ok") && a.ArchitectureStale().Count == 0 && Flow.Ready(a, new List<string>()).All(j => j.Role != "architect"),
            "an interface given in two forms is a question for the tech-lead seat, and when its rule changes the architecture is written again, once");
        File.Delete(a.Rel("architecture.md"));
        var none15 = new List<string>();
        bool offered15 = Flow.Ready(a, none15).Any(j => j.Role == "architect");
        string first15 = await ByHand(new Job("architect", "app", "s-opus", ""));
        int points15 = a.Points().Count;
        string lacking15 = Roles.Apply(a, new Job("architect", "app", "s-opus"), File_("points/NEW-1/point.md", "Which form?") + "SYSTEMS: 2\nFORMS: NONE\nPOINTS: NEW-1\n", a.NewCallDir("architect", "app", "s-opus"));
        Check(!offered15 && none15.Any(n => n.Contains("broken down with no architecture written")) && first15.Contains("to be read again")
              && N("tree").State == "stale" && (T.Get(N("tree").L, "STALE BECAUSE") ?? "").Contains("architecture") && N("tree/grid").State == "stale"
              && lacking15.StartsWith("unusable") && a.Points().Count == points15,
            "an application broken down with no architecture is not given one unasked; when one is written its top specs are read again; and a reply without the file leaves nothing behind");
        Roles.Apply(a, new Job("architect", "app", "s-opus"), File_("architecture.md", "ARCHITECTURE: maze") + File_("points/NEW-1/point.md", "Which form?", "", "A. One list.", "B. One at a time.", "", "The frame builds on B.")
            + "SYSTEMS: 2\nFORMS: NONE\nPOINTS: NEW-1\n", a.NewCallDir("architect", "app", "s-opus"));
        var lettered15 = a.Points().Last(p => p.RaisedByRole == "architect").L;
        Check(lettered15.Contains("(a) One list.") && lettered15.Contains("(b) One at a time.") && lettered15.Contains("The frame builds on B."),
            "choices a model lettered A. and B. are written (a) and (b), as the answering page and an answer expect, and nothing else in the question is changed");

        // 16. An open request is looked at again when a file it names changed in the platform, and closed when the
        // platform now meets it.
        List<string> Request16(string id, string doc) => new()
        {
            $"REQUEST: {id}", "KIND: documents", "WHAT: 2 places where a guide and the source disagree", $"WHERE: {doc}", "WAITING: NONE",
            "RAISED BY: cataloger on pack/Sound", "PLATFORM AT: c0", "STATE: open", "",
            $"- {doc}:3: says Note takes a length. Sound.cs:2: takes none. Wrong: document.", $"- {doc}:9: names Rest. Sound.cs: has no Rest. Wrong: cannot tell.",
        };
        T.Write(a.Rel("requests/R0090.md"), Request16("R0090", "docs/sound.md"));
        T.Write(a.Rel("requests/R0091.md"), Request16("R0091", "docs/other.md"));
        changedFiles.Clear(); changedFiles.Add("docs/sound.md");
        // The catalog is level with the platform: requests are looked at only once it is.
        using (a.PackLock()) { var pk = a.Pack(); foreach (var p in pk.Parts) p.ReadAt = commit; pk.PartsAt = commit; pk.Save(); }
        followUpMet = "1";
        Flow.Tidy(a);
        var again16 = Flow.Ready(a, new List<string>()).Where(j => j.Role == "follow-up" && j.Target is "R0090" or "R0091").ToList();
        var left16 = T.Read(a.Rel("requests/R0091.md"));
        string part16 = again16.Count == 1 ? await ByHand(again16[0]) : "";
        var some16 = T.Read(a.Rel("requests/R0090.md"));
        Check(again16.Count == 1 && again16[0].Target == "R0090" && T.Get(left16, "CHECKED AT") == commit && T.Get(left16, "PLATFORM CHANGED") == null
              && part16 == "ok (1 of 2 met)" && some16.Count(x => x.StartsWith("- ")) == 1 && some16.Any(x => x.Contains("names Rest")) && T.Get(some16, "MET IN PART") == $"1 of 2 at {commit}"
              && T.Get(some16, "STATE") == "open" && T.Get(some16, "CHECKED AT") == commit && Flow.Ready(a, new List<string>()).All(j => j.Role != "follow-up" || j.Target is not ("R0090" or "R0091")),
            "a request that names a file the platform changed is looked at again, the item now met is taken off it, and a request none of whose files changed is left alone");
        some16.RemoveAll(x => x.StartsWith("CHECKED AT")); T.Write(a.Rel("requests/R0090.md"), some16);
        followUpMet = "ALL";
        Flow.Tidy(a);
        var last16 = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j is { Role: "follow-up", Target: "R0090" });
        string all16 = last16 == null ? "" : await ByHand(last16);
        var met16 = T.Read(a.Rel("requests/R0090.md"));
        string lacking16 = Roles.Apply(a, new Job("follow-up", "R0091", "s-opus"), "The guide was changed.\n", a.NewCallDir("follow-up", "R0091", "s-opus"));
        Check(all16 == "ok (met)" && T.Get(met16, "STATE") == "merged" && T.Get(met16, "MET AT") == commit && T.Get(met16, "MET BECAUSE") != null
              && lacking16.StartsWith("unusable") && T.Get(T.Read(a.Rel("requests/R0091.md")), "STATE") == "open",
            "a request the platform now meets in full is closed and says at which commit it was found so, and a reply without its MET line closes nothing");
        // 17. A fault the examiner names is an issue. Nothing is built again until it has been weighed. Weighed as
        // serious, with a piece and a fix, it is sent to that piece's builder, twice at most; then it waits for the owner.
        void Rebuilt17(string name)
        {
            var x = N("tree/extra/first");
            Directory.CreateDirectory(Path.Combine(x.Dir, "versions", name));
            T.Write(Path.Combine(x.Dir, "versions", name, "version.md"), new List<string> { $"VERSION: extra/first/{name}", "BUILT BY: s-codex" });
            x = N("tree/extra/first"); T.Set(x.L, "CHOSEN", $"extra/first/{name}"); x.Set("STATE", "chosen");
        }
        async Task<string> Weigh17() => Flow.Ready(a, new List<string>()).FirstOrDefault(j => j.Role == "triage") is { } weigh ? await ByHand(weigh) : "no triage was ready";
        if (N("tree/extra/first").Live().Count == 0) Rebuilt17("v20");
        int live17 = N("tree/extra/first").Live().Count;
        examinerNames = "extra/first/v8, nosuch AND extra/first (the piece, not extra/v1)";
        string named17 = await ByHand(new Job("examiner", "tree", "s-opus", ""));
        examinerNames = "UNKNOWN";
        string id17 = a.Issues().Last().Id;
        var raised17 = new Issue(a, id17);
        bool onlyRaised17 = named17 == $"ok (1 fault, to be weighed: {id17})" && raised17.State == "found" && raised17.On.SequenceEqual(new[] { "extra/first" })
            && live17 > 0 && N("tree/extra/first").Live().Count == live17 && N("tree/extra/first").State == "chosen";
        (triageWeight, triageAtFault, triageToFix) = ("SERIOUS", "AS NAMED", "Give an empty picture for a maze of one cell.");
        string weighed17 = await Weigh17();
        var sent17 = N("tree/extra/first");
        bool first17 = weighed17.Contains("1 to fix now") && weighed17.Contains($"{id17} is being fixed in extra/first") && sent17.Live().Count == 0 && sent17.State == "bound"
            && sent17.Versions().Any(v => T.Get(v.L, "SUPERSEDED") == $"issue {id17}, round 1") && new Issue(a, id17) is { State: "fix", Rounds: 1, Weight: "serious" };
        string builderTask17 = Roles.Prepare(a, new Job("builder", "tree/extra/first", "s-opus", "v21"), a.NewCallDir("builder", "tree/extra/first", "s-opus")).Message;
        bool shown17 = builderTask17.Contains($"--- issues to fix in this piece ---\n{id17} (serious): a maze of one cell gives no picture\n    TO FIX: Give an empty picture for a maze of one cell.\n    EVIDENCE: evidence/{raised17.Evidence}/evidence.md")
            && builderTask17.Contains($"evidence/{raised17.Evidence}/evidence.md : evidence/{raised17.Evidence}/evidence.md, the evidence for an issue to fix in this piece");
        Rebuilt17("v21");
        string second17 = await ByHand(new Job("examiner", "tree", "s-opus", ""));
        bool back17 = second17.Contains($"still so after a fix: {id17}") && new Issue(a, id17) is { State: "found", Rounds: 1 } && (T.Get(new Issue(a, id17).L, "CHECKED") ?? "").EndsWith("still so");
        string again17 = await Weigh17();
        string againTask17 = T.ReadText(Path.Combine(LastCall("*-triage-*"), "task.md"));
        bool twice17 = again17.Contains("1 to fix now") && N("tree/extra/first").Live().Count == 0 && new Issue(a, id17) is { State: "fix", Rounds: 2 }
            && againTask17.Contains("IT WAS SENT TO BE FIXED 1 time, in extra/first, and was looked at again:");
        Rebuilt17("v22");
        string third17 = await ByHand(new Job("examiner", "tree", "s-opus", ""));
        bool waits17 = new Issue(a, id17).State == "asked" && Flow.Ready(a, new List<string>()).All(j => j.Role != "triage") && N("tree/extra/first").Live().Count == 1 && N("tree/extra/first").State == "chosen";
        Check(onlyRaised17, "a fault the examiner pins on a piece becomes an issue that names the piece, and the piece stays as it is until the issue is weighed; a name that is no piece is passed over");
        Check(first17 && shown17, "an issue weighed as serious, with a piece and a fix, sets that piece's versions aside, and its builder is given the issue, the fix and the evidence");
        Check(back17 && twice17 && third17.Contains($"still so after a fix: {id17}") && waits17,
            "an issue that is still so after its fix is weighed again and sent a second time; still so after that, it waits for the owner and nothing more is built from it");
        // The owner says fix it: the count starts over. When the next examination does not say it is still so, it is gone.
        string owner17 = Owner.DecideIssue(a, id17, "fix", "Try once more.", "Tester");
        bool reset17 = owner17.Contains($"{id17} is being fixed in extra/first") && new Issue(a, id17) is { State: "fix", Rounds: 1 } && T.All(new Issue(a, id17).L, "OWNER SAID").Single().StartsWith("Try once more. (Tester")
            && N("tree/extra/first").Live().Count == 0;
        Rebuilt17("v23");
        examinerSays = "";
        string fourth17 = await ByHand(new Job("examiner", "tree", "s-opus", ""));
        examinerSays = "STILL";
        (triageWeight, triageAtFault, triageToFix) = ("MINOR", "UNKNOWN", "NONE");
        Check(reset17 && fourth17.Contains($"gone: {id17}") && new Issue(a, id17).State == "gone" && (T.Get(new Issue(a, id17).L, "CHECKED") ?? "").EndsWith("gone") && new Issue(a, "I0001").State == "later",
            "the owner had it sent again, which starts the count over; an issue that was sent to be fixed is gone unless the next examination says it is still so, and one kept for later is not");

        // 18. What came out of the first run with nobody answering (archive/runs.md, 2026-12-16). The rest of the check works on a
        // small tree made by hand: zone, which holds x, u and b; u uses x.
        string[] Rows(int n) => new[] { "PLAN:", "| step | call |", "|---|---|" }.Concat(Enumerable.Range(1, n).Select(i => $"| {i} | none |")).ToArray();
        string[] Leaf(string piece, string state, params string[] more) =>
            new[] { $"PIECE: {piece}", $"STATE: {state}", $"PURPOSE: Be {piece}.", $"OFFERS: what {piece} gives" }.Concat(more).Concat(new[] { "SETS: 1 version : a direct table of calls" }).Concat(Rows(6)).ToArray();
        void Version(string key, string name, string by, params string[] more)
        {
            var x = N(key);
            T.Write(x.VersionFile(name), new[] { $"VERSION: {x.Piece}/{name}", $"BUILT BY: {by}" }.Concat(more));
            T.WriteText(Path.Combine(x.CodeDir(name), "Piece.cs"), "// made by hand\n");
        }
        void Chosen(string key, string name) { var x = N(key); T.Set(x.L, "CHOSEN", $"{x.Piece}/{name}"); x.Set("STATE", "chosen"); }
        void State(string key, string state) { var x = N(key); T.Remove(x.L, "STALE BECAUSE"); x.Set("STATE", state); }
        string NewPoint(string raisedBy, string rule, params string[] more)
        {
            string id = a.NewId("P");
            T.Write(a.Rel($"points/{id}/point.md"), new[] { $"POINT: {id}", "ABOUT: Is a zone round?", "FOR: owner", $"RAISED BY: {raisedBy}", $"RULE NOW: {rule}", "STATE: open" }.Concat(more));
            return id;
        }
        string Rewrite(string key, params string[] offers) => Roles.Apply(a, new Job("decomposer", key, "s-opus", "revise"),
            File_($"{key}/spec.md", Leaf(key["tree/".Length..], "draft", new[] { $"OFFERS: {(offers.Length > 0 ? offers[0] : "the same")}" }.Concat(key.EndsWith("/u") ? new[] { "USES: piece zone/x : the base it stands on" } : Array.Empty<string>()).ToArray())
                .Where((l, i) => !(i == 3 && offers.Length > 0)).ToArray())
            + $"NODES: {key}\nLEAVES: {key}\nPOINTS: NONE\n", a.NewCallDir("decomposer", key, "s-opus"));
        N("tree").Set("STATE", "bound");
        Spec("tree/zone", "PIECE: zone", "STATE: bound", "PURPOSE: Hold a zone.", "OFFERS: a zone", "USES: piece zone/x : its base", "USES: piece zone/u : its top", "SETS: 1 version : it is assembled from its pieces");
        Spec("tree/zone/x", Leaf("zone/x", "bound"));
        Spec("tree/zone/u", Leaf("zone/u", "bound", "USES: piece zone/x : the base it stands on"));
        Version("tree/zone/x", "v1", "s-opus", "RAN: built and ran on one zone");
        Chosen("tree/zone/x", "v1");

        // A version its builder says it could not run is not chosen with nothing checked: the comparer runs it first.
        Version("tree/zone/u", "v1", "s-codex", "RAN: NOT RUN: the build was denied access to its output folder");
        State("tree/zone/u", "building");
        Flow.Tidy(a);
        bool unrunWaits = N("tree/zone/u").State == "building" && Flow.Ready(a, new List<string>()).Any(j => j.Role == "comparer" && j.Target == "tree/zone/u");
        Version("tree/zone/u", "v1", "s-codex", "RAN:");
        Flow.Tidy(a);
        bool silentWaits = N("tree/zone/u").State == "building";
        Version("tree/zone/u", "v1", "s-codex", "RAN: built and ran on one zone");
        Flow.Tidy(a);
        Check(unrunWaits && silentWaits && N("tree/zone/u").State == "chosen" && Flow.WasRun(a, new List<string> { "BUILT BY: s-codex" }),
            "a version whose builder says NOT RUN, or says nothing of running it, goes to the comparer before it can be chosen; one that was run is chosen as before");

        // 19. A tool that cannot be called does not stop the run or hold a point.
        a.Seats.RemoveAll(l => l.StartsWith("builder:")); a.Seats.Add("builder: s-far, s-opus");
        Spec("tree/zone/b", Leaf("zone/b", "bound").Select(l => l.StartsWith("SETS:") ? "SETS: 2 versions : it could be read two ways" : l).ToArray());
        var farLog = new StringWriter();
        int farEnd = await Scheduler.Run(a, 8, new HashSet<string> { "builder" }, false, farLog, under: "tree/zone/b");
        var builtB = N("tree/zone/b").Live().Select(v => T.Get(v.L, "BUILT BY")).ToList();
        Check(builtB.Count == 2 && builtB.All(m => m == "s-opus") && a.Calls().Count(c => c.Model == "s-far" && c.Result.StartsWith("failed")) == 1
              && farLog.ToString().Contains("Calls through far cannot run") && farLog.ToString().Contains("The run goes on without it") && farLog.ToString().Contains("Nothing more is ready.") && farEnd == 0,
            "a version whose turn falls to a model that cannot be called is built by the next model in the seat, in the same run, which does not end early");
        a.Seats.RemoveAll(l => l.StartsWith("builder:")); a.Seats.Add("builder: s-opus, s-codex");
        a.Seats.RemoveAll(l => l.StartsWith("pushback:")); a.Seats.Add("pushback: s-small, s-far");
        a.Seats.RemoveAll(l => l.StartsWith("question-writer:")); a.Seats.Add("question-writer: s-opus, s-far");
        var far = new HashSet<string> { "far" };
        string pushed19 = NewPoint("builder on nowhere", "Round.", "ROUTE: ask");
        T.Write(a.Rel($"points/{pushed19}/answers.md"), new[] { "ANSWER 1", "BY: Tester    ON: 2026-01-01", "AS TYPED: square", "RULE AS READ: A zone is square.", "PUSHBACK: s-small ACCEPT", "STATUS: new" });
        string briefed19 = NewPoint("builder on nowhere", "");
        T.WriteText(P(briefed19).BriefFile("s-opus"), "KIND: CHOICE\nFOR THE OWNER\nIs it round?\nRULE: It is round.\n");
        Flow.Tidy(a);
        bool bothWait = P(pushed19).Last!.Status == "new" && P(briefed19).Route == "";
        Flow.Tidy(a, far);
        Check(bothWait && P(pushed19).Last!.Status == "read back" && P(pushed19).RuleNow == "A zone is square." && P(briefed19).Route == "ask" && P(briefed19).RuleNow == "It is round.",
            "an answer is read back, and a question goes to the person, without the pushback and the brief of a model whose tool cannot be called; with the tool up, both are waited for");
        a.Seats.RemoveAll(l => l.StartsWith("pushback:")); a.Seats.Add("pushback: s-small, s-codex");
        a.Seats.RemoveAll(l => l.StartsWith("question-writer:")); a.Seats.Add("question-writer: s-opus, s-codex");

        // 20. How often a spec is written again is limited for each piece that sends it back, not for its life, and
        // overturning the guess Espalier holds writes it again.
        var none = new List<string>();
        for (int i = 0; i < 3; i++) { State("tree/zone/u", "bound"); Flow.SpreadOffer(a, "zone/x", none); }
        bool thrice = N("tree/zone/u").State == "stale" && Flow.TimesStaleFor(N("tree/zone/u"), "zone/x") == 3;
        string kept20 = Rewrite("tree/zone/u");
        bool countKept = Flow.TimesStaleFor(N("tree/zone/u"), "zone/x") == 3;
        State("tree/zone/u", "bound");
        int flags20 = a.Items("flags", "F").Count;
        Flow.SpreadOffer(a, "zone/x", none);
        // The guess Espalier wrote, if it wrote one. Where it did not, the checks below fail and nothing is thrown.
        (string Id, string File, List<string> L) Newest(int before) => a.Items("flags", "F").Count > before ? a.Items("flags", "F").Last() : ("none", "", new List<string>());
        var left20 = Newest(flags20);
        bool leftAsItIs = N("tree/zone/u").State == "bound" && a.Items("flags", "F").Count == flags20 + 1 && T.Get(left20.L, "BY") == "Espalier" && T.Get(left20.L, "ON") == "zone/u" && T.Get(left20.L, "STATE") == "held";
        var other20 = N("tree/zone/u"); T.Add(other20.L, "USES", "piece zone/b : something else"); other20.Save();
        Flow.SpreadOffer(a, "zone/b", none);
        bool otherPiece = N("tree/zone/u").State == "stale" && Flow.TimesStaleFor(N("tree/zone/u"), "zone/b") == 1;
        State("tree/zone/u", "bound");
        try { Owner.Decide(a, true, left20.Id, "overturned", "Tester"); } catch (EspalierError) { }
        bool overturned = N("tree/zone/u").State == "stale" && Flow.TimesStaleFor(N("tree/zone/u"), "zone/x") == 0 && (T.Get(N("tree/zone/u").L, "STALE BECAUSE") ?? "").Contains(left20.Id);
        flags20 = a.Items("flags", "F").Count;
        for (int i = 0; i < 4; i++) { State("tree/zone/u", "bound"); Flow.SpreadOffer(a, "zone/x", none); }
        var held20 = Newest(flags20);
        Rewrite("tree/zone/u");
        Check(thrice && kept20.StartsWith("ok") && countKept && leftAsItIs && otherPiece && overturned
              && held20.Id != left20.Id && T.Get(held20.L, "STATE") == "held" && a.Items("flags", "F").Any(f => f.Id == held20.Id && T.Get(f.L, "STATE") == "superseded"),
            "a spec is left as it is after the same piece has sent it back three times, is still written again for another piece, and is written again when that guess is overturned; the guess ends when the spec is next written");

        // 21. A reply is applied only if what it was given still stands.
        State("tree/zone", "stale"); State("tree/zone/u", "stale");
        var order21 = new List<string>();
        var ready21 = Flow.Ready(a, order21);
        bool aboveFirst = ready21.Any(j => j is { Role: "decomposer", Target: "tree/zone", Variant: "revise" }) && ready21.All(j => j.Target != "tree/zone/u")
                          && order21.Any(n => n.Contains("read again after the stale spec above"));
        State("tree/zone", "bound"); State("tree/zone/u", "bound");
        const string Built = "VERSION: zone/u/v9\nCODE: here\nUSED: NONE\nNOT USED: NONE\nASSUMES: NONE\nFLAGS: NONE\nRAN: built and ran on one zone\n";
        var build21 = new Job("builder", "tree/zone/u", "s-opus", "v30");
        string inTime = a.NewCallDir("builder", "tree/zone/u", "s-opus");
        Roles.Prepare(a, build21, inTime);
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v30"), "Piece.cs"), "// made by hand\n");
        string taken21 = Roles.Apply(a, build21, Built, inTime);
        bool keptWhenSame = taken21 == "ok" && N("tree/zone/u").Live().Any(v => v.Name == "v30");
        var late21 = new Job("builder", "tree/zone/u", "s-opus", "v31");
        string tooLate = a.NewCallDir("builder", "tree/zone/u", "s-opus");
        Roles.Prepare(a, late21, tooLate);
        var bind21 = new Job("binder", "tree/zone/u", "s-codex");
        string bindDir = a.NewCallDir("binder", "tree/zone/u", "s-codex");
        Roles.Prepare(a, bind21, bindDir);
        Rewrite("tree/zone/u");                                      // another call's reply writes the spec meanwhile
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v31"), "Piece.cs"), "// made by hand\n");
        string setAside21 = Roles.Apply(a, late21, Built.Replace("v9", "v31"), tooLate);
        string unbound21 = Roles.Apply(a, bind21, File_("tree/zone/u/binding.md", "USES: platform (each line): bound as written") + "BOUND: 1\nREBOUND: 0\nRESHAPED: 0\nASKED: NONE\nADAPTERS: NONE\nREQUESTS: NONE\n", bindDir);
        Check(aboveFirst && keptWhenSame && setAside21.Contains("set aside") && N("tree/zone/u").Live().Count == 0
              && (T.Get(T.Read(N("tree/zone/u").VersionFile("v31")), "SUPERSEDED") ?? "").Contains("written again while it was being built")
              && unbound21.Contains("set aside") && N("tree/zone/u").State == "draft" && !a.Has("tree/zone/u/binding.md"),
            "a stale spec is read again after the stale spec above it; a version, and a binding, made from a spec that another call wrote again meanwhile are set aside");
        Flow.MarkStale(N("tree/zone/u"), "to try it", "reason A");
        var read21 = new Job("decomposer", "tree/zone/u", "s-opus", "revise");
        string readDir = a.NewCallDir("decomposer", "tree/zone/u", "s-opus");
        Roles.Prepare(a, read21, readDir);
        Flow.MarkStale(N("tree/zone/u"), "", "reason B");
        bool bothKept = T.Get(N("tree/zone/u").L, "STALE BECAUSE") == "reason A; reason B";
        string again21 = Roles.Apply(a, read21, File_("tree/zone/u/spec.md", Leaf("zone/u", "draft", "USES: piece zone/x : the base it stands on")) + "NODES: tree/zone/u\nLEAVES: tree/zone/u\nPOINTS: NONE\n", readDir);
        bool readAgain = again21.Contains("read again for what changed meanwhile: reason B") && N("tree/zone/u").State == "stale" && T.Get(N("tree/zone/u").L, "STALE BECAUSE") == "reason B";
        string staleDir = a.NewCallDir("decomposer", "tree/zone/u", "s-opus");
        Roles.Prepare(a, read21, staleDir);
        Rewrite("tree/zone/u");
        string lost21 = Roles.Apply(a, read21, File_("tree/zone/u/spec.md", Leaf("zone/u", "draft")) + "NODES: tree/zone/u\nLEAVES: tree/zone/u\nPOINTS: NONE\n", staleDir);
        Check(bothKept && readAgain && lost21.Contains("set aside") && N("tree/zone/u").State == "stale" && T.Get(N("tree/zone/u").L, "STALE BECAUSE") == "reason B"
              && N("tree/zone/u").UsesPieces.Contains("zone/x"),
            "a reason that arrives while a spec is being read again is kept and the spec is read again for it; a reading made from a spec another call wrote meanwhile is set aside and made again");

        // 22. A settled answer reaches the spec it was raised on, and is carried down from there.
        State("tree/zone/u", "bound");
        string byComparer = NewPoint("comparer on zone/u", "The top is flat.");
        string task22 = Roles.Prepare(a, new Job("builder", "tree/zone/u", "s-opus", "v40"), a.NewCallDir("builder", "tree/zone/u", "s-opus")).Message;
        Flow.Spread(a, byComparer, "answer 1");
        bool reached = N("tree/zone/u").State == "stale" && (T.Get(N("tree/zone/u").L, "STALE BECAUSE") ?? "").Contains(byComparer) && !N("tree/zone/u").RestsOn.Contains(byComparer);
        Version("tree/zone/u", "v41", "s-opus", "RAN: built and ran on one zone");
        Chosen("tree/zone/u", "v41");
        Flow.Settled(a, P(byComparer), "answer 2");
        bool chosenStands = N("tree/zone/u").State == "chosen";
        var parked22 = N("tree/zone/u"); T.Remove(parked22.L, "CHOSEN"); parked22.Set("STATE", "compared");
        Flow.Settled(a, P(byComparer), "answer 2");
        bool waitedForIt = N("tree/zone/u").State == "stale";
        State("tree", "bound");
        string byExaminer = NewPoint("examiner on maze", "A zone of one cell is refused.");
        Flow.Settled(a, P(byExaminer), "answer 1");
        bool fromTheTop = N("tree").State == "stale" && (T.Get(N("tree").L, "STALE BECAUSE") ?? "").Contains("the examiner raised it");
        State("tree", "bound");
        Check(task22.Contains("The top is flat.") && task22.Contains("was settled after the spec was written") && reached && chosenStands && waitedForIt && fromTheTop,
            "a point raised on a piece after its spec was written is given to its builder; when its rule changes the spec is read again; settled as proposed, it moves a comparison that waited for it, and what the examiner raised is read in from the application's spec");
        // What another piece offers must change: the piece that says so cannot write that piece's spec, so the spec above is read.
        State("tree/zone", "bound"); State("tree/zone/u", "bound");
        string byDecomposer = NewPoint("decomposer on zone/u", "The top is wide.");
        Flow.Spread(a, byDecomposer, "answer 1");
        bool itsOwnOnly = N("tree/zone/u").State == "bound" && !a.RestsOn(N("tree/zone/u")).Contains(byDecomposer);
        string interrupt = NewPoint("decomposer on zone/u", "The base gives its height too.", "INTERRUPT: yes");
        string interruptFile = a.Rel($"points/{interrupt}/point.md");
        var interruptLines = T.Read(interruptFile);
        bool Leads() => Board.Write(a, new List<Job>(), Array.Empty<Job>(), new List<string>()).Contains($"- **{interrupt}**");
        bool leadsOpen = Leads();
        T.Write(interruptFile, interruptLines.Append("ROUTE: decided"));
        bool leadsDecided = Leads();
        T.Write(interruptFile, interruptLines);
        Check(leadsOpen && !leadsDecided, "the board leads with an interrupt that is open, and not with one that was decided as a detail");
        Flow.Settled(a, P(interrupt), "answer 1");
        bool aboveReads = N("tree/zone").State == "stale" && (T.Get(N("tree/zone").L, "STALE BECAUSE") ?? "").Contains(interrupt) && N("tree/zone/u").State == "bound";
        State("tree/zone/u", "stale");
        bool waitsAbove = Flow.Ready(a, new List<string>()).All(j => j.Target != "tree/zone/u");
        T.Write(Path.Combine(a.NewCallDir("decomposer", "tree/zone", "s-opus"), "call.md"), new[] { "ROLE: decomposer", "TARGET: tree/zone", "MODEL: s-opus", "VARIANT: revise", "RESULT: unusable: the reply was empty" });
        T.Write(Path.Combine(a.NewCallDir("decomposer", "tree/zone", "s-opus"), "call.md"), new[] { "ROLE: decomposer", "TARGET: tree/zone", "MODEL: s-opus", "VARIANT: revise", "RESULT: unusable: the reply was empty" });
        bool notForEver = Flow.Ready(a, new List<string>()).Any(j => j is { Role: "decomposer", Target: "tree/zone/u", Variant: "revise" });
        Check(itsOwnOnly && aboveReads && waitsAbove && notForEver,
            "a point the decomposer raised reaches only the specs it named it in; a settled interrupt has the spec above the piece that raised it read again; a stale spec does not wait on a reading above it that stopped after two tries");
        State("tree/zone", "bound"); State("tree/zone/u", "bound");
        Spec("tree/zone/u/k", Leaf("zone/u/k", "bound"));
        Flow.MarkStale(N("tree/zone"), "to try it", $"{byExaminer} answer 1");
        State("tree/zone/u", "bound");
        var down22 = new Job("decomposer", "tree/zone", "s-opus", "revise");
        string downDir = a.NewCallDir("decomposer", "tree/zone", "s-opus");
        Roles.Prepare(a, down22, downDir);
        string carried22 = Roles.Apply(a, down22,
            File_("tree/zone/spec.md", "PIECE: zone", "PURPOSE: Hold a zone.", "OFFERS: a zone", "USES: piece zone/x : its base", "USES: piece zone/u : its top", $"RESTS ON: {byExaminer} : a zone of one cell is refused", "SETS: 1 version : it is assembled from its pieces")
            + File_("tree/zone/u/spec.md", Leaf("zone/u", "draft", "USES: piece zone/x : the base it stands on", "USES: piece zone/u/k : its key", $"RESTS ON: {byExaminer} : a zone of one cell is refused"))
            + "NODES: tree/zone, tree/zone/u\nLEAVES: NONE\nPOINTS: NONE\n", downDir);
        var next22 = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j is { Role: "decomposer", Target: "tree/zone/u" });
        string nextTask22 = next22 == null ? "" : Roles.Prepare(a, next22, a.NewCallDir("decomposer", "tree/zone/u", "s-opus")).Message;
        Check(carried22.Contains("1 below it to be read again in turn") && N("tree/zone/u").State == "stale" && (T.Get(N("tree/zone/u").L, "STALE BECAUSE") ?? "").Contains(Roles.FromAbove)
              && next22 is { Variant: "revise" } && nextTask22.Contains("It was written again by the reading of the spec above it") && nextTask22.Contains("STANDS:"),
            "a spec with pieces of its own that the reading above it wrote again is read again in turn, so that a change is carried down level by level");
        Rewrite("tree/zone/u");
        State("tree/zone/u", "building"); State("tree/zone/u/k", "chosen");
        Version("tree/zone/u", "v50", "s-opus", "RAN: built and ran on one zone");
        string decided22 = Roles.Apply(a, new Job("comparer", "tree/zone/u", "s-codex"),
            File_("evidence/NEW-1/evidence.md", "The only version spells the key two ways.") + File_("points/NEW-2/point.md", "POINT: NEW-2", "ABOUT: How is the key spelled?", "LEVEL: detail", "PROPOSED: In lower case.")
            + "EVIDENCE: NEW-1\nINPUTS: 0 real, 1 generated\nDIFFERENCE: BUG: 1: two spellings\nFORWARD: NONE\nPOINTS: NEW-2\n", a.NewCallDir("comparer", "tree/zone/u", "s-codex"));
        Check(decided22.Contains("it is built again") && !decided22.Contains("a person is asked") && N("tree/zone/u").State == "bound" && N("tree/zone/u").Live().Count == 0,
            "a comparison that sends nothing forward and raises only a detail it decided asks nobody, so the piece is built again and does not wait for the owner");

        // 23. A fault found in a piece from above goes back to that piece.
        State("tree/zone", "building"); State("tree/zone/u", "bound");
        string Below(string v) => Roles.Apply(a, new Job("comparer", "tree/zone", "s-codex"),
            File_("evidence/NEW-1/evidence.md", "A click takes 100 seconds, nearly all of it in zone/x.")
            + $"EVIDENCE: NEW-1\nINPUTS: 0 real, 1 generated\nDIFFERENCE: BUG: 1: too slow\nFAULT IN: `zone/x/{v}` (the base): one search for each link\nFAULT IN: nosuch: nothing\nFAULT IN: extra/first: it is not under zone, and zone does not use it\nFORWARD: NONE\nPOINTS: NONE\n",
            a.NewCallDir("comparer", "tree/zone", "s-codex"));
        int elsewhere23 = N("tree/extra/first").Live().Count;
        string first23 = Below("v1");
        var sent23 = N("tree/zone/x");
        bool sentDown = first23.Contains("it is built again after zone/x") && sent23.State == "bound" && sent23.Live().Count == 0 && (T.Get(sent23.L, "FAULTS") ?? "").StartsWith("E")
                        && (T.Get(T.Read(sent23.VersionFile("v1")), "SUPERSEDED") ?? "").StartsWith(Flow.FoundFromAbove) && N("tree/zone").State == "building";
        string shown23 = Roles.Prepare(a, new Job("builder", "tree/zone/x", "s-opus", "v2"), a.NewCallDir("builder", "tree/zone/x", "s-opus")).Message;
        Version("tree/zone/x", "v2", "s-opus", "RAN: built and ran on one zone"); Chosen("tree/zone/x", "v2"); State("tree/zone", "building");
        string second23 = Below("v2");
        Version("tree/zone/x", "v3", "s-opus", "RAN: built and ran on one zone"); Chosen("tree/zone/x", "v3"); State("tree/zone", "building");
        string third23 = Below("v3");
        Check(sentDown && shown23.Contains($"evidence/{T.Get(sent23.L, "FAULTS")}/evidence.md") && shown23.Contains("WHAT WAS FOUND WRONG") && second23.Contains("after zone/x")
              && !third23.Contains("after zone/x") && N("tree/zone/x").State == "chosen" && N("tree/zone/x").Live().Count == 1
              && elsewhere23 > 0 && N("tree/extra/first").Live().Count == elsewhere23,
            "a fault the comparer pins on a piece below the one it compared sends that piece back to its builders with the evidence, twice at most, and the piece compared is built again after it; a piece it neither holds nor uses is left alone");
        State("tree/zone/u", "bound");
        // zone/b is chosen too, and is not a piece that zone/u uses: a report on it from zone/u's builder is passed over.
        Chosen("tree/zone/b", N("tree/zone/b").Live()[0].Name);
        string Reports(string v) => Roles.Apply(a, new Job("builder", "tree/zone/u", "s-opus", v),
            Built.Replace("v9", v).Replace("RAN:", "FAULT IN: zone/x (chosen): its project names a folder that is not there\nFAULT IN: zone/b: it is not one this piece uses\nRAN:"), a.NewCallDir("builder", "tree/zone/u", "s-opus"));
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v60"), "Piece.cs"), "// made by hand\n");
        string told23 = Reports("v60");
        var asked23 = N("tree/zone/x");
        var look23 = Flow.Ready(a, new List<string>()).FirstOrDefault(j => j is { Role: "comparer", Target: "tree/zone/x" });
        string lookDir = a.NewCallDir("comparer", "tree/zone/x", "s-codex");
        string lookTask23 = look23 == null ? "" : Roles.Prepare(a, look23, lookDir).Message;
        bool reported = told23.Contains("a fault reported in zone/x") && !told23.Contains("zone/b") && asked23.State == "chosen" && T.All(asked23.L, Flow.Questioned).Count == 1
                        && T.All(asked23.L, Flow.Questioned)[0].StartsWith("zone/x/v3 : zone/u/v60 : its project names") && lookTask23.Contains("what a piece that uses it reported") && lookTask23.Contains("its project names a folder that is not there");
        string stood23 = Roles.Apply(a, new Job("comparer", "tree/zone/x", "s-codex"),
            File_("evidence/NEW-1/evidence.md", "Built and ran zone/x/v3 alone. The folder is there.") + "EVIDENCE: NEW-1\nINPUTS: 0 real, 1 generated\nDIFFERENCE: NONE\nFORWARD: zone/x/v3\nPOINTS: NONE\n", lookDir);
        var after23 = N("tree/zone/x");
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v61"), "Piece.cs"), "// made by hand\n");
        string again23 = Reports("v61");
        Check(reported && stood23.Contains("the version reported on stands") && after23.State == "chosen" && after23.Chosen == "zone/x/v3" && T.All(after23.L, Flow.Stood).Contains("zone/x/v3")
              && T.All(after23.L, Flow.Questioned).Count == 0 && N("tree/zone/u").Live().Any(v => v.Name == "v60") && again23 == "ok" && T.All(N("tree/zone/x").L, Flow.Questioned).Count == 0
              && Flow.Ready(a, new List<string>()).All(j => !(j.Role == "comparer" && j.Target == "tree/zone/x")),
            "a fault a builder reports in the chosen version of a piece it uses is looked at by the comparer, with the report, while the version stays chosen; a version that stood is not looked at again on a second report");
        // The comparer looks at a reported version and asks a person instead of deciding: the version stays chosen meanwhile.
        Version("tree/zone/x", "v4", "s-opus", "RAN: built and ran on one zone"); Chosen("tree/zone/x", "v4");
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v62"), "Piece.cs"), "// made by hand\n");
        Reports("v62");
        bool reportedAgain = T.All(N("tree/zone/x").L, Flow.Questioned).Any(q => q.StartsWith("zone/x/v4 : zone/u/v62"));
        string unsure23 = Roles.Apply(a, new Job("comparer", "tree/zone/x", "s-codex"),
            File_("evidence/NEW-1/evidence.md", "The folder is there on one machine and not on another.") + File_("points/NEW-2/point.md", "ABOUT: Should the folder be there at all?", "", "(a) Yes.", "(b) No.")
            + "EVIDENCE: NEW-1\nINPUTS: 0 real, 1 generated\nDIFFERENCE: NONE\nFORWARD: NONE\nPOINTS: NEW-2\n", a.NewCallDir("comparer", "tree/zone/x", "s-codex"));
        Check(reportedAgain && unsure23.Contains("a person is asked") && N("tree/zone/x").State == "chosen" && N("tree/zone/x").Chosen == "zone/x/v4" && N("tree/zone/x").Live().Count == 2,
            "where the comparer, looking at a reported version, asks a person instead of deciding, the version stays chosen and nothing built on it moves");

        // 24. The architect comes before the outfitter, and the seat it names on a point is kept.
        var home2 = Path.Combine(tmp, "second");
        var dir2 = Path.Combine(home2, App.StateFolder);
        T.Write(Path.Combine(dir2, "app.md"), new[] { "APP: second", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir2, "description.md"), new[] { "A second tool." });
        T.Write(Path.Combine(dir2, "roles.md"), new[] { "owner: Tester", "cataloger: s-opus", "framer: s-opus", "surveyor: s-opus", "decomposer: s-opus", "hold: cataloger" });
        T.Write(Path.Combine(dir2, "frame.md"), new[] { "# Frame", "1. STATED: It is a second tool." });
        T.Write(Path.Combine(dir2, "survey.md"), new[] { "A second tool: EXISTS, Lib.Grid" });
        var b = new App(espalier, home2);
        var notes24 = new List<string>();
        var first24 = Flow.Ready(b, notes24);
        bool architectFirst = first24.Any(j => j.Role == "architect") && first24.All(j => j.Role is not ("outfitter" or "decomposer")) && notes24.Any(n => n.Contains("once the architecture says how it is delivered"));
        T.Write(Path.Combine(dir2, "architecture.md"), new[] { "ARCHITECTURE: second" });
        notes24 = new List<string>();
        var then24 = Flow.Ready(b, notes24);
        bool outfitNext = then24.Any(j => j.Role == "outfitter") && then24.All(j => j.Role is not ("architect" or "decomposer")) && notes24.Any(n => n.Contains("with the architecture and the survey in hand"));
        string seats24 = Roles.Apply(a, new Job("architect", "app", "s-opus"), File_("architecture.md", "ARCHITECTURE: maze")
            + File_("points/NEW-1/point.md", "ABOUT: Which targets is it delivered to?", "FOR: owner", "", "(a) A page in a browser.", "(b) A console program.")
            + File_("points/NEW-2/point.md", "ABOUT: Which architecture does the page follow?", "", "(a) Layered.", "(b) Client and server.")
            + "SYSTEMS: 2\nFORMS: NONE\nPOINTS: NEW-1, NEW-2\n", a.NewCallDir("architect", "app", "s-opus"));
        var raised24 = a.Points().Where(p => p.RaisedByRole == "architect").TakeLast(2).ToList();
        Check(architectFirst && outfitNext && seats24.StartsWith("ok (2 points raised") && raised24.Count == 2 && raised24[0].For == "owner" && raised24[1].For == "tech-lead",
            "with a frame and a survey the architecture is written before the outfit, and the outfit before the breakdown; a point the architect names the owner on stays the owner's, and its others go to the tech-lead seat");

        // 25. The page draws the parts that run on their own and what passes at the top level, and a point is a question.
        var drawn25 = Architecture.Parse(new[]
        {
            "## Flows", "EXTERNAL: player : whoever asks", "FLOW: player -> maze : a size", "FLOW: maze -> player : a picture", "FLOW: core -> screen : compiled in",
            "## Parts", "PART: core : the steps, inside whatever holds them", "PART: screen : the page",
            "## Layers", "LAYER: model : (core) the cells", "LAYER: view : (screen) what is drawn",
            "## Systems", "SYSTEM: grid : LAYER model : the cells", "SYSTEM: draw : LAYER view : the picture",
            "## Other shapes", "SHAPE: one part : everything in the page", "PART: page : all of it", "LAYER: all : everything", "SYSTEM: maze : LAYER all : cells and picture",
        });
        string outside25 = Architecture.Context(drawn25.Proposed, "maze"), inside25 = Architecture.Svg(drawn25.Proposed);
        Check(drawn25.Proposed.Parts.SequenceEqual(new[] { "core", "screen" }) && drawn25.Proposed.PartOf["model"] == "core" && drawn25.Proposed.PartOf["view"] == "screen"
              && drawn25.Others.Count == 1 && drawn25.Others[0].PartOf["all"] == "page" && outside25.Split("<line").Length == 3 && outside25.Contains(">a size</tspan>")
              && inside25.Contains("runs on its own: core") && inside25.Contains("runs on its own: screen") && inside25.Split("stroke-dasharray=\"7 5\"").Length == 3,
            "the page draws what passes between the application and what is outside it when a flow names the application, and outlines each part that runs on its own around its layers");
        T.WriteText(Path.Combine(N("tree/zone/u").CodeDir("v70"), "Piece.cs"), "// made by hand\n");
        Roles.Apply(a, new Job("builder", "tree/zone/u", "s-opus", "v70"),
            File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: tree/zone/u", "", "How tall is the top of a zone?") + File_("points/NEW-2/point.md", "POINT: NEW-2", "ABOUT: tree/zone/u") + Built.Replace("v9", "v70"),
            a.NewCallDir("builder", "tree/zone/u", "s-opus"));
        var named25 = a.Points().TakeLast(2).ToList();
        Roles.Apply(a, new Job("question-writer", named25[1].Id, "s-opus"), "KIND: CHOICE\nFOR THE OWNER\nHow wide is the top of a zone?\nA: one cell\nRULE: One cell.\n", a.NewCallDir("question-writer", named25[1].Id, "s-opus"));
        Check(named25[0].About == "How tall is the top of a zone?" && named25[1].About == "tree/zone/u" && P(named25[1].Id).About == "How wide is the top of a zone?",
            "a point whose question line holds only the path of a piece takes its question from its own first sentence, or from the first brief written for it");

        // 26. The Antigravity CLI's call, as far as it can be checked without the tool: its arguments, the line it is sent,
        // and what is read from what it writes. The events below are the ones the tool's documentation shows, except the
        // one that ends in an error, which is made up from the fields the documentation names.
        var agyRoot = Path.Combine(tmp, "agy");
        T.Write(Path.Combine(agyRoot, "machine.md"), new[] { "AGY MODE: auto", "| name | via | id | tools | limit |", "|---|---|---|---|---|", "| g | agy | gemini-x | yes | 60 |", "| g-own | agy | default | yes | 60 |" });
        var agyMachine = new Machine(agyRoot);
        string withTools = string.Join(" ", Callers.AgyArgs(agyMachine, agyMachine.Models["g"], true));
        string replyOnly = string.Join(" ", Callers.AgyArgs(agyMachine, agyMachine.Models["g-own"], false));
        T.Write(Path.Combine(agyRoot, "machine.md"), new[] { "AGY MODE: skip-permissions" });
        string approved = string.Join(" ", Callers.AgyArgs(new Machine(agyRoot), agyMachine.Models["g-own"], true));
        Check(withTools == "--input-format stream-json --output-format stream-json --model gemini-x --mode auto"
              && replyOnly == "--input-format stream-json --output-format stream-json"
              && approved == "--input-format stream-json --output-format stream-json --dangerously-skip-permissions",
            "an Antigravity call reads and writes one event to a line, names its model unless the tool is to pick it, and is given machine.md's mode only when it has tools");
        string sent26 = System.Text.Encoding.UTF8.GetString(Callers.AgyInput("The role.\nIts second line.", "The \"message\"."));
        using (var sentDoc = System.Text.Json.JsonDocument.Parse(sent26))
            Check(sent26.EndsWith('\n') && sent26.TrimEnd('\n').IndexOf('\n') < 0 && sentDoc.RootElement.GetProperty("event").GetString() == "user"
                  && sentDoc.RootElement.GetProperty("message").GetProperty("content").GetString() == "The role.\nIts second line.\nThe \"message\".",
                "the role and the message go to it as one line on standard input, the role first");
        var events26 = new[]
        {
            """{"event":"init","conversation_id":"c3b6","init":{"cwd":"/home/user/project","tools":["ask_permission","run_command","write_to_file"],"permission_mode":"request-review"}}""",
            """{"event":"step_update","step_update":{"conversation_id":"c3b6","step_index":0,"state":"DONE","step_type":"user_input"}}""",
            """{"event":"step_update","step_update":{"conversation_id":"c3b6","step_index":2,"state":"ACTIVE","step_type":"agent_response","text_delta":"apple"}}""",
            """{"event":"step_update","step_update":{"conversation_id":"c3b6","step_index":2,"state":"DONE","step_type":"agent_response","text_delta":"\n","duration_seconds":1.17,"usage":{"input_tokens":30384,"output_tokens":4,"total_tokens":30388}}}""",
            """{"event":"result","result":{"conversation_id":"c3b6","status":"SUCCESS","response":"apple\n","duration_seconds":1.43,"num_turns":1,"usage":{"input_tokens":30384,"output_tokens":4,"total_tokens":30388}}}""",
        };
        var whole26 = Callers.ReadAgy(events26);
        var cutOff26 = Callers.ReadAgy(events26.Take(4));
        var error26 = Callers.ReadAgy(events26.Take(2).Append("""{"event":"result","result":{"conversation_id":"c3b6","status":"ERROR","error":"quota exhausted","num_turns":1}}"""));
        Check(whole26.Reply == "apple\n" && !whole26.Failed && whole26.Note == "status=SUCCESS turns=1 permission=request-review"
              && cutOff26.Reply == "" && cutOff26.Text == "apple\n" && !cutOff26.Failed
              && error26.Failed && error26.Reply == "" && error26.Note == "status=ERROR turns=1 permission=request-review error=quota exhausted",
            "its reply is the response of the last result it wrote, a call that was cut off keeps the text written so far, and a turn that ended in an error with no response counts as the tool failing");

        // machine.md goes with Espalier to other computers, where a path in it may lead nowhere.
        string toolDir26 = Path.Combine(tmp, "tools26", "tool-1.2");
        T.Write(Path.Combine(toolDir26, "codex.exe"), new[] { "" });
        T.Write(Path.Combine(agyRoot, "machine.md"), new[] { $"CODEX: {tmp.Replace('\\', '/')}/tools26/tool-*/codex.exe", "GIT: C:/no-such-folder/tool-*/git.exe", "AGY: ~/no-such-folder/agy.exe" });
        var paths26 = new Machine(agyRoot);
        Check(File.Exists(Callers.Exe(paths26, "CODEX", "codex")) && Callers.Exe(paths26, "CODEX", "codex").Contains("tool-1.2")
              && File.Exists(Callers.Exe(paths26, "GIT", "git")) && !Callers.Exe(paths26, "AGY", "no-such-tool").Contains('~'),
            "a tool is found by the path machine.md gives, by its usual name where that path is not on this computer, and ~ is the person's own folder");

        // Codex says that it is over its limit in its own events, and by then the model may have said something and left
        // files. The lines below are cut down from a call that met its limit after eight steps.
        var began26 = new[]
        {
            """{"type":"thread.started","thread_id":"01a2"}""",
            """{"type":"item.completed","item":{"id":"item_0","type":"agent_message","text":"I will read the spec first."}}""",
            """{"type":"item.completed","item":{"id":"item_1","type":"command_execution","exit_code":0}}""",
            """{"type":"error","message":"Reconnecting"}""",
        };
        var limited26 = Callers.ReadCodex(began26.Append("""{"type":"turn.failed","error":{"message":"You've hit your usage limit."}}"""));
        var went26 = Callers.ReadCodex(began26.Append("""{"type":"turn.completed","usage":{"input_tokens":1}}"""));
        Check(limited26.Error == "You've hit your usage limit." && limited26.Items == 2 && limited26.Text == "I will read the spec first." && went26.Error == "" && went26.Items == 2,
            "a Codex turn that failed is told from one that got over an error and went on");
        var codexJob26 = new Job("surveyor", "app", "s-opus");
        string codexDir26 = b.NewCallDir("surveyor", "app", "s-opus");
        string limit26 = Scheduler.Finish(b, codexJob26, codexDir26, new CallResult(1, 24, "", "items=2 error=" + limited26.Error) { ToolFailed = true });
        Check(limit26.StartsWith("failed") && limit26.Contains("usage limit"), "a call that met its tool's limit partway is the tool failing, and not a try of the call");

        // 27. A local model's reasoning is not its reply. The first reply below is what one local model printed on
        // this machine: its reasoning, then a closing tag it had never opened, then the word it was asked for.
        string printed27 = "The user asks me to reply with the single word \"READY\" and nothing else.\n</think>\n\nREADY\n\n";
        string withFile27 = "I will write one file.\n</think>\n=== FILE: a.cs ===\nvar end = \"</think>\";\n=== END FILE ===\nVERSION: v1\n";
        Check(T.Clean(printed27, local: true) == "READY\n" && T.Clean(printed27) == printed27.TrimEnd('\n') + "\n"
              && T.Clean(withFile27, local: true) == withFile27[withFile27.IndexOf("=== FILE")..]
              && T.Clean("<think>Short.</think>\nREADY\n") == "READY\n" && T.Clean("thought<channel|>READY") == "READY\n",
            "what a local model prints before the closing tag of its reasoning is dropped, down to the first such tag, and a reply from any other model keeps the tag");

        // 28. A model without tools mends too. It cannot open the version it starts from, so it is given that code.
        // Cells' chosen version is of its second spec, so that spec's builder mends it; the small model is given its code.
        string smallMend28 = Roles.Prepare(a, new Job("builder", "tree/grid/cells/alt-2", "s-small", "v9"), a.NewCallDir("builder", "tree/grid/cells/alt-2", "s-small")).Message;
        string from28 = Regex.Match(smallMend28, @"REPLACES: (grid/cells/(?:alt-\d+/)?v\d+)\n").Groups[1].Value;
        Check(from28.Length > 0 && smallMend28.Contains($"--- the code of {from28}, the version this one replaces ---\n=== Piece.cs ===\n// scripted"),
            "a model without tools is given the code of the version it mends in its message");

        // 29. Issues. A park of two pieces and a yard, made by hand, all built. What triage may say of an issue, and
        // what follows from each.
        Spec("tree/park", "PIECE: park", "STATE: bound", "PURPOSE: Hold a park.", "OFFERS: a park", "USES: piece park/gate : its way in", "USES: piece park/path : its way through",
            "SETS: 1 version : it is assembled from its pieces");
        Spec("tree/park/gate", Leaf("park/gate", "bound"));
        Spec("tree/park/path", Leaf("park/path", "bound"));
        Spec("tree/yard", Leaf("yard", "bound"));
        foreach (string k in new[] { "tree/park/gate", "tree/park/path", "tree/yard", "tree/park" }) { Version(k, "v1", "s-opus", "RAN: built and ran on one park"); Chosen(k, "v1"); }
        N("tree/park").Set(Flow.Tried, "park/v1 E0001 faults 0");
        N("tree/yard").Set(Flow.Tried, "yard/v1 E0001 faults 0");
        Issue Found29(string about, params string[] on) => a.NewIssue(about, "examiner on maze", on.Length > 0 ? on[0] : "UNKNOWN", on, "maze/v9", "E0001");
        Issue Now29(Issue i) => new(a, i.Id);
        string Weigh29(params string[] said) => Roles.Apply(a, new Job("triage", "app", "s-opus", "by-hand"), string.Join("\n", said) + "\n", a.NewCallDir("triage", "app", "s-opus"));
        string Said29(Issue i, string weight, string at = "UNKNOWN", string fix = "NONE", string more = "") => $"ISSUE: {i.Id}\nWEIGHT: {weight}\nAT FAULT: {at}\nTO FIX: {fix}\n{more}BECAUSE: it was weighed by hand\n";

        // Four weights. The first two are fixed now, where a piece and a fix are named. The other two are kept for later.
        var shut = Found29("the gate does not open", "park/gate");
        var slow = Found29("the path is slow", "park/path");
        var bench = Found29("the yard has no bench", "yard");
        var squeak = Found29("the gate squeaks", "park/gate");
        var vague = Found29("something is off");
        var flood = Found29("the path floods", "park/path");
        string weighed29 = Weigh29(Said29(shut, "BLOCKING", "park/gate", "Let the gate open."), Said29(slow, "Serious.", @"C:\app\.espalier\tree\park\path\spec.md"), Said29(bench, "NICE TO HAVE", "tree/yard/spec.md", "Add a bench."),
            Said29(squeak, "MINOR", "`park/gate/v1` (the gate)", "Oil the hinge."), Said29(vague, "HEAVY"), Said29(flood, "SERIOUS", "nosuch", "Drain it."), $"LATER ORDER: {squeak.Id}, {bench.Id}");
        var gate29 = N("tree/park/gate");
        Check(weighed29 == $"ok (6 weighed: 1 to fix now, 2 for later, 3 for the owner, 0 merged or dropped; {shut.Id} is being fixed in park/gate, and with it {squeak.Id}, kept for later on the same piece)"
              && Now29(shut) is { State: "fix", Weight: "blocking", Rounds: 1 } && gate29.State == "bound" && gate29.Live().Count == 0
              && T.Get(T.Read(gate29.VersionFile("v1")), "SUPERSEDED") == $"issue {shut.Id}, round 1" && N("tree/park/path").Live().Count == 1 && N("tree/yard").Live().Count == 1,
            "a blocking issue that names a piece and a fix is fixed now: that piece's versions are set aside, and no other piece is touched");
        Check(Now29(slow).On.SequenceEqual(new[] { "park/path" }) && Now29(bench).On.SequenceEqual(new[] { "yard" }),
            "a piece that triage names by the path of its spec is that piece");
        Check(Now29(slow) is { State: "asked", Weight: "serious" } && Now29(flood).State == "asked" && Now29(flood).On.Count == 0 && Now29(vague).State == "asked"
              && (T.Get(Now29(vague).L, "BECAUSE") ?? "").StartsWith("its weight could not be read: HEAVY"),
            "a serious issue with no fix, or with no piece that exists, waits for the owner and builds nothing, and so does one whose weight cannot be read");
        Check(Now29(bench) is { State: "later", Weight: "nice to have", Rank: 2, Rounds: 0 } && T.Get(Now29(bench).L, "TO FIX") == "Add a bench." && new Issue(a, "I0001") is { State: "later", Rank: 4 }
              && Now29(squeak) is { State: "fix", Weight: "minor", Rounds: 1 } && Now29(squeak).On.SequenceEqual(new[] { "park/gate" }),
            "minor and nice to have are kept for later in the order triage gave, with one it did not list after them; one kept for later on a piece that is being fixed goes with it");
        string gateTask29 = Roles.Prepare(a, new Job("builder", "tree/park/gate", "s-opus", "v2"), a.NewCallDir("builder", "tree/park/gate", "s-opus")).Message;
        Check(gateTask29.Contains($"--- issues to fix in this piece ---\n{shut.Id} (blocking): the gate does not open\n    TO FIX: Let the gate open.\n    EVIDENCE: evidence/E0001/evidence.md\n{squeak.Id} (minor): the gate squeaks\n    TO FIX: Oil the hinge.")
              && gateTask29.Contains("Fix all of them in this version") && gateTask29.Contains("REPLACES: park/gate/v1"),
            "the builder of a piece is given every issue that is being fixed in it together, with the version it mends");

        // The same as an open issue: merged into it. The same as one that was fixed: it has come back, and a person is told.
        var stuck = Found29("the gate stays shut", "park/gate");
        var back29 = Found29("the old fault is here again");
        var grey = Found29("the sky is grey");
        string merged29 = Weigh29(Said29(stuck, $"SAME AS {shut.Id}"), Said29(back29, $"same as {id17}."), Said29(grey, "NOT AN ISSUE"));
        string notGiven29 = Weigh29(Said29(bench, "BLOCKING", "yard", "Add two."));
        Check(merged29.StartsWith("ok (3 weighed: 0 to fix now, 0 for later, 1 for the owner, 2 merged or dropped") && Now29(stuck).State == "merged" && T.Get(Now29(stuck).L, "MERGED INTO") == shut.Id
              && T.All(Now29(shut).L, "ALSO SEEN").SequenceEqual(new[] { $"maze/v9 E0001 : the gate stays shut ({stuck.Id})" }) && Now29(shut).State == "fix"
              && Now29(back29).State == "asked" && (T.Get(Now29(back29).L, "BECAUSE") ?? "").StartsWith($"it was said to be the same as {id17}, which is gone.") && Now29(grey).State == "dropped"
              && notGiven29.StartsWith("unusable") && Now29(bench) is { State: "later", Weight: "nice to have" },
            "an issue an open one already covers is merged into it with its evidence; one said to be the same as a fixed issue waits for the owner; one that is no issue is dropped; and an issue that was not waiting to be weighed is not weighed");

        // The rule is wrong, not the code. A rule a role decided is changed and what rests on it is read again. The owner's own rule is theirs.
        string decided29 = NewPoint("builder on yard", "A park opens within a second.", "ROUTE: decided", "LEVEL: detail");
        string owners29 = NewPoint("builder on park", "A park has one gate.");
        var own29 = P(owners29);
        own29.NewAnswer("Tester", "one gate", "current").Put("RULE AS READ", "A park has one gate.");
        own29.SaveAnswers();
        own29.Set("STATE", "answered");
        var tooFast = Found29("the park takes two seconds to open", "yard");
        var twoGates = Found29("the park has two gates", "park");
        string ruled29 = Weigh29(Said29(tooFast, "THE RULE", more: $"NEW RULE: {decided29} : A park opens within five seconds.\n"), Said29(twoGates, "THE RULE", more: $"NEW RULE: {owners29}: A park may have two gates.\n"));
        Check(ruled29.Contains($"{decided29} changed for {tooFast.Id}") && P(decided29).RuleNow == "A park opens within five seconds." && P(decided29).Last is { ByMethod: true, Status: "current" } && P(decided29).Decided
              && Now29(tooFast).State == "dropped" && (T.Get(Now29(tooFast).L, "BECAUSE") ?? "").StartsWith($"the rule was changed, {decided29}: A park opens within five seconds.")
              && P(owners29).RuleNow == "A park has one gate." && P(owners29).Answers.Count == 1 && Now29(twoGates).State == "asked" && T.Get(Now29(twoGates).L, "NEW RULE") == $"{owners29} : A park may have two gates.",
            "where triage says the rule is wrong, a rule a role decided is changed and the issue is closed; a rule the owner answered is left as it is, and the issue waits for them with the wording proposed");

        // A piece with parts is fixed in its spec, which is read again with the issue in hand.
        var apart = Found29("the path does not reach the gate", "park");
        string spec29 = Weigh29(Said29(apart, "SERIOUS", "park", "Have the path end at the gate."));
        Check(spec29.Contains($"{apart.Id} is being fixed in park") && N("tree/park").State == "stale" && N("tree/park").Live().Count == 0 && Now29(apart).State == "fix"
              && T.Get(N("tree/park").L, "STALE BECAUSE") == $"issue {apart.Id}, round 1: the path does not reach the gate To fix: Have the path end at the gate. The evidence is evidence/E0001/evidence.md."
              && Flow.Ready(a, new List<string>()).Any(j => j is { Role: "decomposer", Target: "tree/park", Variant: "revise" }),
            "an issue that names a piece with parts has that piece's spec read again with the issue and its fix in hand, and no part is sent to a builder on its own");

        // A system is tried on its own again after an issue in it was sent to be fixed, and after its spec was written again.
        bool needs29 = Flow.NeedsTrial(N("tree/park"), a.Issues()) && !Flow.NeedsTrial(N("tree/yard"), a.Issues());
        string trial29 = Roles.Apply(a, new Job("examiner", "tree/park", "s-opus"),
            File_("evidence/NEW-1/evidence.md", "Ran the park from a program that prints what it did.") + $"EVIDENCE: NEW-1\nTRIED: 3\nFAULT: park/path: the path is muddy\nSTILL: {squeak.Id}\nGONE: {bench.Id}\nNOT TRIED: NONE\nPOINTS: NONE\n",
            a.NewCallDir("examiner", "tree/park", "s-opus"));
        var muddy = a.Issues().Last();
        Check(needs29 && trial29 == $"ok (1 fault, to be weighed: {muddy.Id}; gone: {shut.Id}, {apart.Id}; still so after a fix: {squeak.Id})"
              && Now29(shut).State == "gone" && Now29(apart).State == "gone" && Now29(squeak) is { State: "found", Rounds: 1 } && Now29(bench).State == "later"
              && muddy.About == "the path is muddy" && T.Get(muddy.L, "FOUND BY") == "examiner on park" && muddy.On.SequenceEqual(new[] { "park/path" })
              && (T.Get(N("tree/park").L, Flow.Tried) ?? "").EndsWith("faults 1"),
            "trying one system closes the issues that were sent to be fixed in it, unless it says one is still so; it cannot close an issue in another system; and its own faults become issues");
        // As a model may write it: the spec again, with the line Espalier keeps copied from the one before.
        string rewritten29 = Roles.Apply(a, new Job("decomposer", "tree/yard", "s-opus", "revise"),
            File_("tree/yard/spec.md", Leaf("yard", "draft", "TRIED: yard/v1 E0001 faults 0")) + "NODES: tree/yard\nLEAVES: tree/yard\nPOINTS: NONE\n", a.NewCallDir("decomposer", "tree/yard", "s-opus"));
        Check(rewritten29.StartsWith("ok") && T.Get(N("tree/yard").L, Flow.Tried) == null && Flow.NeedsTrial(N("tree/yard"), a.Issues()),
            "a system whose spec was written again is tried on its own again, even where the role copied the line that says it was tried");

        // When the work in hand is done, what was kept for later is gone through: the system that holds the most serious one, all at once.
        foreach (var open in a.Issues().Where(i => i.State is "found" or "fix")) open.Set("STATE", "gone");
        Version("tree/park/gate", "v2", "s-opus", "RAN: built and ran on one park"); Chosen("tree/park/gate", "v2");
        Version("tree/yard", "v2", "s-opus", "RAN: built and ran on one yard"); Chosen("tree/yard", "v2");
        Version("tree", "v9", "s-opus"); Chosen("tree", "v9");
        N("tree").Set("EXAMINED", "maze/v9 E0001 faults 0");
        var mud = Found29("the path is muddy after rain", "park/path");
        var rust = Found29("the gate is rusty", "park/gate");
        var weeds = Found29("weeds grow on the path", "park/path");
        Weigh29(Said29(mud, "MINOR", "park/path", "Lay gravel."), Said29(rust, "NICE TO HAVE", "park/gate", "Paint it."), Said29(weeds, "MINOR", "park/path", "Pull them."),
            $"LATER ORDER: {weeds.Id}, {bench.Id}, {mud.Id}, {rust.Id}");
        var pending29 = Found29("not weighed yet");
        string? early29 = Flow.WhenQuiet(a);
        pending29.Set("STATE", "dropped");
        N("tree").Set("EXAMINED", "maze/v8 E0001 faults 0");
        string? unexamined29 = Flow.WhenQuiet(a);
        N("tree").Set("EXAMINED", "maze/v9 E0001 faults 0");
        string? taken29 = Flow.WhenQuiet(a);
        string? second29 = Flow.WhenQuiet(a);
        Check(early29 == null && unexamined29 == null && second29 == null
              && taken29 == $"Nothing more pressing is left, so the issues kept for later in park, yard are taken up, most serious first: {weeds.Id} is being fixed in park/path, and with it {mud.Id}, kept for later on the same piece; {bench.Id} is being fixed in yard; {rust.Id} is being fixed in park/gate."
              && Now29(weeds).State == "fix" && Now29(mud).State == "fix" && Now29(rust).State == "fix" && Now29(bench).State == "fix"
              && N("tree/park/path").Live().Count == 0 && N("tree/park/gate").Live().Count == 0 && N("tree/yard").Live().Count == 0,
            "when nothing more pressing is left, every issue kept for later in the system that holds the most serious one is sent to be fixed, and with them those of the next system; nothing is taken while an issue is unweighed or the application is unexamined");
        foreach (var open in a.Issues().Where(i => i.State == "fix")) open.Set("STATE", "gone");
        Now29(bench).Set("STATE", "later");
        Now29(bench).Set("ROUNDS", "2");
        string? spent29 = Flow.WhenQuiet(a);
        Now29(bench).Set("ROUNDS", "1");
        string? last29 = Flow.WhenQuiet(a);
        Check(spent29 == null && last29 != null && last29.Contains("kept for later in yard") && Now29(bench) is { State: "fix", Rounds: 2 } && Flow.Fix(a, Now29(bench)).Contains("waits for the owner") && Now29(bench).State == "asked",
            "an issue kept for later is taken up twice at most; after that it is left on the list, and sent a third time it waits for the owner");

        // An issue that only a change to the platform can mend waits on the request that asks for that change. Triage is shown
        // the open requests and names one. No run takes the issue up, or sends it along with another, until the request is decided.
        string[] Request29(string id, string what) => new[] { $"REQUEST: {id}", "KIND: missing", $"WHAT: {what}", "WHERE: src/Hinge.cs (Oil)", "WAITING: NONE", "STATE: open", "RAISED BY: binder on tree/park/gate", "", "- In src/Hinge.cs, let a hinge be oiled." };
        T.Write(a.Rel("requests/R0095.md"), Request29("R0095", "Let a hinge be oiled from outside the gate"));
        T.Write(a.Rel("requests/R0096.md"), Request29("R0096", "Let a hinge be greased"));
        var creak = Found29("the gate creaks", "park/gate");
        var loud = Found29("the gate bangs shut", "park/gate");
        var hum = Found29("the gate hums in the wind", "park/gate");
        var drip = Found29("the gate drips", "park/gate");
        string triageTask29 = Roles.Prepare(a, new Job("triage", "app", "s-opus", "by-hand"), a.NewCallDir("triage", "app", "s-opus")).Message;
        string waits29 = Weigh29(Said29(creak, "MINOR", "park/gate", "Oil it once the platform allows.", "WAITS ON: R0095\n"), Said29(loud, "SERIOUS", "park/gate", "Oil it.", "WAITS ON: R0095 (the hinge)\n"),
            Said29(hum, "MINOR", "park/gate", "Tighten it.", "WAITS ON: NONE\n"), Said29(drip, "MINOR", "park/gate", "Grease it.", "WAITS ON: R0096\n"), $"LATER ORDER: {creak.Id}, {drip.Id}, {hum.Id}");
        string board29w = Board.Write(a, new List<Job>(), Array.Empty<Job>(), new List<string>());
        string asks29 = Requests.Build(a);
        Check(triageTask29.Contains("--- the requests to the platform that are open ---") && triageTask29.Contains("R0095 (missing): Let a hinge be oiled from outside the gate")
              && waits29.StartsWith("ok (4 weighed: 0 to fix now, 3 for later, 1 for the owner")
              && Now29(creak) is { State: "later", WaitsOn: "R0095", Held: true } && Now29(loud) is { State: "asked", WaitsOn: "R0095" } && Now29(hum) is { State: "later", WaitsOn: "" }
              && board29w.Contains($"It waits on R0095, a request to the platform, so no run takes it up until that is decided.")
              && board29w.Contains($"    - Issues waiting on it: {creak.Id} (minor): the gate creaks; {loud.Id} (serious): the gate bangs shut")
              && asks29.Contains("An issue found in the application is waiting on these") && asks29.Contains($"- An issue waiting on it: {creak.Id} (minor), the gate creaks"),
            "triage is shown the open requests to the platform and may say an issue waits on one: kept for later it stays there, and serious it waits for the owner; the board and requests.md list the issues waiting on each request");
        string? passed29 = Flow.WhenQuiet(a);
        Check(passed29 == $"Nothing more pressing is left, so the issues kept for later in park are taken up, most serious first: {hum.Id} is being fixed in park/gate."
              && Now29(creak).State == "later" && Now29(drip).State == "later" && Now29(hum).State == "fix",
            "an issue that waits on an open request is passed over when what was kept for later is taken up, and is not sent along with another issue on the same piece");
        hum.Set("STATE", "gone");
        Version("tree/park/gate", "v3", "s-opus", "RAN: built and ran on one park"); Chosen("tree/park/gate", "v3");
        var met29 = T.Read(a.Rel("requests/R0095.md")); T.Set(met29, "STATE", "merged"); T.Write(a.Rel("requests/R0095.md"), met29);
        var declined29 = T.Read(a.Rel("requests/R0096.md")); T.Set(declined29, "STATE", "declined"); T.Write(a.Rel("requests/R0096.md"), declined29);
        Flow.TidyDeclined(a);
        Flow.TidyDeclined(a);
        bool dripAsked29 = Now29(drip) is { State: "asked", WaitsOn: "" } && T.Get(Now29(drip).L, "WAITED ON") == "R0096 declined"
                           && (T.Get(Now29(drip).L, "BECAUSE") ?? "").StartsWith("R0096, the request to the platform it waited on, was declined.");
        Now29(drip).Set("STATE", "later");
        Flow.TidyDeclined(a);
        bool keptAgain29 = Now29(drip).State == "later";
        drip.Set("STATE", "dropped");
        loud.Set("STATE", "dropped");
        string? released29 = Flow.WhenQuiet(a);
        Check(dripAsked29 && keptAgain29 && released29 == $"Nothing more pressing is left, so the issues kept for later in park are taken up, most serious first: {creak.Id} is being fixed in park/gate."
              && Now29(creak) is { State: "fix", Rounds: 1 },
            "once its request is merged the issue is taken up as any other; once it is declined the issue waits for the owner, who can keep it for later again");
        creak.Set("STATE", "gone");
        Version("tree/park/gate", "v4", "s-opus", "RAN: built and ran on one park"); Chosen("tree/park/gate", "v4");
        File.Delete(a.Rel("requests/R0095.md"));
        File.Delete(a.Rel("requests/R0096.md"));

        // A build is kept only when nothing is left to fix. An issue that waits for the owner as serious keeps it from being kept.
        Flow.TidyKept(a);
        var waiting29 = a.Issues().Where(i => i.State == "asked").ToList();
        bool heldBack29 = waiting29.Count > 0 && T.Get(T.Read(N("tree").VersionFile("v9")), Flow.Kept) == null;
        foreach (var i in waiting29) i.Set("STATE", "later");
        // An aim that was missed is not a broken promise. It holds no build back, though it waits for the owner.
        var aimWaits29 = a.NewIssue("Aim 7 of the frame was missed: a walk round the park took an hour", "examiner on maze", "", new List<string>(), "maze/v9", "E0001");
        aimWaits29.Set("AIM", "7");
        aimWaits29.Set("STATE", "asked");
        Flow.TidyKept(a);
        bool keptThen29 = (T.Get(T.Read(N("tree").VersionFile("v9")), Flow.Kept) ?? "").Contains("nothing was left to fix");
        foreach (var i in waiting29) i.Set("STATE", "asked");
        aimWaits29.Set("STATE", "dropped");
        Check(heldBack29 && keptThen29, "an assembled version is not kept while an issue waits for the owner, and is kept once none does, whatever is kept for later and whatever aim was missed");

        // What the owner finds is an issue too, and they decide any issue: fix, later or drop. They accept a build, and they can stop a run.
        string mine29 = Regex.Match(Owner.NewIssue(a, "The bench wobbles.", "yard", "Tester"), @"^I\d{4}").Value;
        bool noSuch29 = false;
        try { Owner.NewIssue(a, "Something.", "nosuch", "Tester"); } catch (EspalierError) { noSuch29 = true; }
        var wobble = new Issue(a, mine29);
        bool raised29 = wobble.State == "found" && wobble.About == "The bench wobbles." && (T.Get(wobble.L, "FOUND BY") ?? "").StartsWith("owner (Tester, ") && wobble.On.SequenceEqual(new[] { "yard" }) && wobble.SeenOn == "maze/v9";
        string later29 = Owner.DecideIssue(a, mine29, "later", "", "Tester");
        bool put29 = new Issue(a, mine29).State == "later";
        string drop29 = Owner.DecideIssue(a, mine29, "drop", "Not worth it.", "Tester");
        string loose29 = Regex.Match(Owner.NewIssue(a, "It feels slow.", null, "Tester"), @"^I\d{4}").Value;
        new Issue(a, loose29).Set("STATE", "later");
        string wanted29 = Owner.DecideIssue(a, loose29, "fix", "It must be quick.", "Tester");
        string weighTask29 = Roles.Prepare(a, new Job("triage", "app", "s-opus", "by-hand"), a.NewCallDir("triage", "app", "s-opus")).Message;
        Check(raised29 && noSuch29 && later29.Contains("kept for later") && put29 && drop29 == $"{mine29}: dropped." && new Issue(a, mine29).State == "dropped"
              && T.All(new Issue(a, mine29).L, "OWNER SAID").Single().StartsWith("Not worth it. (Tester, ")
              && wanted29.Contains("It names no piece yet") && new Issue(a, loose29) is { State: "found", Weight: "serious" }
              && weighTask29.Contains($"{loose29}\n    WHAT: It feels slow.\n    FOUND BY: owner (Tester, ") && weighTask29.Contains("    THE OWNER SAID: It must be quick. (Tester, ") && weighTask29.Contains("    THE OWNER WANTS IT: fixed now"),
            "what the owner finds becomes an issue and is weighed like any other; they can keep one for later or drop it; one they want fixed that names no piece is weighed again, and triage is told what they said");
        new Issue(a, loose29).Set("STATE", "dropped");
        // The owner may give the weight. It stands whatever triage says, and triage may not drop what the owner found.
        string samples29 = Regex.Match(Owner.NewIssue(a, "Offer sample parks to pick from.", null, "Tester", "Nice-to-have"), @"^I\d{4}").Value;
        string doubted29 = Regex.Match(Owner.NewIssue(a, "The gate looks dull.", null, "Tester"), @"^I\d{4}").Value;
        bool badWeight29 = false;
        try { Owner.NewIssue(a, "Something.", null, "Tester", "huge"); } catch (EspalierError) { badWeight29 = true; }
        string ownTask29 = Roles.Prepare(a, new Job("triage", "app", "s-opus", "by-hand"), a.NewCallDir("triage", "app", "s-opus")).Message;
        string own29w = Weigh29(Said29(new Issue(a, samples29), "BLOCKING", "yard", "Ship three sample parks."), Said29(new Issue(a, doubted29), "NOT AN ISSUE"));
        Check(badWeight29 && ownTask29.Contains("    THE OWNER WEIGHS IT: NICE TO HAVE. Keep that weight") && own29w.StartsWith("ok (2 weighed: 0 to fix now, 1 for later, 1 for the owner, 0 merged or dropped")
              && new Issue(a, samples29) is { State: "later", Weight: "nice to have" } && new Issue(a, samples29).On.SequenceEqual(new[] { "yard" }) && T.Get(new Issue(a, samples29).L, "TO FIX") == "Ship three sample parks."
              && new Issue(a, doubted29).State == "asked" && (T.Get(new Issue(a, doubted29).L, "BECAUSE") ?? "").StartsWith("triage sees no issue in it:"),
            "a weight the owner gives an issue stands, and triage adds only where the change goes and what to change; what the owner found is not dropped on a model's word, but waits for them");
        new Issue(a, samples29).Set("STATE", "dropped");
        new Issue(a, doubted29).Set("STATE", "dropped");
        string accepted29 = Owner.Accept(a, null, "Tried by hand.", "Tester");
        bool noVersion29 = false;
        try { Owner.Accept(a, "v77", "", "Tester"); } catch (EspalierError) { noVersion29 = true; }
        var notes29 = new List<string>();
        string board29 = Board.Write(a, Flow.Ready(a, notes29), Array.Empty<Job>(), notes29);
        Check(accepted29.StartsWith("maze/v9: accepted.") && noVersion29 && Flow.LatestKept(a) is { } mark29 && mark29.Version == "maze/v9" && mark29.Why.EndsWith(": by Tester : Tried by hand.")
              && board29.Contains("## A build to try\n\n`maze/v9`, in ") && board29.Contains(". Accepted on ") && board29.Contains($"## Issues waiting on Tester (owner)") && board29.Contains($"### {slow.Id}: the path is slow")
              && board29.Contains($"- `espalier issue {slow.Id} fix \"<what to do>\"`, `espalier issue {slow.Id} later`, or `espalier issue {slow.Id} drop`")
              && board29.Contains($"espalier answer {owners29} \"<the rule as you want it>\"") && T.Read(a.Rel("ledger.md")).Any(l => l.Contains("| owner | Tester | maze/v9 |") && l.Contains("accepted: Tried by hand.")),
            "the owner accepts an assembled version in their own words, which marks it and stops nothing; the board leads with it, and lists each issue that waits for them with what they can say to it");
        string idle29 = Owner.Stop(a, "Tester");
        string asked29;
        using (a.Running()) asked29 = Owner.Stop(a, "Tester");
        bool written29 = File.Exists(a.Rel(Scheduler.StopFile));
        int builds29 = a.Calls().Count(c => c.Role == "builder" && c.Result.StartsWith("ok"));
        int ready29 = Flow.Ready(a, new List<string>()).Count(j => j.Role == "builder");
        var log29 = new StringWriter();
        builderAsksToStop = true;
        // Two calls at a time, and at least three to make: the stop is seen while one of the two is still to be taken.
        await Scheduler.Run(a, 2, new HashSet<string> { "builder" }, false, log29);
        builderAsksToStop = false;
        Check(idle29.StartsWith("No run is going") && asked29.StartsWith("Asked the run to stop") && written29 && ready29 >= 3
              && a.Calls().Count(c => c.Role == "builder" && c.Result.StartsWith("ok")) == builds29 + 2 && log29.ToString().Contains("Stopping, as asked: no new calls will start.")
              && log29.ToString().Contains("Stopped as asked.") && !File.Exists(a.Rel(Scheduler.StopFile)),
            "a run that is asked to stop starts no new call, lets the one that is running finish and be taken, and ends; a stop asked for before a run began does not stop it");

        // A call that cannot be started at all is tried twice and then left, with a note. It was started again for ever.
        var unweighed29 = Found29("one more thing");
        string roleFile29 = Path.Combine(espalier, "method", "roles", "triage.md");
        File.Move(roleFile29, roleFile29 + ".aside");
        var logStart29 = new StringWriter();
        int triages29 = a.Calls().Count(c => c.Role == "triage");
        using (var limit29 = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            await Scheduler.Run(a, 4, new HashSet<string> { "triage" }, false, logStart29, stop: limit29.Token);
        File.Move(roleFile29 + ".aside", roleFile29);
        var couldNot29 = a.Calls().Where(c => c.Role == "triage" && c.Result.StartsWith("unusable: it could not be started: No role file")).ToList();
        Check(couldNot29.Count == 2 && a.Calls().Count(c => c.Role == "triage") == triages29 + 2 && a.Calls().All(c => c.Result != "running") && logStart29.ToString().Contains("Stopped after two tries: triage app") && Now29(unweighed29).State == "found",
            "a call that cannot be started counts as a try: after two it is left, with a note, and the run ends");
        unweighed29.Set("STATE", "dropped");

        // 30. The order of building. Three systems made by hand, one on another: ground, walls on ground, roof on walls.
        // The roof is not built while a system below it, however far below, has not been tried or has an issue unweighed.
        Spec("tree/ground", Leaf("ground", "bound"));
        Spec("tree/walls", Leaf("walls", "bound", "USES: piece ground : what it stands on"));
        Spec("tree/roof", Leaf("roof", "bound", "USES: piece walls : what it rests on"));
        foreach (string k in new[] { "tree/ground", "tree/walls" }) { Version(k, "v1", "s-opus", "RAN: built and ran on one house"); Chosen(k, "v1"); }
        N("tree/walls").Set(Flow.Tried, "walls/v1 E0001 faults 0");
        bool RoofReady(List<string>? says = null) => Flow.Ready(a, says ?? new List<string>()).Any(j => j is { Role: "builder", Target: "tree/roof" });
        var roofWaits = new List<string>();
        bool untried30 = !RoofReady(roofWaits) && roofWaits.Any(n => n.Contains("after ground.")) && Flow.Ready(a, new List<string>()).Any(j => j is { Role: "examiner", Target: "tree/ground" });
        N("tree/ground").Set(Flow.Tried, "ground/v1 E0001 faults 0");
        bool tried30 = RoofReady();
        var crack = a.NewIssue("the ground has a crack", "examiner on ground", "UNKNOWN", Array.Empty<string>(), "ground/v1", "E0001");
        bool unweighed30 = !RoofReady();
        crack.Set("STATE", "later");
        bool weighed30 = RoofReady();
        Check(untried30 && tried30 && unweighed30 && weighed30,
            "a piece is not built while a system below it has not been tried on its own, even one it does not use itself, or while an issue found there is unweighed; a note says which system it waits for");
        // A trial that cannot run is not waited for, and neither is a system that reaches back to the piece.
        var ground30 = N("tree/ground");
        T.Remove(ground30.L, Flow.Tried);
        ground30.Save();
        var failedTrials = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            failedTrials.Add(a.NewCallDir("examiner", "tree/ground", "s-codex"));
            T.Write(Path.Combine(failedTrials[^1], "call.md"), new[] { "ROLE: examiner", "TARGET: tree/ground", "MODEL: s-codex", "VARIANT: ", $"STARTED: {T.Now()}", "RESULT: unusable: no evidence file or no FAULT line" });
        }
        bool cannotTry30 = RoofReady();
        foreach (string d in failedTrials) Directory.Delete(d, true);
        bool canTryAgain30 = !RoofReady();
        ground30 = N("tree/ground");
        T.Add(ground30.L, "USES", "piece roof : shelter for whoever digs");
        ground30.Save();
        bool reachesBack30 = RoofReady();
        ground30 = N("tree/ground");
        ground30.L.RemoveAll(l => l.StartsWith("USES: piece roof"));
        ground30.Set(Flow.Tried, "ground/v1 E0001 faults 0");
        Check(cannotTry30 && canTryAgain30 && reachesBack30,
            "a trial that has failed twice is not waited for, and neither is a system that itself rests on the piece");

        // Changes taken together. A rule changes under a piece that is built and chosen: the change waits on its spec.
        string tall = NewPoint("builder on walls", "Walls are tall.", "ROUTE: decided");
        string white = NewPoint("builder on walls", "Walls are white.", "ROUTE: decided");
        string steep = NewPoint("builder on roof", "The roof is steep.", "ROUTE: decided");
        Flow.Spread(a, tall, "answer 2");
        Flow.Spread(a, white, "answer 1");
        Flow.Spread(a, steep, "answer 1");
        var held30 = N("tree/walls");
        var waitNotes30 = new List<string>();
        Flow.Ready(a, waitNotes30);
        bool waits30 = held30.State == "chosen" && held30.Live().Count == 1 && T.All(held30.L, Flow.Waiting).SequenceEqual(new[] { $"{tall} changed | {tall} answer 2", $"{white} changed | {white} answer 1" })
            && N("tree/roof").State == "stale" && T.Get(N("tree/roof").L, "STALE BECAUSE") == $"{steep} answer 1"
            && waitNotes30.Any(n => n.Contains("1 built piece has a change waiting, taken together when the work in hand is done: walls."));
        Flow.Tidy(a);
        bool stillWaits30 = N("tree/walls").State == "chosen" && T.All(N("tree/walls").L, Flow.Waiting).Count == 2;
        string? took30 = Flow.WhenQuiet(a);
        held30 = N("tree/walls");
        Check(waits30 && stillWaits30 && took30 != null && took30.Contains("This piece is read again, each once for all of its changes: walls.")
              && held30.State == "stale" && held30.Live().Count == 0 && T.Get(held30.L, "STALE BECAUSE") == $"{tall} answer 2; {white} answer 1" && T.All(held30.L, Flow.Waiting).Count == 0
              && T.Get(T.Read(held30.VersionFile("v1")), "SUPERSEDED") == $"{tall} changed",
            "a rule that changes under a piece that is built and chosen waits on its spec, and a piece that is not chosen is read again at once; when the work in hand is done the piece is read again once, for every change that waited");
        Check(quiet4.StartsWith("Nothing waited:") && Owner.Onward(a).StartsWith("Not yet: ") && Owner.Onward(a).Contains("ready to run"),
            "asked to go on when nothing is ready or running, with nothing waiting, it says so; asked while calls are ready, it does nothing");
        // A piece that is set aside for another reason takes its waiting changes at once, so it is still built once.
        string deep = NewPoint("builder on ground", "The ground is dug deep.", "ROUTE: decided");
        Flow.Spread(a, deep, "answer 1");
        bool groundWaits30 = N("tree/ground").State == "chosen" && T.All(N("tree/ground").L, Flow.Waiting).Count == 1;
        Flow.SendBack(a, N("tree/ground"), Flow.FoundFromAbove, "E0001");
        Flow.Tidy(a);
        Check(groundWaits30 && N("tree/ground").State == "stale" && T.Get(N("tree/ground").L, "STALE BECAUSE") == $"{deep} answer 1" && T.All(N("tree/ground").L, Flow.Waiting).Count == 0,
            "a piece with a change waiting that is set aside for another reason is read again at once for that change, before it is built again");

        // 31. A degree is not a promise. An aim is measured and is never a fault, a degree left open is only looked at,
        // and what is tried for an aim that was missed is one of the options kept with it.
        Spec("tree/pond", Leaf("pond", "bound"));
        Version("tree/pond", "v1", "s-opus", "RAN: built and ran on one pond");
        Chosen("tree/pond", "v1");
        string quick31 = NewPoint("framer on app", "The pond fills in about a minute, if it can.", "IF NOT MET: Show how full it is, and let the filling be stopped.", "IF NOT MET: Fill a smaller pond, and say so.");
        string wide31 = NewPoint("framer on app", "A pond up to ten paces wide is drawn at once.", "ROUTE: decided", "IF NOT MET: Draw it in parts.");
        File.AppendAllText(a.Rel("frame.md"), $"\n91. AIM, ANSWERED ({quick31}): The pond fills in about a minute,\n    if it can.\n    - Consequence: a large pond may take longer.\n" +
            $"92. AIM, PROPOSED ({wide31}): A pond up to ten paces wide is drawn at once.\n93. LEFT OPEN: How many ponds a park may hold.\n94. AIM, STATED: \"The fish are counted quickly.\"\n");
        var said31 = a.FrameSentences();
        Check(said31.First(s => s.Number == 91) is { Aim: true, Owners: true, LeftOpen: false, Text: "The pond fills in about a minute, if it can." } && said31.First(s => s.Number == 91).Points.SequenceEqual(new[] { quick31 })
              && said31.First(s => s.Number == 92) is { Aim: true, Owners: false } && said31.First(s => s.Number == 93) is { LeftOpen: true, Aim: false }
              && a.OptionsFor(said31.First(s => s.Number == 91)).SequenceEqual(new[] { "Show how full it is, and let the filling be stopped.", "Fill a smaller pond, and say so." }),
            "a sentence of the frame may be an aim or be left open, and the options kept for when an aim cannot be met are on the point it rests on");
        string Try31(params string[] said) => Roles.Apply(a, new Job("examiner", "tree/pond", "s-opus"),
            File_("evidence/NEW-1/evidence.md", "Filled the pond from a program that prints what it did.") + "EVIDENCE: NEW-1\nTRIED: 2\nFAULT: NONE\n" + string.Join("\n", said) + "\nNOT TRIED: NONE\nPOINTS: NONE\n",
            a.NewCallDir("examiner", "tree/pond", "s-opus"));
        Issue Now31(Issue i) => new(a, i.Id);
        // A boat is built on the pond, five minutes after the pond was.
        Spec("tree/boat", Leaf("boat", "bound", "USES: piece pond : the water it floats on"));
        Version("tree/boat", "v1", "s-opus", "RAN: floated one boat");
        Chosen("tree/boat", "v1");
        File.SetLastWriteTimeUtc(N("tree/pond").VersionFile("v1"), DateTime.UtcNow.AddMinutes(-10));
        File.SetLastWriteTimeUtc(N("tree/boat").VersionFile("v1"), DateTime.UtcNow.AddMinutes(-5));
        int issues31 = a.Issues().Count;
        string first31 = Try31("AIM: 91 MISSED: a pond ten paces wide took 9 minutes to fill", "AIM: 92 missed: it was drawn in two goes", "AIM: 94 MET: 40 fish were counted in a second", "SAW: 93: a park with 300 ponds opened in 4 seconds");
        var slowFill = a.Issues().First(i => i.Aim == "91" && i.Open);
        var twoGoes = a.Issues().First(i => i.Aim == "92" && i.Open);
        var pondRecord = T.Read(N("tree/pond").VersionFile("v1"));
        Check(first31 == $"ok (0 faults, 3 aims measured and 2 missed, to be weighed: {slowFill.Id}, {twoGoes.Id})" && a.Issues().Count == issues31 + 2
              && slowFill is { State: "found", About: "Aim 91 of the frame was missed: a pond ten paces wide took 9 minutes to fill" } && slowFill.On.Count == 0
              && T.All(pondRecord, Flow.Measured).SequenceEqual(new[] { $"91 | missed | a pond ten paces wide took 9 minutes to fill | {slowFill.Evidence}", $"92 | missed | it was drawn in two goes | {slowFill.Evidence}", $"94 | met | 40 fish were counted in a second | {slowFill.Evidence}" })
              && T.All(pondRecord, Flow.Saw).SequenceEqual(new[] { $"93 | a park with 300 ponds opened in 4 seconds | {slowFill.Evidence}" })
              && (T.Get(N("tree/pond").L, Flow.Tried) ?? "").EndsWith("faults 0"),
            "an aim is measured and is no fault: one that was missed becomes one issue to be weighed, and one that was met, and what was seen where a degree is left open, are only written on the record of the version tried");
        // The trial wrote on the record of the pond's version. That is not the pond being built again. In the first run
        // with aims on a model, one such line set aside 53 versions that were built on the version it was written on.
        Flow.Tidy(a);
        Check(N("tree/boat").State == "chosen" && N("tree/boat").Live().Count == 1
              && N("tree/pond").BuiltAt("v1") < N("tree/boat").BuiltAt("v1") && File.GetLastWriteTimeUtc(N("tree/pond").VersionFile("v1")) > N("tree/boat").BuiltAt("v1"),
            "writing what a trial measured on a version's record does not make the version look built again: when it was built is on the record, and what was built on it stands");
        string task31 = Roles.Prepare(a, new Job("triage", "app", "s-opus", "by-hand"), a.NewCallDir("triage", "app", "s-opus")).Message;
        Check(task31.Contains("IT IS AN AIM THAT WAS MISSED, NOT A BROKEN PROMISE: sentence 91 of the frame, the owner's: The pond fills in about a minute, if it can.\n    IF IT CANNOT BE MET, THE OPTIONS KEPT:\n      1. Show how full it is, and let the filling be stopped.\n      2. Fill a smaller pond, and say so.")
              && task31.Contains("sentence 92 of the frame, put in by a role: A pond up to ten paces wide is drawn at once.\n    IF IT CANNOT BE MET, THE OPTIONS KEPT:\n      1. Draw it in parts."),
            "triage is shown what a missed aim says, who set it, and the options that were kept for when it cannot be met");
        string weighed31 = Roles.Apply(a, new Job("triage", "app", "s-opus", "by-hand"),
            $"ISSUE: {slowFill.Id}\nWEIGHT: SERIOUS\nAT FAULT: pond\nTO FIX: Show how full the pond is while it fills.\nOPTION: 1\nBECAUSE: a person waits nine minutes and sees nothing\n\n" +
            $"ISSUE: {twoGoes.Id}\nWEIGHT: SERIOUS\nAT FAULT: pond\nTO FIX: Draw the pond in parts, the near bank first.\nOPTION: 1\nBECAUSE: a wide pond flickers\n", a.NewCallDir("triage", "app", "s-opus"));
        Check(weighed31.StartsWith("ok (2 weighed: 1 to fix now, 0 for later, 1 for the owner") && Now31(slowFill) is { State: "asked", Weight: "serious" } && T.Get(Now31(slowFill).L, "OPTION") == "1"
              && Now31(slowFill).On.SequenceEqual(new[] { "pond" }) && Now31(twoGoes) is { State: "fix", Rounds: 1 } && T.Get(Now31(twoGoes).L, "OPTION") == "1" && N("tree/pond").State == "bound",
            "what is done about a missed aim is one of the kept options: triage takes it for an aim a role set, and an aim the owner set waits for the owner with the option triage would take beside it");
        // What a trial of the whole application measured is shown beside the build to try.
        var kept31 = T.Read(N("tree").VersionFile("v9"));
        T.Add(kept31, Flow.Measured, "91 | missed | a pond ten paces wide took 9 minutes to fill | E0001");
        T.Add(kept31, Flow.Saw, "93 | a park with 300 ponds opened in 4 seconds | E0001");
        T.Write(N("tree").VersionFile("v9"), kept31);
        var notes31 = new List<string>();
        string board31 = Board.Write(a, Flow.Ready(a, notes31), Array.Empty<Job>(), notes31);
        Check(board31.Contains("- It is an aim that was missed, not a broken promise. The aim: The pond fills in about a minute, if it can.") && board31.Contains("- Option 2, kept for when it cannot be met: Fill a smaller pond, and say so.")
              && board31.Contains("- Triage would take: 1") && board31.Contains($"`espalier answer {quick31} "),
            "the board shows an aim that waits for the owner with what it says, the options kept, the one triage would take, and how to change the aim itself");
        Check(board31.Contains("None of it is a fault:\n\n- Aim 91 (The pond fills in about a minute, if it can.): missed. a pond ten paces wide took 9 minutes to fill\n- Left open, 93 (How many ponds a park may hold.): a park with 300 ponds opened in 4 seconds"),
            "beside the build to try, the board gives what was measured against each aim and what was seen where a degree is left open");
        Version("tree/pond", "v2", "s-opus", "RAN: built and ran on one pond");
        Chosen("tree/pond", "v2");
        string second31 = Try31("AIM: 91 MET: a pond ten paces wide filled in 50 seconds", "AIM: 92 MISSED: it was still drawn in two goes");
        Check(second31 == $"ok (0 faults, 2 aims measured and 1 missed; gone: {slowFill.Id}; still so after a fix: {twoGoes.Id})"
              && Now31(slowFill).State == "gone" && Now31(twoGoes) is { State: "found", Rounds: 1 } && T.All(Now31(twoGoes).L, "ALSO SEEN").Count == 1 && a.Issues().Count(i => i.Aim == "92") == 1,
            "an aim that is measured again and met closes its issue, and one still missed after an option was taken is weighed again and stays one issue; neither is closed by going unmentioned");
        // An aim that speaks of two things, of which this trial could measure one.
        Now31(twoGoes).Set("STATE", "later");
        string third31 = Try31("AIM: 92 PART: a pond six paces wide was drawn at once; one ten paces wide was not tried");
        Check(third31 == "ok (0 faults, 1 aim measured in part)" && Now31(twoGoes).State == "later" && T.All(Now31(twoGoes).L, "ALSO SEEN") is { Count: 2 } seen31 && seen31[1].Contains(" : in part: a pond six paces wide")
              && T.All(T.Read(N("tree/pond").VersionFile("v2")), Flow.Measured).Last().StartsWith("92 | measured in part | a pond six paces wide"),
            "an aim that was measured only in part closes no issue and raises none: what was measured is written on the record and on the issue");
        Now31(twoGoes).Set("STATE", "found");
        Flow.Tidy(a);
        var boatIssue = a.Issues().FirstOrDefault(i => i.On.SequenceEqual(new[] { "boat" }) && (T.Get(i.L, "FOUND BY") ?? "") == "Espalier, when pond/v2 was chosen");
        Check(N("tree/boat").State == "chosen" && N("tree/boat").Live().Count == 1 && T.Get(N("tree/pond").L, Node.InSrc) == "pond/v2"
              && boatIssue?.About == "pond/v2 was chosen in place of pond/v1, and its builder did not say what a piece that calls it sees. boat uses pond, and may need to change.",
            "a piece that refers to the src folder of what it is built on is not set aside when that is built again; it is given an issue to weigh, which says where the builder did not say what a caller sees");
        boatIssue?.Set("STATE", "dropped");
        // A version that does not refer to src folders is still set aside, as before src folders were kept.
        var boat31 = N("tree/boat");
        var boatRecord = T.Read(boat31.VersionFile("v1"));
        T.Remove(boatRecord, Node.RefersTo);
        T.Write(boat31.VersionFile("v1"), boatRecord);
        File.SetLastWriteTimeUtc(boat31.VersionFile("v1"), DateTime.UtcNow.AddMinutes(-5));
        Flow.Tidy(a);
        Check(N("tree/boat").State == "bound" && N("tree/boat").Versions().Any(v => T.Get(v.L, "SUPERSEDED") == "pond was built again after it"),
            "a piece built on a numbered version of what it uses is still set aside when that is really built again");
        string shape31 = Roles.Prepare(a, new Job("architect", "app", "s-opus", ""), a.NewCallDir("architect", "app", "s-opus")).Message;
        Check(shape31.Contains("the options kept for when an aim or a limit cannot be met") && shape31.Contains($"{quick31}: The pond fills in about a minute, if it can.\n    1. Show how full it is, and let the filling be stopped.\n    2. Fill a smaller pond, and say so."),
            "the architect is shown the options that are kept, so that it can say which ones its shape would rule out");

        // An issue kept for later may name pieces in more than one system. In the first run of this on a model such an
        // issue was the most serious one: it was never taken, and the two behind it were held back with it.
        foreach (var open in a.Issues().Where(i => i.State is "found" or "fix" or "later")) open.Set("STATE", "dropped");
        Version("tree/boat", "v2", "s-opus", "RAN: floated one boat");
        Chosen("tree/boat", "v2");
        Chosen("tree", "v9");
        N("tree").Set("EXAMINED", "maze/v9 E0001 faults 0");
        var sinks = Found29("the boat sinks when the pond is full", "boat");
        var oars = Found29("the boat has no oars", "boat");
        var lamp = Found29("the yard has no lamp", "yard");
        Weigh29(Said29(sinks, "MINOR", "pond, boat", "Raise the boat's sides, and stop the pond a hand below its bank."), Said29(oars, "NICE TO HAVE", "boat", "Add two oars."),
            Said29(lamp, "MINOR", "yard", "Hang a lamp."), $"LATER ORDER: {sinks.Id}, {lamp.Id}, {oars.Id}");
        string? across31 = Flow.WhenQuiet(a);
        Check(across31 != null && across31.Contains("the issues kept for later in pond, boat, yard are taken up") && Now29(sinks).State == "fix" && Now29(oars).State == "fix" && Now29(lamp).State == "fix"
              && N("tree/pond").Live().Count == 0 && N("tree/boat").Live().Count == 0,
            "the most serious issue kept for later is taken up though it names pieces in more than one system, and with it the others that lie in those systems, and then the next system's");

        // 32. A model that is given text and opens no files. Its builds did not fit: 21 of the 22 offered in the
        // application built so far. It is given the part of the architecture its piece needs, and what a piece it uses
        // has to be called in place of that piece's code.
        var shape32 = new[]
        {
            "ARCHITECTURE: maze", "", "## In short", "A park with a pond.", "", "## Choices", "A pond and not a lake, because a lake needs a shore.", "",
            "## Layers", "LAYER water : what holds water", "LAYER craft : what floats or stands", "",
            "## Systems", "SYSTEM: pond : LAYER water : holds the water", "USES: nothing", "NAMESPACE: Park.Pond", "OFFERS:", "Fill: fills the pond to its bank.", "",
            "SYSTEM: boat : LAYER craft : floats on the pond", "USES: pond", "NAMESPACE: Park.Boat", "OFFERS:", "Float: sets one boat on the water.", "",
            "SYSTEM: yard : LAYER craft : a place to stand", "USES: nothing", "NAMESPACE: Park.Yard", "OFFERS:", "Stand: holds one person.", "",
            "## Words", "bank: the edge of the pond.", "", "## Other shapes", "SHAPE: lake : one water for everything", "SYSTEM: lake : LAYER water : all of it",
        };
        T.Write(a.Rel("architecture.md"), shape32);
        string part32 = Architecture.PartFor(shape32, "boat") ?? "";
        Check(part32.Contains("SYSTEM: boat : LAYER craft") && part32.Contains("NAMESPACE: Park.Pond") && part32.Contains("Fill: fills the pond to its bank.") && part32.Contains("LAYER craft : what floats or stands")
              && part32.Contains("bank: the edge of the pond.") && part32.Contains("A park with a pond.") && part32.StartsWith("ARCHITECTURE: maze")
              && !part32.Contains("yard") && !part32.Contains("## Choices") && !part32.Contains("lake") && Architecture.PartFor(shape32, "shed") == null,
            "the part of the architecture for one system is that system, the systems it may use, the layers, the words and what the application is in short; a system it does not hold gives nothing, so that the whole is given");
        // The pond is built by a model without tools, which lists what the pond has to be called.
        string built32 = Roles.Apply(a, new Job("builder", "tree/pond", "s-small", "v3"),
            File_("code/Pond.cs", "namespace Park.Pond;", "public sealed class Pond { int depth; public bool Fill(int paces) { depth = paces; return true; } }") +
            File_("surface.md", "Pond", "  Fill(int paces) : bool, true when the pond is full") +
            "VERSION: pond/v3\nUSED: NONE\nNOT USED: NONE\nASSUMES: NONE\nFLAGS: NONE\nRAN: NOT RUN : no tools\n", a.NewCallDir("builder", "tree/pond", "s-small"));
        string surface32 = Path.Combine(Path.GetDirectoryName(N("tree/pond").VersionFile("v3"))!, "surface.md");
        Check(built32.StartsWith("ok") && T.ReadText(surface32).Trim() == "Pond\n  Fill(int paces) : bool, true when the pond is full" && File.Exists(Path.Combine(N("tree/pond").CodeDir("v3"), "Pond.cs"))
              && !File.Exists(Path.Combine(N("tree/pond").CodeDir("v3"), "surface.md")),
            "what a builder lists as there to be called is kept beside its version's record, and not among the code");
        // Before that version is chosen the boat's builder is given the pond's code, as it always was. After, the list.
        Version("tree/pond", "v2", "s-opus", "RAN: built and ran on one pond");
        T.WriteText(Path.Combine(N("tree/pond").CodeOf("v2"), "Pond.cs"), "public sealed class OldPond { }");
        Chosen("tree/pond", "v2");
        string Task32(string model) => Roles.Prepare(a, new Job("builder", "tree/boat", model, "v3"), a.NewCallDir("builder", "tree/boat", model)).Message;
        string withCode32 = Task32("s-small");
        Chosen("tree/pond", "v3");
        string lean32 = Task32("s-small"), full32 = Task32("s-opus");
        Check(withCode32.Contains("the code of pond, which this piece is written against") && withCode32.Contains("OldPond")
              && lean32.Contains("what pond has to be called, as it was built") && lean32.Contains("Fill(int paces) : bool, true when the pond is full") && !lean32.Contains("the code of pond") && !lean32.Contains("int depth")
              && full32.Contains($"AS BUILT: {surface32.Replace('\\', '/')}") && !full32.Contains("Fill(int paces)"),
            "a builder without tools is given what a piece it uses has to be called in place of that piece's code, where its builder listed it; one with tools is given where the list is");
        Check(lean32.Contains("This is the part of it for this piece") && lean32.Contains("SYSTEM: boat : LAYER craft") && lean32.Contains("NAMESPACE: Park.Pond") && !lean32.Contains("SYSTEM: yard") && !lean32.Contains("## Choices")
              && full32.Contains("architecture.md : architecture.md, the layers") && !full32.Contains("This is the part of it for this piece"),
            "a builder without tools is given the part of the architecture its piece needs, and one with tools is given the file");

        // 33. The page's views, and what it can start. The front shows what is going on when nothing waits. The
        // switch changes what the page's own run takes up. One ready call is started from the page as "espalier
        // call" starts it, and only while it is ready. The views only read, and serve no file outside a call.
        var home33 = Path.Combine(tmp, "third");
        var dir33 = Path.Combine(home33, App.StateFolder);
        T.Write(Path.Combine(dir33, "app.md"), new[] { "APP: third", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir33, "description.md"), new[] { "> Write what you want built, in your own words, below these lines.", "" });
        T.Write(Path.Combine(dir33, "roles.md"), new[] { "owner: Tester", "framer: s-opus", "hold: cataloger" });
        var c33 = new App(espalier, home33);
        var runs33 = new PageRuns { Roles = true, Answering = new() { "answer-writer", "pushback" } };
        (string Status, string Type, string Content, string? Location) Get33(string path) => Ask.Respond(c33, "GET", path, "", "tok", runs33);
        // With nothing written of what it is to be, the page opens on a box for it, and what is written there is the description.
        var blank33 = Get33("/");
        bool idle33 = Flow.Ready(c33, new List<string>()).All(j => j.Role != "framer");
        string empty33 = Ask.Respond(c33, "POST", "/start", "token=tok&words=+", "tok", runs33).Content;
        var described33 = Ask.Respond(c33, "POST", "/start", "token=tok&words=A+tool+that+draws+a+maze%2C+once+more.", "tok", runs33);
        string text33 = T.ReadText(Path.Combine(dir33, "description.md"));
        Check(blank33.Content.Contains("<h1>Start</h1>") && blank33.Content.Contains("action=\"/start\"") && blank33.Content.Contains("aria-current=\"page\">Start") && idle33
              && empty33.Contains("Write what you want built first.") && described33.Location == "/?done=APP.described"
              && text33.Contains("A tool that draws a maze, once more.") && !text33.Contains("Said later") && T.Read(c33.Rel("ledger.md")).Any(l => l.EndsWith("| owner | Tester | app | description.md | 0 | described"))
              && Flow.Ready(c33, new List<string>()).Any(j => j.Role == "framer") && !Get33("/now").Content.Contains("href=\"/start\""),
            "an application with nothing written opens on a box for it; what is written there is the description, as if written in the file, and the framer starts from it");
        var now33 = Get33("/");
        string running33 = Get33("/running").Content;
        // One switch, the same on every page, which leads back to the page it was pressed on.
        bool off33 = new[] { "/now", "/running", "/files/description", "/history", "/try" }.All(at => Get33(at).Content is var p && p.Contains("Not building") && p.Contains(">Start building</button>")
                     && p.Contains($"name=\"at\" value=\"{at}\"") && Regex.Matches(p, "action=\"/work\"").Count == 1 && p.Contains("name=\"who\" value=\"nothing\" checked"));
        runs33.Every = true;
        string built33 = Get33("/now").Content;
        bool every33 = off33 && runs33.Only() == null && built33.Contains("<span role=\"status\">Building</span>") && built33.Contains(">Pause</button>") && !built33.Contains("Start building</button>")
                       && Get33("/running").Content is var by33 && by33.Contains("framer on app") && by33.Contains("starts by itself while it is being built") && !by33.Contains("action=\"/single\"");
        bool kept33 = Ask.Respond(c33, "POST", "/work", "token=old&do=pause", "tok", runs33).Content.Contains("out of date") && runs33.Every;
        var paused33 = Ask.Respond(c33, "POST", "/work", "token=tok&do=pause&at=%2Fnow", "tok", runs33);
        var away33 = Ask.Respond(c33, "POST", "/work", "token=tok&do=pause&at=%2F%2Felsewhere.example", "tok", new PageRuns { Roles = true, Every = true });
        kept33 = kept33 && paused33.Location == "/now?done=APP.pause" && away33.Location == "/running?done=APP.pause"
                 && Ask.Respond(c33, "POST", "/work", "token=tok&do=pause", "tok", runs33).Content.Contains("nothing to pause");
        var job33 = Flow.Ready(c33, new List<string>()).First(j => j.Role == "framer");
        string start33 = $"token=tok&role=framer&target=app&model={job33.Model}&variant={job33.Variant}";
        var started33 = Ask.Respond(c33, "POST", "/single", start33, "tok", runs33);
        Task[] singles33;
        lock (runs33.Singles) singles33 = runs33.Singles.ToArray();
        await Task.WhenAll(singles33);
        var call33 = c33.Calls().FirstOrDefault(c => c.Role == "framer");
        var again33 = Ask.Respond(c33, "POST", "/single", start33, "tok", runs33);
        Check(now33.Location == null && now33.Content.Contains("<h1>Now</h1>") && now33.Content.Contains("aria-current=\"page\">Now")
              && running33.Contains("framer on app") && running33.Contains("action=\"/single\"") && every33 && kept33 && runs33.Only()!.SetEquals(runs33.Answering)
              && started33.Location == "/running?done=APP.started" && call33 != null && call33.Result.StartsWith("ok") && c33.Has("frame.md") && (runs33.Said ?? "").Contains("ok")
              && again33.Content.Contains("is not ready now") && c33.Calls().Count == 1,
            "with nothing waiting the page opens on what is going on; every page has the one switch that starts and pauses building, and it leads back to that page; one ready call is started when asked, and not again once it is done");
        int ledger33 = T.Read(c33.Rel("ledger.md")).Count;
        T.WriteText(c33.Rel($"calls/{call33?.Folder}/log.jsonl"), "{\"type\":\"assistant\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Reading the description.\"},"
            + "{\"type\":\"tool_use\",\"name\":\"Read\",\"input\":{\"file_path\":\"description.md\"}}]}}\n{\"type\":\"item.completed\",\"item\":{\"type\":\"command_execution\",\"command\":\"dotnet build\"}}\nnot a line of json\n");
        T.Write(c33.Rel("frame-stale.md"), new[] { "P0001 was answered again" });
        string callPage33 = Get33($"/calls/{call33?.Folder}").Content, callFile33 = Get33($"/calls/{call33?.Folder}/call.md").Content;
        string outside33 = Get33($"/calls/{call33?.Folder}/..").Content + Get33("/calls/..%2F..%2Fapp.md").Content + Get33("/files/..%2Fapp").Content;
        string frame33 = Get33("/files/frame").Content;
        Check(callPage33.Contains("Reading the description.") && callPage33.Contains("Read description.md") && callPage33.Contains("shell dotnet build") && callPage33.Contains("not a line of json")
              && callFile33.Contains("ROLE: framer") && !outside33.Contains("APP: third") && Regex.Matches(outside33, "There is no").Count == 3
              && frame33.Contains("It waits to be written again") && frame33.Contains("<a href=\"/P0001\">P0001</a>") && frame33.Contains("STATED: It draws a maze")
              && Get33("/decisions").Location is { } first33 && first33.StartsWith("/P") && Ask.Page(c33, "tok", true).Contains("<nav class=\"views\"")
              && T.Read(c33.Rel("ledger.md")).Count == ledger33,
            "a call's page shows what its log says it did; a file says why it waits to be written again, with each point a link; no file outside a call or the list is served; the views write nothing");
        // The page's run asks on every round which roles to take up, so the switch holds for a run that is already going.
        await Scheduler.Run(c33, 2, new HashSet<string> { "nobody" }, false, log, scope: () => new HashSet<string> { "framer" });
        Check(c33.Calls().Count(c => c.Role == "framer") == 2, "the page's own run takes up the roles the switch says, in place of those it was started with");

        // 34. Versions matter when a build is published. Each piece's code is in its src folder, and the pieces that use it
        // refer to it there. A version built beside src is put there once no running call can reach the piece, and the
        // folders its versions were built in are removed. A piece built again is built in place. The system that holds a
        // changed piece is tried again, and a piece in another system that calls it is given an issue to weigh, where its
        // builder said a caller sees something different. A kept build of the whole application is committed.
        Spec("tree/well", "PIECE: well", "STATE: chosen", "PURPOSE: Hold water.", "OFFERS: water", "USES: piece well/stone : its wall", "USES: piece well/rope : its rope",
            "SETS: 1 version : it is assembled from its pieces");
        Spec("tree/well/stone", Leaf("well/stone", "chosen"));
        Spec("tree/well/rope", Leaf("well/rope", "chosen", "USES: piece well/stone : what it is tied to"));
        Spec("tree/bucket", Leaf("bucket", "chosen", "USES: piece well/stone : what it rests on"));
        Spec("tree/pail", Leaf("pail", "chosen", "USES: piece well : what it is filled from"));
        foreach (string k in new[] { "tree/well/stone", "tree/well/rope", "tree/well", "tree/bucket", "tree/pail" })
        {
            Version(k, "v1", "s-opus", "RAN: built and ran on one well", $"{Node.CallersSee}: NOTHING");
            Chosen(k, "v1");
        }
        var stone = N("tree/well/stone");
        string stone1 = stone.CodeDir("v1");
        foreach (string made in new[] { "bin/Stone.dll", "obj/Stone.o", "src/bin/Deep.dll" }) T.WriteText(Path.Combine(stone1, made.Replace('/', Path.DirectorySeparatorChar)), "built\n");
        File.SetAttributes(Path.Combine(stone1, "bin", "Stone.dll"), FileAttributes.ReadOnly);   // as git marks its objects
        T.WriteText(Path.Combine(stone1, "src", "Stone.cs"), "// stone one\n");
        T.WriteText(Path.Combine(N("tree/well/rope").CodeDir("v1"), "Rope.proj"), "<Ref Include=\"../../stone/v1/Stone.proj\" /> and v1 of the knot\n");
        bool ByEspalier(Issue i) => (T.Get(i.L, "FOUND BY") ?? "").StartsWith("Espalier, when well/");
        // Without the pack's word on what a build writes, nothing is moved, and the board says why.
        string packFile34 = Path.Combine(a.PackDir, "pack.md");
        var pack34 = T.Read(packFile34);
        T.Write(packFile34, pack34.Where(l => !l.StartsWith("BUILD OUTPUT:")));
        Flow.TidySrc(a);
        var unsaid34 = new List<string>();
        Flow.Ready(a, unsaid34);
        bool noCopy34 = !Directory.Exists(stone.SrcDir) && unsaid34.Any(n => n.Contains("no BUILD OUTPUT line"));
        T.Write(packFile34, pack34);
        Flow.TidySrc(a);
        stone = N("tree/well/stone");
        string ropeSrc = T.ReadText(Path.Combine(N("tree/well/rope").SrcDir, "Rope.proj"));
        Check(noCopy34 && T.Get(stone.L, Node.InSrc) == "well/stone/v1" && File.Exists(Path.Combine(stone.SrcDir, "Piece.cs")) && File.Exists(Path.Combine(stone.SrcDir, "src", "Stone.cs"))
              && !Directory.Exists(Path.Combine(stone.SrcDir, "bin")) && !Directory.Exists(Path.Combine(stone.SrcDir, "obj")) && !Directory.Exists(Path.Combine(stone.SrcDir, "src", "bin"))
              && !Directory.Exists(stone1) && T.Get(T.Read(stone.VersionFile("v1")), Node.RefersTo) == "src" && T.Get(T.Read(stone.VersionFile("v1")), "CODE") == stone.SrcDir
              && ropeSrc.Contains("\"../../stone/src/Stone.proj\"") && ropeSrc.Contains("v1 of the knot") && !a.Issues().Any(ByEspalier) && T.Get(pack34, "BUILD OUTPUT") == "bin, obj",
            "a chosen version built before src folders were kept is put in its piece's src folder, without the folders a build writes at any depth; its references to numbered versions " +
            "now name src folders, the folder it was built in is gone, read-only files and all, and nothing is raised. Where pack.md does not say what a build writes, nothing is moved and the board says so");
        // Built again in place: one version, in src, and nothing to compare. A spec written again is compared again.
        bool inPlace34 = Flow.InPlace(a, stone);
        T.Set(stone.L, Node.CompareAgain, "its spec was written again");
        stone.Save();
        bool compareAgain34 = !Flow.InPlace(a, N("tree/well/stone"));
        stone = N("tree/well/stone");
        T.Remove(stone.L, Node.CompareAgain);
        stone.Save();
        stone.Supersede("an issue was sent to be fixed in it");
        stone.Set("STATE", "bound");
        N("tree/well").Set(Flow.Tried, "well/v1 E0001 faults 0");
        bool oneInPlace = Flow.Ready(a, new List<string>()).Count(j => j is { Role: "builder", Target: "tree/well/stone" }) == 1;
        var inPlaceJob = new Job("builder", "tree/well/stone", "s-opus", "v2");
        string inPlaceDir = a.NewCallDir("builder", "tree/well/stone", "s-opus");
        string inPlaceTask = Roles.Prepare(a, inPlaceJob, inPlaceDir).Message;
        T.WriteText(Path.Combine(stone.SrcDir, "src", "Stone.cs"), "// stone two\n");
        string inPlaceResult = Roles.Apply(a, inPlaceJob, "VERSION: well/stone/v2\nUSED: NONE\nNOT USED: NONE\nASSUMES: NONE\nFLAGS: NONE\nRAN: built and ran on one well\n" +
                                                          "CALLERS SEE: the stone is heavier, and Lift takes two hands\n", inPlaceDir);
        Flow.Tidy(a);
        stone = N("tree/well/stone");
        var raised34 = a.Issues().Where(ByEspalier).ToList();
        Check(inPlace34 && compareAgain34 && oneInPlace && inPlaceTask.Contains("Change it here, in place") && inPlaceResult.StartsWith("ok")
              && stone.State == "chosen" && T.Get(stone.L, Node.InSrc) == "well/stone/v2" && T.Get(T.Read(stone.VersionFile("v2")), "CODE") == stone.SrcDir && !Directory.Exists(stone.CodeDir("v2"))
              && T.Get(N("tree/well").L, Flow.Tried) == null && N("tree/well").Versions().Count == 1 && N("tree/bucket").Versions().Count == 1 && N("tree/well/rope").Versions().Count == 1,
            "a piece built again is built in place, one version in its src folder with nothing to compare, unless its spec was written again; the system that holds it is to be tried again, and nothing that uses it is built again");
        Check(raised34.Count == 2 && raised34.Select(i => string.Join(",", i.On)).OrderBy(p => p).SequenceEqual(new[] { "bucket", "pail" })
              && raised34.All(i => i.State == "found" && T.Get(i.L, "FOUND BY") == "Espalier, when well/stone/v2 was chosen" && i.About.Contains("Lift takes two hands") && T.Get(i.L, "SEEN ON") == "well/stone/v2"),
            "a piece in another system that calls the changed piece, or the system it is part of, is given an issue to weigh, with what its builder said a caller sees; a piece in the same system is not");
        foreach (var i in raised34) i.Set("STATE", "dropped");
        // While a piece is written in place, no call that reads it starts. A version built beside src is put there only once
        // no running call can reach the piece.
        Scheduler.AliveCheck = pid => pid == 4242;
        string Running34(string role, string target)
        {
            string dir = a.NewCallDir(role, target, "s-opus");
            T.Write(Path.Combine(dir, "call.md"), new[] { $"ROLE: {role}", $"TARGET: {target}", "MODEL: s-opus", "VARIANT: v9", $"STARTED: {T.Now()}", "RESULT: running", "NOTE: launched by process 4242" });
            return dir;
        }
        string writer34 = Running34("builder", "tree/well/stone");
        var whileWritten = new List<string>();
        bool heldTrial = Flow.Ready(a, whileWritten).All(j => j.Target != "tree/well");
        Directory.Delete(writer34, true);
        bool trialAfter = Flow.Ready(a, new List<string>()).Any(j => j is { Role: "examiner", Target: "tree/well" });
        Version("tree/well/stone", "v3", "s-opus", "RAN: built and ran on one well", $"{Node.CallersSee}: NOTHING", $"{Node.RefersTo}: src");
        T.WriteText(Path.Combine(N("tree/well/stone").CodeDir("v3"), "src", "Stone.cs"), "// stone three\n");
        Chosen("tree/well/stone", "v3");
        string reader34 = Running34("examiner", "tree/bucket");
        Flow.TidySrc(a);
        bool waited34 = T.Get(N("tree/well/stone").L, Node.InSrc) == "well/stone/v2" && T.ReadText(Path.Combine(stone.SrcDir, "src", "Stone.cs")).Contains("stone two");
        Directory.Delete(reader34, true);
        Scheduler.AliveCheck = null;
        Flow.TidySrc(a);
        Check(heldTrial && trialAfter && waited34 && T.Get(N("tree/well/stone").L, Node.InSrc) == "well/stone/v3" && T.ReadText(Path.Combine(stone.SrcDir, "src", "Stone.cs")).Contains("stone three")
              && !Directory.Exists(stone.CodeDir("v3")) && (T.Get(T.Read(stone.VersionFile("v2")), "SUPERSEDED") ?? "").Length > 0,
            "while a piece is written in place, no call that reads it starts; a version built beside src is put there only once no running call can reach the piece, and then its folder is removed");
        // The application itself is written in place as a piece is, and its key has no piece name in it.
        var root34 = N("tree");
        string? rootWas34 = T.Get(root34.L, Node.InSrc);
        bool madeSrc34 = !Directory.Exists(root34.SrcDir);
        Directory.CreateDirectory(root34.SrcDir);
        root34.Set(Node.InSrc, $"{root34.Piece}/v1");
        Scheduler.AliveCheck = pid => pid == 4242;
        (int Kept, List<string> Notes) Root34(string role)
        {
            string dir = Running34(role, "tree");
            var said = new List<string>();
            int kept = Flow.NotWhileWritten(a, a.Nodes(), a.Calls(), new List<Job> { new("builder", "tree", "s-opus", "v9") }, said).Count;
            Directory.Delete(dir, true);
            return (kept, said);
        }
        bool rootInPlace34 = Flow.InPlace(a, N("tree"));
        var (keptOwn34, saidOwn34) = Root34("builder");
        var (keptRead34, saidRead34) = Root34("examiner");
        Scheduler.AliveCheck = null;
        if (madeSrc34) Directory.Delete(root34.SrcDir, true);
        root34 = N("tree");
        if (rootWas34 != null) root34.Set(Node.InSrc, rootWas34);
        else { T.Remove(root34.L, Node.InSrc); root34.Save(); }
        Check(rootInPlace34 && keptOwn34 == 0 && saidOwn34.Count == 0 && keptRead34 == 0 && saidRead34.Count == 1 && saidRead34[0].StartsWith("the application is written in place once", StringComparison.Ordinal),
            "the application, written in place, is not started again while its own build runs and nothing is said of it; while a trial of it runs, a note says that it waits");
        Version("tree/well/stone", "v4", "s-opus", "RAN: built and ran on one well", $"{Node.CallersSee}: NOTHING", $"{Node.RefersTo}: src");
        string picked34 = Flow.ChooseByHand(a, "well/stone", "v4", "Tester");
        Check(picked34 == "well/stone/v4 is now the chosen version of well/stone." && new[] { "tree/well/rope", "tree/well", "tree/bucket", "tree/pail" }.All(k => N(k).Live().Count == 1 && N(k).State == "chosen"),
            "a version chosen by hand does not have the pieces that refer to src folders built again");
        // A kept build of the whole application is committed, where the application's folder is in git.
        bool committed34 = true;
        if (a.GitIn(home, "--version") != null)
        {
            a.GitIn(home, "init", "-q");
            a.GitIn(home, "config", "user.email", "selfcheck@example.invalid");
            a.GitIn(home, "config", "user.name", "Espalier self-check");
            a.GitIn(home, "config", "core.hooksPath", "no-hooks");
            // Work of the person's own, staged and not committed yet, as in a project they had already.
            T.WriteText(Path.Combine(home, "mine.txt"), "mine");
            a.GitIn(home, "add", "mine.txt");
            Flow.TidyCommit(a);
            bool apart34 = (a.GitIn(home, "status", "--porcelain", "--", "mine.txt") ?? "").StartsWith("A ");
            string? sha34 = Flow.LatestKept(a) is { } kept34 ? T.Get(T.Read(N("tree").VersionFile(kept34.Version.Split('/')[^1])), Node.Commit) : null;
            string tracked = a.GitIn(home, "ls-files") ?? "";
            var trackedCode = tracked.Split('\n').Where(f => f.StartsWith("code/")).ToList();
            committed34 = apart34 && sha34 is { Length: > 0 } && trackedCode.Contains("code/well/stone/src/src/Stone.cs") && trackedCode.All(f => !f.Contains("/bin/") && !f.Contains("/v1/"))
                          && tracked.Contains($"{App.StateFolder}/") && T.Read(Path.Combine(a.Code, ".gitignore")).Skip(1).Where(l => l.Length > 0).SequenceEqual(new[] { "bin/", "obj/", "examine/", "compare/" });
        }
        Check(committed34, "a kept build of the whole application is committed, with the state and each piece's src folder and without what a build writes, and its record names the commit; what the person had staged of their own is not in it");
        // Its documents are written after it, and are committed after it: the documents and nothing else.
        bool documented34 = true;
        if (a.GitIn(home, "--version") != null && Flow.LatestKept(a) is { } keptDoc34)
        {
            string nameDoc34 = keptDoc34.Version.Split('/')[^1];
            string? buildSha34 = T.Get(T.Read(N("tree").VersionFile(nameDoc34)), Node.Commit);
            Documents.TidyCommit(a);
            bool notBefore34 = T.Get(T.Read(N("tree").VersionFile(nameDoc34)), Documents.Committed) == null;
            T.WriteText(Documents.PathOf(a, Documents.Files[0]), "# The well\n");
            var recordDoc34 = T.Read(N("tree").VersionFile(nameDoc34));
            T.Set(recordDoc34, Documents.Done, "written");
            N("tree").WriteVersion(nameDoc34, recordDoc34);
            Documents.TidyCommit(a);
            string? docSha34 = T.Get(T.Read(N("tree").VersionFile(nameDoc34)), Documents.Committed);
            string saidDoc34 = (a.GitIn(home, "log", "-1", "--format=%s") ?? "").Trim(), inDoc34 = (a.GitIn(home, "show", "--name-only", "--format=", "HEAD") ?? "").Trim();
            Documents.TidyCommit(a);
            documented34 = notBefore34 && docSha34 is { Length: > 0 } && docSha34 != buildSha34 && saidDoc34 == $"{keptDoc34.Version}: its documents" && inDoc34 == "code/README.md"
                           && (a.GitIn(home, "rev-parse", "HEAD") ?? "").Trim() == docSha34 && (a.GitIn(home, "status", "--porcelain", "--", "mine.txt") ?? "").StartsWith("A ");
        }
        Check(documented34, "the documents of a kept build are committed after it, once they are written: the documents and nothing else, one time, and what the person had staged of their own is not in it");

        // A piece whose spec is written again keeps the word on what is in src, so its next version is chosen in place of
        // that one, and the pieces that call it are told, whichever spec in the reply was the one asked for.
        string? was34 = T.Get(N("tree/well/stone").L, Node.InSrc);
        N("tree/well").Set("STATE", "stale");
        var again34 = new Job("decomposer", "tree/well", "s-opus", "revise");
        string File34(string path, IEnumerable<string> lines) => $"=== FILE: {path} ===\n{string.Join("\n", lines)}\n=== END FILE ===\n";
        string rewrote34 = Roles.Apply(a, again34,
            File34("tree/well/stone/spec.md", Leaf("well/stone", "chosen", $"{Node.InSrc}: well/stone/v1")) +
            File34("tree/well/spec.md", new[] { "PIECE: well", "PURPOSE: Hold water.", "OFFERS: water", "USES: piece well/stone : its wall", "USES: piece well/rope : its rope", "SETS: 1 version : it is assembled from its pieces" }),
            a.NewCallDir("decomposer", "tree/well", "s-opus"));
        stone = N("tree/well/stone");
        Check(rewrote34.StartsWith("ok") && stone.State == "draft" && was34 is { Length: > 0 } && was34 != "well/stone/v1" && T.All(stone.L, Node.InSrc).SequenceEqual(new[] { was34 }) && T.Get(stone.L, Node.CompareAgain) != null
              && !Flow.InPlace(a, stone) && T.Get(N("tree/well").L, Node.InSrc) == "well/v1",
            "a spec written again keeps the line that says which version is in its src folder, whatever the role wrote there, and several versions of it are compared again");
        List<string> Raised34(string version) => a.Issues().Where(i => T.Get(i.L, "FOUND BY") == $"Espalier, when well/stone/{version} was chosen").Select(i => string.Join(",", i.On)).OrderBy(p => p).ToList();
        void Next34(string version, string sees)
        {
            Version("tree/well/stone", version, "s-opus", "RAN: built and ran on one well", $"{Node.CallersSee}: {sees}", $"{Node.RefersTo}: src");
            Chosen("tree/well/stone", version);
            Flow.TidySrc(a);
        }
        Next34("v5", "Lift takes one hand again");
        Next34("v6", "NOTHING. What it offers is unchanged; only its example differs");
        Next34("v7", "NOTHING except that Lift is slower");
        Check(Raised34("v5").SequenceEqual(new[] { "bucket", "pail" }) && Raised34("v6").Count == 0 && Raised34("v7").SequenceEqual(new[] { "bucket", "pail" }),
            "the pieces that call a piece built from a spec written again are given an issue as any others are; a builder that says NOTHING and why raises none, and one that names an exception does");
        Check(new[] { "NOTHING", "nothing", "NONE.", "NOTHING Surface file: surface.md (unchanged)", "Nothing: the same members" }.All(Node.SeesNothing)
              && !new[] { "", "Nothing else differs, and Lift is gone", "Lift is gone", "NOTHING, but Lift is slower", "Nothings are read" }.Any(Node.SeesNothing),
            "callers see nothing where the builder's line begins with that word on its own, and not where the word is only part of a sentence");
        foreach (var i in a.Issues().Where(ByEspalier).Where(i => i.Open)) i.Set("STATE", "dropped");
        // An issue in two systems is seen to be gone only when the whole application is tried, and the board says so.
        Chosen("tree/well", "v1");
        var both34 = a.NewIssue("The wall and the pail do not agree.", "examiner on extra", "", new[] { "well/stone", "pail" }, "", "");
        var one34 = a.NewIssue("The wall leans.", "examiner on well", "", new[] { "well/stone" }, "", "");
        foreach (var i in new[] { both34, one34 }) { T.Set(i.L, "WEIGHT", "minor"); T.Set(i.L, "ROUNDS", "1"); i.Set("STATE", "fix"); }
        string board34 = Board.Write(a, new List<Job>(), new List<Job>(), new List<string>());
        bool says34 = board34.Contains($"{both34.Id} (built, and looked at again when the application is published, minor)") && board34.Contains($"{one34.Id} (to be fixed, minor)");
        N("tree/pail").Set("STATE", "bound");
        bool notYet34 = !Flow.WaitsForPublish(a, both34);
        N("tree/pail").Set("STATE", "chosen");
        Check(says34 && notYet34, "the board says that an issue fixed in two systems waits for the application to be published, once every piece it names is built, and that any other is to be fixed");
        foreach (var i in new[] { both34, one34 }) i.Set("STATE", "dropped");

        // 35. The stand-in. A point the owner's setting does not put to them, or one that has waited longer than the wait
        // line, is answered by a model as the owner would, from their record. Its answer is read back and pushed back on as
        // theirs would be, built on, and listed for them. A system is not split while a walk-through traced through it waits.
        var home35 = Path.Combine(tmp, "fourth");
        var dir35 = Path.Combine(home35, App.StateFolder);
        T.Write(Path.Combine(dir35, "app.md"), new[] { "APP: fourth", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir35, "description.md"), new[] { "A tool that draws a maze, with doors." });
        T.Write(Path.Combine(dir35, "owner.md"), new[] { "WHO: Tester, who wants mazes drawn plainly.", $"RECORD: {home}  the first application", "RECORD: no-such-folder" });
        string[] seats35 = { "owner: Tester", "tech-lead: Tester", "framer: s-opus", "stand-in: s-opus", "answer-writer: s-small", "pushback: s-small, s-codex", "decomposer: s-opus", "hold: cataloger" };
        void Seats35(params string[] more) => T.Write(Path.Combine(dir35, "roles.md"), seats35.Concat(more).ToArray());
        App D35() => new(espalier, home35);
        void Point35(string id, string by, string level, string to = "owner", string interrupt = "no") =>
            T.Write(Path.Combine(dir35, "points", id, "point.md"), new[] { $"POINT: {id}", $"RAISED BY: {by}", $"ABOUT: Question {id}?", $"FOR: {to}", $"INTERRUPT: {interrupt}",
                $"PROPOSED: As proposed for {id}.", $"LEVEL: {level}", "ROUTE: ask", $"RULE NOW: As proposed for {id}.", "STATE: open", "", $"Question {id}?", "(a) As proposed.", "(b) Otherwise." });
        Point35("P0001", "framer on app", "shape");                          // on the frame: critical
        Point35("P0002", "decomposer on doors", "shape");                    // raised on a system: not critical
        Point35("P0003", "builder on doors/hinge", "detail");                // a detail: never put to a person
        Point35("P0004", "decomposer on walls", "shape", interrupt: "yes");  // what a system offers another must change: critical
        Point35("P0005", "outfitter on app", "shape", to: "tech-lead");      // a library: not critical
        Point35("P0006", "outfitter on app", "shape");                       // the kind of program, for the owner: critical
        List<string> For35() => Flow.Ready(D35(), new List<string>()).Where(j => j.Role == Flow.StandInName).Select(j => j.Target).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Seats35("ask: critical"); var critical35 = For35();
        Seats35("ask: shape"); var shape35 = For35();
        Seats35("ask: nothing"); var nothing35 = For35();
        Seats35(); var unset35 = For35();
        Check(critical35.SequenceEqual(new[] { "P0002", "P0003", "P0005" }) && shape35.SequenceEqual(new[] { "P0003" }) && nothing35.Count == 6 && unset35.SequenceEqual(shape35),
            "the stand-in answers what the ask line does not put to the owner: at critical all but the frame's, the kind of program's and a change to what a system offers; at shape a detail; at nothing every point; with no line, as at shape");
        Seats35("ask: shape", "wait: 2h");
        Flow.Tidy(D35());
        var first35 = new Point(D35(), "P0001");
        bool stamped35 = first35.AskedAt is { } at35 && DateTimeOffset.Now - at35 < TimeSpan.FromMinutes(5) && !For35().Contains("P0001");
        first35.Set("ASKED", DateTimeOffset.Now.AddHours(-3).ToString("yyyy-MM-ddTHH:mm:sszzz"));
        bool waited35 = For35().Contains("P0001") && (Flow.ForStandIn(D35(), new Point(D35(), "P0001")) ?? "").Contains("2 hours");
        first35.Set("ASKED", T.Now());
        Check(stamped35 && waited35, "a point that waits for a person says since when, and with a wait line the stand-in answers it once it has waited that long");

        Seats35("ask: critical");
        string front35 = Ask.Page(D35(), "tok", true);
        bool standing35 = Board.Stage(new Point(D35(), "P0002")) == "standing in" && Board.Stage(new Point(D35(), "P0001")) == "question"
                          && front35.Contains("the stand-in answers it in your place") && front35.Contains("<h2>Not started yet ") && !front35.Contains("<h2>Being worked on now ") && Board.Asking(D35().Points()).Select(p => p.Id).SequenceEqual(new[] { "P0001", "P0004", "P0006" });
        await Scheduler.Run(D35(), 4, new HashSet<string> { Flow.StandInName, "answer-writer", "pushback" }, false, log);
        var d35 = D35();
        Point P35(string id) => new(d35, id);
        var calls35 = d35.Calls().Where(c => c.Role == Flow.StandInName).ToList();
        string task35 = calls35.Count > 0 ? T.ReadText(d35.Rel($"calls/{calls35[0].Folder}/task.md")) : "";
        string record35 = calls35.Count > 0 ? T.ReadText(d35.Rel($"calls/{calls35[0].Folder}/record.md")) : "";
        var two35 = P35("P0002").Last;
        Check(standing35 && Ask.Page(d35, "tok", true, "P0002").Contains("Answered by the stand-in, as you would")
              && two35 is { ByStandIn: true, Status: "read back" } && two35.By == "stand-in (s-opus)" && two35.Get("SURE") == "high" && two35.Get("FROM").Contains("first application")
              && P35("P0002").RuleNow == "Otherwise, for P0002." && Board.Stage(P35("P0002")) == "decided" && P35("P0002").PutToOwner.Length == 0
              && new[] { "P0001", "P0004", "P0006" }.All(id => P35(id).Answers.Count == 0)
              && T.ReadText(d35.Rel("description.md")).Trim() == "A tool that draws a maze, with doors." && two35.Get("BEYOND").Length == 0 && !Board.Asking(d35.Points()).Any(p => p.Id is "P0002" or "P0003" or "P0005"),
            "what the stand-in is about to answer is shown as not started yet, not as a question; its answer is read back and pushed back on, built on, and listed as decided for the owner; what it says about the whole application is not taken into the description; the owner's own points are left to them");
        Check(task35.Contains("owner.md") && task35.Contains("record.md") && task35.Contains("WHY YOU ANSWER IT") && record35.Contains("## In another application")
              && record35.Contains("Tester ANSWERED: blocks") && !record35.Contains("no-such-folder")
              && d35.Calls().Any(c => c.Role == "pushback" && T.ReadText(d35.Rel($"calls/{c.Folder}/task.md")).Contains("WHO GAVE IT")),
            "the stand-in is given owner.md and the owner's record, from this application and the ones owner.md names that are there; pushback is told who gave the answer");
        var three35 = P35("P0003");
        var five35 = P35("P0005");
        string board35 = Board.Write(d35, Flow.Ready(d35, new List<string>()), Array.Empty<Job>(), new List<string>());
        Check(three35.Answers.Count == 2 && three35.Answers[0].Status.StartsWith("superseded") && three35.Answers[1].Replied && three35.Answers[1].Get("REPLY").StartsWith("s-codex objected")
              && three35.PutToOwner.Contains("still objects") && Board.Stage(three35) == "question"
              && five35.PutToOwner.Contains("unsure") && five35.Last is { Status: "read back" } && Ask.Page(d35, "tok", true, "P0003").Contains("The stand-in answered “(b)”") && board35.Contains("Answered by the stand-in, and put to you") && board35.Contains("P0005: Question P0005?"),
            "an objection to the stand-in's answer goes back to it once; where a model still objects, or the stand-in was unsure, the point is put to the owner, with the stand-in's answer built on meanwhile");
        Owner.Answer(d35, five35, "a");
        Owner.Confirm(d35, P35("P0002"));
        string reply35 = "";
        try { Owner.Reply(d35, P35("P0003"), new[] { ("", "fine") }); } catch (EspalierError e) { reply35 = e.Message; }
        string after35 = Roles.Record(D35());
        Check(P35("P0005").PutToOwner.Length == 0 && P35("P0002").Last is { Status: "current" } && T.Read(d35.Rel("ledger.md")).Any(l => l.EndsWith("left as the stand-in answered it"))
              && reply35.Contains("answered by the stand-in") && Board.Write(D35(), new List<Job>(), Array.Empty<Job>(), new List<string>()).Contains("Settled by the stand-in (s-opus), and left as it was by Tester.") && after35.Contains("THE STAND-IN ANSWERED, AND THE OWNER LEFT IT AS IT WAS") && after35.Contains("THE OWNER ANSWERED INSTEAD: a"),
            "the owner's own answer takes a point back from the stand-in, confirming leaves its answer as theirs, and both are in the record it is shown next time");
        Point35("P0007", "decomposer on doors", "detail");
        Seats35("ask: nothing");
        await Scheduler.Run(D35(), 4, new HashSet<string> { Flow.StandInName, "answer-writer", "pushback" }, false, log);
        Check(new Point(D35(), "P0007").Last is { ByStandIn: true, Status: "read back" } && new Point(D35(), "P0007").PutToOwner.Length == 0
              && new Point(D35(), "P0001").Last is { ByStandIn: true } && new Point(D35(), "P0004").Last is { ByStandIn: true },
            "at ask: nothing the stand-in answers every point, and nothing it is unsure of is put to the owner");

        // Each system's own breakdown waits only for the walk-throughs traced through it.
        var home35b = Path.Combine(tmp, "fifth");
        var dir35b = Path.Combine(home35b, App.StateFolder);
        T.Write(Path.Combine(dir35b, "app.md"), new[] { "APP: fifth", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir35b, "description.md"), new[] { "A tool that draws a maze, with doors." });
        T.Write(Path.Combine(dir35b, "roles.md"), new[] { "owner: Tester", "framer: s-opus", "decomposer: s-opus", "answer-writer: s-small", "pushback: s-small", "hold: cataloger", "ask: critical" });
        T.Write(Path.Combine(dir35b, "frame.md"), new[] { "# Frame", "1. STATED: It draws a maze.", "", "## Walk-throughs", "",
            "2. PROPOSED (P0001): The player opens a maze and sees its walls.", "3. STATED: The player opens a door.", "", "## Qualities", "4. LEFT OPEN (P0002): how large" });
        T.Write(Path.Combine(dir35b, "architecture.md"), new[] { "# Architecture", "## Systems", "SYSTEM: walls : LAYER drawing : draws walls", "SYSTEM: doors : LAYER drawing : draws doors",
            "", "## Traces", "2: player -> walls (drawn) -> player", "3: player -> doors -> walls -> player" });
        foreach (var (key, piece) in new[] { ("tree", "fifth"), ("tree/walls", "walls"), ("tree/doors", "doors") })
            T.Write(Path.Combine(dir35b, key.Replace('/', Path.DirectorySeparatorChar), "spec.md"), new[] { $"PIECE: {piece}", "STATE: draft", $"PURPOSE: Be {piece}." });
        T.Write(Path.Combine(dir35b, "points", "P0001", "point.md"), new[] { "POINT: P0001", "RAISED BY: framer on app", "ABOUT: Does the player see the walls?", "FOR: owner",
            "INTERRUPT: no", "LEVEL: shape", "ROUTE: ask", "STATE: open", "", "Does the player see the walls?" });
        var e35 = new App(espalier, home35b);
        var held35 = new List<string>();
        var ready35 = Flow.Ready(e35, held35);
        bool holds35 = ready35.Any(j => j is { Role: "decomposer", Target: "tree/doors" }) && !ready35.Any(j => j is { Role: "decomposer", Target: "tree/walls" })
                       && held35.Any(n => n.StartsWith("walls is broken down once") && n.Contains("walk-through 2 (P0001)"));
        T.Write(Path.Combine(dir35b, "tree", "doors", "frame", "spec.md"), new[] { "PIECE: frame", "STATE: draft", "PURPOSE: Hold a door." });
        holds35 = holds35 && Flow.Ready(new App(espalier, home35b), new List<string>()).Any(j => j is { Role: "decomposer", Target: "tree/doors/frame" });
        T.Write(Path.Combine(dir35b, "architecture.md"), new[] { "# Architecture", "## Systems", "SYSTEM: walls : LAYER drawing : draws walls", "SYSTEM: doors : LAYER drawing : draws doors",
            "", "## Traces", "2: player -> walls (drawn) -> doors -> player", "3: player -> doors -> walls -> player" });
        holds35 = holds35 && Flow.Ready(new App(espalier, home35b), new List<string>()).Any(j => j is { Role: "decomposer", Target: "tree/doors/frame" });
        Owner.Answer(e35, new Point(e35, "P0001"), "yes");
        bool freed35 = Flow.Ready(new App(espalier, home35b), new List<string>()).Any(j => j is { Role: "decomposer", Target: "tree/walls" });
        Check(holds35 && freed35, "a system is not broken down while a walk-through traced through it waits for the owner unanswered; the other systems are, and it is once the owner answers; a piece under a system already broken down is not held");

        // 36. What was decided without the owner is a list for them to check, most rested on first. Nothing on it waits,
        // a held guess included. Leave as is says so in the ledger with the rule as it stood, and the point is on the list
        // again once its rule changes. On an answer the stand-in gave it is confirming it. A point put to the owner after
        // the stand-in answered it shows that answer as what is built on until they answer.
        var guess36 = a.Items("flags", "F").First(f => (T.Get(f.L, "STATE") ?? "held") == "held").Id;
        var mine36 = a.Points().First(p => Board.Stage(p) == "decided" && p.Last is not { ByStandIn: true });
        string Check36() => Ask.Respond(a, "GET", "/check", "", "tok", true).Content;
        string list36 = Check36(), page36 = Ask.Page(a, "tok", true, mine36.Id);
        int waits36 = a.Points().Count(p => Board.Stage(p) is "asked" or "confirm" or "question") + a.Issues().Count(i => i.State == "asked" && StandInWork.For(a, i) == null);
        int light36 = list36.IndexOf("Nothing rests on these yet");
        bool ordered36 = list36.IndexOf($">{guess36}<") is var g36 && g36 > 0 && light36 > g36 && list36.IndexOf($">{mine36.Id}<") > light36;
        var left36 = Ask.Respond(a, "POST", "/leave", $"token=tok&id={mine36.Id}", "tok", true);
        bool ledger36 = T.Read(a.Rel("ledger.md")).Any(l => l.EndsWith($"| owner | Tester | {mine36.Id} |  | 0 | left as the {mine36.RaisedByRole} decided it: {T.OneLine(mine36.RuleNow)}"));
        bool off36 = !Check36().Contains($">{mine36.Id}<") && Ask.Page(a, "tok", true, mine36.Id).Contains("You looked it over and left it as it is");
        new Point(a, mine36.Id).Set("RULE NOW", "A rule that changed after it was looked over.");
        bool back36 = Check36().Contains($">{mine36.Id}<");
        Check(ordered36 && page36.Contains("action=\"/leave\"") && page36.Contains($"<title>({waits36}) ") && list36.Contains("The guess is right") && list36.Contains("uses the piece it was made on")
              && left36.Location == $"/check?done={mine36.Id}.left" && ledger36 && off36 && back36 && new Point(a, mine36.Id).Decided,
            "what was decided without the owner is a list to check, most rested on first, and a held guess is on it and does not wait; leave as is is a line in the ledger with the rule as it stood, decides nothing, and the point is on the list again once its rule changes");
        var d36 = D35();
        var stood36 = d36.Points().First(p => Board.Stage(p) == "decided" && p.Last is { ByStandIn: true });
        bool listed36 = Ask.Respond(d36, "GET", "/check", "", "tok", true).Content.Contains($">{stood36.Id}<");
        int confirmed36 = T.Read(d36.Rel("ledger.md")).Count(l => l.EndsWith("left as the stand-in answered it"));
        Ask.Respond(d36, "POST", "/leave", $"token=tok&id={stood36.Id}&back=check", "tok", true);
        var put36 = d36.Points().First(p => p.PutToOwner.Length > 0 && p.Last is { ByStandIn: true });
        string asked36 = Ask.Page(d36, "tok", true, put36.Id);
        Check(listed36 && new Point(d36, stood36.Id).State == "answered" && T.Read(d36.Rel("ledger.md")).Count(l => l.EndsWith("left as the stand-in answered it")) == confirmed36 + 1
              && !Ask.Respond(d36, "GET", "/check", "", "tok", true).Content.Contains($">{stood36.Id}<")
              && asked36.Contains($"Built on until you answer:</b> {put36.RuleNow}") && asked36.Contains("Sure: ") && asked36.Contains("action=\"/leave\""),
            "the stand-in's answers are on the list to check, and leave as is confirms one; a point put to the owner after the stand-in answered it shows that answer as what is built on until they answer");

        // 37. The stand-in's other work: an issue that waits for the owner, a piece whose comparisons ran out, and a look
        // over what was decided with nobody asked, which overturns only what goes against something on the owner's record.
        var home37 = Path.Combine(tmp, "sixth");
        var dir37 = Path.Combine(home37, App.StateFolder);
        T.Write(Path.Combine(dir37, "app.md"), new[] { "APP: sixth", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir37, "description.md"), new[] { "A tool that draws a maze." });
        void Seats37(params string[] more) => T.Write(Path.Combine(dir37, "roles.md"), new[] { "owner: Tester", "framer: s-opus", "stand-in: s-opus", "answer-writer: s-small", "pushback: s-small", "comparer: s-opus", "builder: s-opus", "hold: cataloger" }.Concat(more));
        App D37() => new(espalier, home37);
        Point P37(string id) => new(D37(), id);
        Issue I37(string id) => new(D37(), id);
        void Point37(string id, string by, string route, params string[] more) =>
            T.Write(Path.Combine(dir37, "points", id, "point.md"), new[] { $"POINT: {id}", $"RAISED BY: {by}", $"ABOUT: Question {id}?", "FOR: owner", "INTERRUPT: no", $"PROPOSED: As proposed for {id}.",
                $"LEVEL: {(route == "decided" ? "detail" : "shape")}", $"ROUTE: {route}", $"RULE NOW: As proposed for {id}.", "STATE: open" }.Concat(more).Concat(new[] { "", $"Question {id}?" }));
        void Spec37(string piece, params string[] more) =>
            T.Write(Path.Combine(dir37, "tree", piece, "spec.md"), new[] { $"PIECE: {(piece.Length > 0 ? piece : "sixth")}", $"PURPOSE: Be {piece}." }.Concat(more));
        Spec37("", "STATE: bound");
        Spec37("floor", "STATE: bound");
        Spec37("walls", "STATE: compared", "EVIDENCE: E0001");
        T.Write(Path.Combine(dir37, "evidence", "E0001", "evidence.md"), new[] { "Every version leaves a gap." });
        foreach (int v in new[] { 1, 2, 3, 4 })
            T.Write(Path.Combine(dir37, "tree", "walls", "versions", $"v{v}", "version.md"), new[] { $"VERSION: walls/v{v}", "BUILT BY: s-opus", "RAN: it ran" }.Concat(v < 3 ? new[] { $"SUPERSEDED: {Flow.Faulty}: E0001" } : Array.Empty<string>()));
        T.Write(Path.Combine(dir37, "calls", "0001-comparer", "call.md"), new[] { "ROLE: comparer", "TARGET: tree/walls", "MODEL: s-opus", "VARIANT: ", "RESULT: ok" });
        T.Write(Path.Combine(dir37, "calls", "0001-comparer", "reply.md"), new[] { "EVIDENCE: E0001", "FORWARD: NONE", "POINTS: P0009" });
        Point37("P0001", "framer on app", "ask");
        var own37 = P37("P0001");
        own37.NewAnswer("Tester", "Never leave a gap in a wall.", "current").Put("RULE AS READ", "A wall never has a gap.");
        own37.SaveAnswers();
        own37.Set("STATE", "answered");
        Point37("P0009", "comparer on walls", "ask");
        string Issue37(string about, string by, params string[] on)
        {
            var i = D37().NewIssue(about, by, "", on, "", "");
            T.Set(i.L, "WEIGHT", "serious");
            i.Set("STATE", "asked");
            return i.Id;
        }
        string gap37 = Issue37("A wall has a gap.", "examiner on walls", "floor");
        List<string> For37() => Flow.Ready(D37(), new List<string>()).Where(j => j.Role == Flow.StandInName && j.Target != "app" && j.Target[0] != 'P').Select(j => j.Target).OrderBy(x => x, StringComparer.Ordinal).ToList();

        // Which reach the stand-in, at each setting. The comparer's question holds the piece only until the stand-in has answered it.
        Seats37("ask: nothing");
        Flow.Tidy(D37());
        bool held37 = !For37().Contains("tree/walls") && T.Get(D37().FindNode("walls")!.L, "ASKED") == null;
        var nine37 = P37("P0009");
        nine37.NewAnswer("stand-in (s-opus)", "(b)", "read back").Put("RULE AS READ", "Otherwise.");
        nine37.SaveAnswers();
        Flow.Tidy(D37());
        var nothing37 = For37();
        Seats37("ask: critical"); var critical37 = For37();
        Seats37("ask: shape"); var shape37 = For37();
        Seats37("ask: shape", "wait: 2h");
        bool fresh37 = For37().Count == 0;
        I37(gap37).Set("ASKED", DateTimeOffset.Now.AddHours(-3).ToString("yyyy-MM-ddTHH:mm:sszzz"));
        var late37 = For37();
        Check(held37 && nothing37.SequenceEqual(new[] { gap37, "tree/walls" }) && critical37.SequenceEqual(new[] { "tree/walls" }) && shape37.Count == 0 && fresh37 && late37.SequenceEqual(new[] { gap37 }),
            "an issue that waits for the owner is the stand-in's only at ask: nothing, and a piece whose comparisons ran out at critical too, once the stand-in has answered what the comparer asked; with a wait line either is after that long");

        async Task<string> Stand37(string target, string says, string variant = "")
        {
            standInSays = says;
            var app = D37();
            var j = new Job(Flow.StandInName, target, "s-opus", variant);
            var (d, r) = await Scheduler.Start(app, j, CancellationToken.None);
            standInSays = "";
            task37 = T.ReadText(Path.Combine(d, "task.md"));
            return Scheduler.Finish(app, j, d, r);
        }
        const string Why37 = "FROM: P0001\nSURE: low\nWHY: The owner wants no gaps.\n";

        // Issues.
        Seats37("ask: nothing");
        string board37 = Board.Write(D37(), new List<Job>(), Array.Empty<Job>(), new List<string>());
        bool deciding37 = board37.Contains("Being decided by the stand-in") && !board37.Contains("Issues waiting on");
        string fixed37 = await Stand37(gap37, "DECIDE: fix\nTO FIX: Close it.\n" + Why37);
        bool sent37 = I37(gap37) is { State: "fix", Rounds: 1 } f37 && T.Get(f37.L, "TO FIX") == "Close it." && T.All(f37.L, "OWNER SAID").Count == 0 && T.Get(f37.L, "ASKED") == null
                      && T.Get(f37.L, StandInWork.Said) is { } said37 && said37.StartsWith("fix | The owner wants no gaps. | P0001 | low | stand-in (s-opus)") && T.Get(D37().FindNode("floor")!.L, "STATE") == "bound"
                      && task37.Contains("DECIDE THIS ISSUE") && task37.Contains("record.md") && task37.Contains("the spec of floor");
        bool listed37 = Board.Write(D37(), new List<Job>(), Array.Empty<Job>(), new List<string>()).Contains("Issues, pieces and guesses the stand-in decided for you");
        I37(gap37).Set("STATE", "asked");
        Flow.Tidy(D37());
        string again37 = await Stand37(gap37, "DECIDE: fix\n" + Why37);
        bool twice37 = I37(gap37).State == "asked" && T.Get(I37(gap37).L, "PUT TO OWNER") != null && !For37().Contains(gap37)
                       && Board.Write(D37(), new List<Job>(), Array.Empty<Job>(), new List<string>()) is var b37 && b37.Contains("Issues waiting on") && b37.Contains("Put to you because the stand-in had it fixed once");
        Check(deciding37 && fixed37.StartsWith("ok") && sent37 && listed37 && again37.Contains("put to the owner") && twice37,
            "the stand-in decides an issue in the owner's place, and says so on it in its own name; it has one fixed once, and where that did not mend it and it would fix it again, the issue is put to the owner, at every setting");
        Owner.DecideIssue(D37(), gap37, "later", "It can wait.", "Tester");
        string record37 = Roles.Record(D37());
        Check(I37(gap37) is { State: "later" } l37 && T.All(l37.L, StandInWork.Said).Count == 0 && T.Get(l37.L, "PUT TO OWNER") == null && record37.Contains("THE STAND-IN HAD SAID: fix |") && record37.Contains("THE OWNER DECIDED: later (Tester"),
            "what the owner decides about an issue replaces what the stand-in said, and both are on the record it is shown");

        string mine37 = Issue37("The floor is dull.", "owner (Tester, 2026-12-22)", "floor");
        string left37 = await Stand37(mine37, "DECIDE: drop\n" + Why37);
        string rule37 = Issue37("The rule is wrong.", "examiner on walls", "walls");
        I37(rule37).Set("NEW RULE", "P0001 : A wall may have a gap.");
        string yours37 = await Stand37(rule37, "DECIDE: rule\n" + Why37);
        string free37 = Issue37("The other rule is wrong.", "examiner on walls", "walls");
        I37(free37).Set("NEW RULE", "P0009 : Never otherwise.");
        string changed37 = await Stand37(free37, "DECIDE: rule\n" + Why37);
        string dropped37 = Issue37("The wall hums.", "examiner on walls", "walls");
        await Stand37(dropped37, "DECIDE: drop\n" + Why37);
        Check(left37.Contains("put to the owner") && I37(mine37).State == "asked" && yours37.Contains("that rule is yours") && I37(rule37).State == "asked" && P37("P0001").Answers.Count == 1
              && changed37.StartsWith("ok (the stand-in changed") && I37(free37).State == "dropped" && P37("P0009").Last is { ByStandIn: true, Status: "new" } n37 && n37.Get("AS TYPED") == "Never otherwise." && I37(dropped37).State == "dropped",
            "the stand-in drops no issue the owner found and changes no rule the owner gave: those are put to them; a rule they did not give it may change, and that is read back like any answer");

        // A piece whose comparisons ran out.
        string nowhere37 = await Stand37("tree/walls", "CHOOSE: v1\n" + Why37);
        string rebuilt37 = await Stand37("tree/walls", "CHOOSE: BUILD AGAIN\nTO FIX: Draw the corners last.\n" + Why37);
        var walls37 = D37().FindNode("walls")!;
        bool anew37 = nowhere37.StartsWith("unusable") && walls37.State == "bound" && walls37.Live().Count == 0 && T.Get(walls37.L, "FAULTS") == "E0001" && T.Get(walls37.L, "ASKED") == null;
        var (told37, toldReply37) = await Scheduler.Start(D37(), new Job("builder", "tree/walls", "s-opus", "v5"), CancellationToken.None);
        bool shown37 = T.ReadText(Path.Combine(told37, "task.md")).Contains("Draw the corners last.");
        Scheduler.Finish(D37(), new Job("builder", "tree/walls", "s-opus", "v5"), told37, toldReply37);
        void RunOut37()
        {
            var w = D37().FindNode("walls")!;
            T.Remove(w.L, "CHOSEN");
            T.Set(w.L, "EVIDENCE", "E0001");
            w.Set("STATE", "compared");
            // The point its comparer raised is being read back again: here it is settled.
            P37("P0009").Set("STATE", "answered");
            Flow.Tidy(D37());
        }
        RunOut37();
        string more37 = await Stand37("tree/walls", "CHOOSE: BUILD AGAIN\n" + Why37);
        bool toOwner37 = more37.Contains("put to the owner") && !For37().Contains("tree/walls") && D37().FindNode("walls")!.State == "compared";
        Check(anew37 && shown37 && toOwner37,
            "the stand-in may have a piece whose comparisons ran out built once more, and its builder is told what to do differently; when that runs out too and it would build again, the piece is put to the owner");
        T.Remove((walls37 = D37().FindNode("walls")!).L, "PUT TO OWNER");
        walls37.Save();
        string chose37 = await Stand37("tree/walls", "CHOOSE: v5\n" + Why37);
        walls37 = D37().FindNode("walls")!;
        Check(chose37.Contains("chose walls/v5") && walls37.State == "chosen" && walls37.Chosen == "walls/v5" && (T.Get(walls37.L, "CHOSEN BY") ?? "").StartsWith("stand-in (s-opus)") && T.Get(walls37.L, "ASKED") == null && T.Get(walls37.L, StandInWork.BuildAgain) == null
              && Board.Write(D37(), new List<Job>(), Array.Empty<Job>(), new List<string>()).Contains("espalier choose walls <version>"),
            "or it chooses one of its versions, which is then the chosen one as if the owner had chosen it, and is listed for them");

        // The look over what was decided.
        for (int k = 20; k < 24; k++) Point37($"P00{k}", "builder on walls", "decided");
        T.Write(Path.Combine(dir37, "flags", "F0001.md"), new[] { "FLAG: F0001", "BY: floor/v1", "ASSUMED: a gap is fine", "STATE: held" });
        T.Write(Path.Combine(dir37, "flags", "F0002.md"), new[] { "FLAG: F0002", "BY: Espalier", "ON: floor", "ASSUMED: floor still fits", "STATE: held" });
        bool idle37 = StandInWork.LookDue(D37(), false) && !StandInWork.LookDue(D37(), true) && StandInWork.Unlooked(D37()).Count == 5;
        for (int k = 24; k < 30; k++) Point37($"P00{k}", "builder on walls", "decided");
        idle37 = idle37 && StandInWork.LookDue(D37(), true);
        Seats37("ask: shape");
        bool ready37 = Flow.Ready(D37(), new List<string>()).Any(j => j is { Role: Flow.StandInName, Target: "app", Variant: StandInWork.Look });
        var bare37 = new App(espalier, home35b);
        T.Write(Path.Combine(dir35b, "points", "P0003", "point.md"), new[] { "POINT: P0003", "RAISED BY: builder on doors", "ABOUT: Grey?", "FOR: owner", "LEVEL: detail", "ROUTE: decided", "RULE NOW: Grey.", "STATE: open" });
        bool some37 = StandInWork.LookDue(bare37, false);
        T.WriteText(new Point(bare37, "P0001").File.Replace("point.md", "answers.md"), "");
        bool none37 = StandInWork.Unlooked(bare37).Count == 1 && !StandInWork.LookDue(bare37, false);
        Check(idle37 && ready37 && some37 && none37,
            "what was decided with nobody asked is looked over at every setting, once enough of it has gathered or nothing else is ready; with nothing on the owner's record there is nothing to hold it against, and no call is made");
        string looked37 = await Stand37("app", "OVERTURN: P0020\nANSWER: No gap.\nFROM: P0001\nSURE: high\nWHY: It leaves a gap.\n\nOVERTURN: P0021\nANSWER: Blue.\nFROM: my own judgment\nSURE: high\nWHY: Nicer.\n\n" +
            "OVERTURN: F0001\nANSWER: A gap is not fine.\nFROM: P0001\nSURE: high\nWHY: They said so.\n\nOVERTURN: P0022\nANSWER: Blue.\nFROM: P0777\nSURE: high\nWHY: Not there.\n", StandInWork.Look);
        var flag37 = T.Read(Path.Combine(dir37, "flags", "F0001.md"));
        var floor37 = D37().FindNode("floor")!;
        Check(looked37.Contains("overturned: P0020, F0001") && looked37.Contains("P0021, P0022") && P37("P0020") is { Route: "ask", Last: { ByStandIn: true, Status: "new" } o37 } && o37.Get("FROM") == "P0001"
              && P37("P0021").Decided && P37("P0021").Answers.Count == 0 && P37("P0022").Decided && T.Get(flag37, "STATE") == "overturned" && (T.Get(floor37.L, "STALE BECAUSE") ?? "").Contains("A gap is not fine")
              && task37.Contains("LOOK OVER WHAT WAS DECIDED") && task37.Contains("a gap is fine") && !task37.Contains("floor still fits"),
            "a detail or a guess is overturned only where what it goes against is on the owner's record; one overturned on the stand-in's own judgment, or on something that is not there, stays as it was; what is overturned is answered and read back");
        bool seen37 = StandInWork.Unlooked(D37()).Count == 0;
        P37("P0023").Set("RULE NOW", "Something else.");
        seen37 = seen37 && StandInWork.Unlooked(D37()).Select(x => x.Id).SequenceEqual(new[] { "P0023" });
        Owner.Decide(D37(), true, "F0001", "confirmed", "Tester");
        Check(seen37 && T.Get(T.Read(Path.Combine(dir37, "flags", "F0001.md")), "STATE") == "confirmed" && Roles.Record(D37()).Contains("THE OWNER CONFIRMED IT"),
            "what was looked over is not looked over again until its rule changes, and a guess the stand-in overturned can still be confirmed by the owner");
        // The owner left a detail as it is: that is their word on it, and the stand-in does not go over it.
        Point37("P0030", "builder on walls", "decided");
        bool before37 = StandInWork.Unlooked(D37()).Any(x => x.Id == "P0030");
        Owner.Leave(D37(), P37("P0030"), "Tester");
        bool after37 = StandInWork.Unlooked(D37()).Any(x => x.Id == "P0030");
        P37("P0030").Set("RULE NOW", "A rule that changed since.");
        Check(before37 && !after37 && StandInWork.Unlooked(D37()).Any(x => x.Id == "P0030"),
            "a detail the owner looked over and left as it is is not looked over by the stand-in, unless its rule changed since");
        P37("P0030").Set("STATE", "superseded");
        string unusable37 = await Stand37("app", "Nothing goes against it.", StandInWork.Look);
        Check(unusable37.StartsWith("unusable") && StandInWork.Unlooked(D37()).Count == 1, "a look with no OVERTURN line is not taken, and what it was shown is shown again");

        // 38. The persistent run: with nothing to do it rests, says what it waits on, and goes on when something is ready.
        var now38 = new DateTimeOffset(2026, 12, 22, 23, 30, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 22, 23, 30, 0)));
        bool Refused38(string s) { try { Persistent.When(s, now38); return false; } catch (EspalierError) { return true; } }
        Check(Persistent.When("07:00", now38).DateTime == new DateTime(2026, 12, 23, 7, 0, 0) && Persistent.When("23:45", now38).DateTime == new DateTime(2026, 12, 22, 23, 45, 0)
              && Persistent.When("2026-12-24 7:00", now38).DateTime == new DateTime(2026, 12, 24, 7, 0, 0) && Refused38("2026-12-20 07:00") && Refused38("tomorrow") && Refused38("25:00")
              && Persistent.Split("\"C:/a b/toast.exe\" -File x.ps1").SequenceEqual(new[] { "C:/a b/toast.exe", "-File", "x.ps1" })
              && Persistent.Plain("maze: P0001 waits: \"a\" & del %TEMP% | $(x) `y` ^\nz") == "maze: P0001 waits: a del TEMP x y z" && Persistent.Plain("--x /y") == "x /y" && Persistent.Plain(new string('a', 300)).Length <= 200,
            "a persistent run goes until a time, the next one to come, or a date with a time; and what a notice puts on a command line holds nothing a shell or a batch file would act on");

        var home38 = Path.Combine(tmp, "seventh");
        var dir38 = Path.Combine(home38, App.StateFolder);
        T.Write(Path.Combine(dir38, "app.md"), new[] { "APP: seventh", "PACK: ../pack", "CODE: code" });
        T.Write(Path.Combine(dir38, "description.md"), new[] { "A tool that draws a maze." });
        // Written here without the lock that a command would take, so the run may be reading the file: then it is tried again.
        void Put38(string path, params string[] lines)
        {
            for (int i = 0; ; i++)
                try { T.Write(path, lines); return; } catch (IOException) when (i < 100) { Thread.Sleep(20); }
        }
        FileStream Held38(string f)
        {
            for (int i = 0; ; i++)
                try { return new FileStream(Path.Combine(dir38, f), FileMode.Open, FileAccess.ReadWrite, FileShare.None); } catch (IOException) when (i < 100) { Thread.Sleep(20); }
        }
        void Seats38(string standIn, params string[] more) => Put38(Path.Combine(dir38, "roles.md"), new[] { "owner: Tester", "framer: s-opus", $"stand-in: {standIn}", "answer-writer: s-small", "pushback: s-small", "hold: cataloger" }.Concat(more).ToArray());
        void Point38(string id) => Put38(Path.Combine(dir38, "points", id, "point.md"), new[] { $"POINT: {id}", "RAISED BY: framer on app", $"ABOUT: Question {id}?", "FOR: owner", "INTERRUPT: no",
            $"PROPOSED: As proposed for {id}.", "LEVEL: shape", "ROUTE: ask", $"RULE NOW: As proposed for {id}.", "STATE: open", "", $"Question {id}?", "(a) As proposed.", "(b) Otherwise." });
        App D38() => new(espalier, home38);
        string Rel38(string f) => Path.Combine(dir38, f);
        string Shared38(string f)
        {
            try { using var s = new FileStream(Rel38(f), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); using var r = new StreamReader(s); return r.ReadToEnd().Replace("\r\n", "\n"); }
            catch (IOException) { return ""; }
        }
        // Once one thing did not come about, what follows from it is not waited for as long.
        int tries38 = 400;
        async Task<bool> Soon38(Func<bool> so)
        {
            for (int i = 0; i < tries38; i++) { try { if (so()) return true; } catch (IOException) { } await Task.Delay(25); }
            tries38 = 20;
            return false;
        }
        bool Resting38() => Shared38("run.md").Contains("STATE: resting since");
        var roles38 = new HashSet<string> { Flow.StandInName, "answer-writer", "pushback" };
        var notices38 = new List<string>();
        string[] Notices38() { lock (notices38) return notices38.ToArray(); }
        var (every38, gap38, read38) = (Persistent.LookEvery, Persistent.NoticeGap, Persistent.ReadEvery);
        // The whole state is not read again by the clock at first: what a person says has to wake it by itself.
        Persistent.ReadEvery = TimeSpan.FromHours(1);
        Persistent.LookEvery = TimeSpan.FromMilliseconds(50);
        Persistent.NoticeGap = TimeSpan.Zero;
        Persistent.Taken = x => { lock (notices38) notices38.Add(x); };

        Seats38("s-opus", "ask: shape");
        Point38("P0001");
        var app38 = D38();
        var run38 = Scheduler.Run(app38, 4, roles38, false, TextWriter.Null, keep: new Persistent(app38));
        bool rested38 = await Soon38(() => Resting38() && Shared38("board.md").Contains("It is resting since"));
        string status38 = Persistent.Status(D38()) ?? "";
        int idleCalls38 = D38().Calls().Count;
        await Task.Delay(300);
        bool quiet38 = !run38.IsCompleted && D38().Calls().Count == idleCalls38 && Notices38().Length == 0;
        Check(rested38 && quiet38 && idleCalls38 == 0 && status38.Contains("until it is stopped") && status38.Contains("Nothing is ready.") && status38.Contains("Not answered yet, with nothing held up by it: P0001.") && !status38.Contains("Waiting on"),
            "a persistent run with nothing to do rests in place of ending: it makes no call, the board says since when, and that a question holds nothing up where what was proposed is built on, and what already waited when it began sends no notice");

        Owner.Answer(D38(), new Point(D38(), "P0001"), "(b)", "Tester");
        bool woke38 = await Soon38(() => new Point(D38(), "P0001").Last is { Status: "read back" } && Resting38());
        bool slow38 = !Notices38().Any(n => n.Contains("P0002"));
        Point38("P0002");
        await Task.Delay(300);
        slow38 = slow38 && !Notices38().Any(n => n.Contains("P0002"));
        Persistent.ReadEvery = TimeSpan.Zero;
        bool told38 = await Soon38(() => Notices38().Any(n => n == "seventh: P0002 waits for you: Question P0002?"));
        // A look that finds what it has already said says nothing.
        await Task.Delay(300);
        Check(woke38 && slow38 && told38 && Notices38().Count(n => n.Contains("P0002")) == 1,
            "what a person says wakes it at once, and it rests again; the rest of the state is read again now and then; what begins to wait for a person sends one notice, once");

        // A file held by another program, as an editor or a scanner may for a moment.
        bool troubled38, over38;
        using (Held38("points/P0002/point.md"))
            troubled38 = await Soon38(() => Shared38("run.log").Contains("The state could not be read"));
        over38 = await Soon38(() => Shared38("run.md").Contains("WHY: Nothing is ready."));
        Put38(Rel38("roles.md"), "");
        await Task.Delay(200);
        Check(troubled38 && over38 && !run38.IsCompleted && !Shared38("run.log").Contains("roles.md was changed"),
            "a state file that another program holds does not end it: it says so and looks again; and a roles.md that is being saved is not read while it is empty");

        // The setting is changed while it rests, to a stand-in on a tool that cannot be called, and then to one that can.
        Seats38("s-far", "ask: nothing");
        bool blocked38 = await Soon38(() => Resting38() && Shared38("run.md").Contains("WAITING ON: far, which cannot be called and is tried again at") && Notices38().Contains("seventh: nothing can run, because far cannot be called"));
        await Task.Delay(300);
        bool once38 = Notices38().Count(n => n.Contains("cannot be called")) == 1;
        Seats38("s-opus", "ask: nothing");
        bool stood38 = await Soon38(() => new Point(D38(), "P0002").Last is { ByStandIn: true, Status: "read back" or "current" } && Resting38());
        Check(blocked38 && once38 && stood38 && Shared38("run.log").Contains("roles.md was changed, and is read again. ask: nothing"),
            "a change to roles.md holds from its next look: the ask line hands what waited to the stand-in; where all that is ready needs a tool that cannot be called it rests, names the tool, and says so once");

        string asked38 = Owner.Stop(D38(), "Tester");
        bool ended38 = await Task.WhenAny(run38, Task.Delay(10000)) == run38;
        string log38 = Shared38("run.log");
        Check(asked38.StartsWith("Asked the run to stop") && ended38 && await run38 == 0 && !File.Exists(Rel38("run.md")) && Persistent.Status(D38()) == null && !Shared38("board.md").Contains("persistent run")
              && log38.Contains("Stopped as asked.") && log38.Contains("  rests   Nothing is ready.") && log38.Split('\n').Where(l => l.Length > 0).All(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d")),
            "it ends when it is asked to stop, and the board no longer speaks of it; what it printed is in run.log, each line with its time");

        // A point that can be answered before its question is written: it waits for a person only where it will be put to them.
        void Early38(string id, string by) => Put38(Path.Combine(dir38, "points", id, "point.md"), new[] { $"POINT: {id}", $"RAISED BY: {by}", $"ABOUT: Question {id}?", "FOR: owner", "INTERRUPT: no",
            "LEVEL: shape", "STATE: open", "", $"Question {id}?" });
        bool Waits38(string id) => Persistent.OnPeople(D38()).Any(w => w.Id == id);
        Early38("P0003", "framer on app");
        Early38("P0004", "comparer on seventh");
        bool early38 = Board.Early(D38().Points()).Count(p => p.Id is "P0003" or "P0004") == 2;
        bool none38 = !Waits38("P0003") && !Waits38("P0004");
        Seats38("s-opus", "ask: critical");
        bool some38 = Waits38("P0003") && !Waits38("P0004");
        Seats38("s-opus", "ask: shape");
        bool all38 = Waits38("P0003") && Waits38("P0004");
        Seats38("s-opus", "ask: nothing");
        Directory.Delete(Path.Combine(dir38, "points", "P0003"), true);
        Directory.Delete(Path.Combine(dir38, "points", "P0004"), true);
        Check(early38 && none38 && some38 && all38,
            "a point that can be answered before its question is written is said to wait for a person only where roles.md puts it to them: the stand-in takes the others once the question is written");
        T.Write(Rel38("run.md"), new[] { "RUN: going since then, until it is stopped", "PROCESS: 999999", "STATE: working" });
        bool gone38 = Persistent.Status(D38()) == null;
        File.Delete(Rel38("run.md"));

        // Until a time, and until a build is kept.
        var app38b = D38();
        var timed38 = Scheduler.Run(app38b, 4, roles38, false, TextWriter.Null, keep: new Persistent(app38b) { Until = DateTimeOffset.Now.AddSeconds(1) });
        bool timeUp38 = await Task.WhenAny(timed38, Task.Delay(10000)) == timed38;
        void Built38(string v, params string[] more) => Put38(Rel38($"tree/versions/{v}/version.md"), new[] { $"VERSION: seventh/{v}", "BUILT BY: s-opus" }.Concat(more).ToArray());
        T.Write(Rel38("tree/spec.md"), new[] { "PIECE: seventh", "PURPOSE: Be a maze.", "STATE: bound" });
        Built38("v1", "KEPT: 2026-12-22T01:00:00-05:00 : before this run");
        var app38c = D38();
        var untilKept38 = Scheduler.Run(app38c, 4, roles38, false, TextWriter.Null, keep: new Persistent(app38c, "kept"));
        bool goesOn38 = await Soon38(Resting38);
        await Task.Delay(300);
        goesOn38 = goesOn38 && !untilKept38.IsCompleted;
        Built38("v2", $"KEPT: {T.Now()} : examined, and nothing is left to fix");
        bool keptEnds38 = await Task.WhenAny(untilKept38, Task.Delay(10000)) == untilKept38;
        Check(gone38 && timeUp38 && goesOn38 && keptEnds38 && Notices38().Contains("seventh: a build to try was kept, seventh/v2") && Shared38("run.log").Contains("Ending, because a build was kept"),
            "it ends at the time it was given, or once a build is kept that was not kept before it began, which sends a notice; a run that was cut off is not said to be going");
        (Persistent.LookEvery, Persistent.NoticeGap, Persistent.ReadEvery, Persistent.Taken) = (every38, gap38, read38, null);

        // 39. The rest of the page: the pieces, the history, the search and the evidence, which only read, and what is
        // decided there about issues, the build to try, requests to the platform and pieces. Each button does what the
        // command does, and the page after it says what the command would have printed.
        var home39 = Path.Combine(tmp, "eighth");
        var dir39 = Path.Combine(home39, App.StateFolder);
        void W39(string file, params string[] lines) => T.Write(Path.Combine(dir39, file.Replace('/', Path.DirectorySeparatorChar)), lines);
        App D39() => new(espalier, home39);
        W39("app.md", "APP: eighth", "PACK: ../pack", "CODE: code");
        W39("description.md", "A tool that draws a maze.");
        W39("roles.md", "owner: Tester", "framer: s-opus", "stand-in: s-opus", "ask: nothing", "comparer: s-opus", "builder: s-opus", "repair: s-opus", "hold: repair, cataloger");
        W39("architecture.md", "# Architecture", "## Layers", "LAYER: model : (core) the walls", "LAYER: view : (screen) what is drawn",
            "## Systems", "SYSTEM: walls : LAYER model : draws walls", "SYSTEM: doors : LAYER view : shows doors", "SYSTEM: roof : LAYER view : covers it");
        W39("points/P0001/point.md", "POINT: P0001", "RAISED BY: framer on app", "ABOUT: How thick is a wall?", "FOR: owner", "INTERRUPT: no", "PROPOSED: One brick.", "LEVEL: detail", "ROUTE: decided", "RULE NOW: One brick.", "STATE: open");
        W39("tree/spec.md", "PIECE: eighth", "PURPOSE: Draw a maze.", "USES: piece walls", "USES: piece doors", "STATE: chosen", "CHOSEN: eighth/v1");
        W39("tree/versions/v1/version.md", "VERSION: eighth/v1", "BUILT BY: s-opus", "RAN: it ran", $"{Flow.Kept}: 2026-12-01T09:00:00-05:00 : it was examined (E0001) and nothing was left to fix");
        W39("tree/walls/spec.md", "PIECE: walls", "LAYER: model", "PURPOSE: Draw `every` wall.", "EVIDENCE: E0001", "STATE: chosen", "CHOSEN: walls/v2");
        foreach (int v in new[] { 1, 2 }) W39($"tree/walls/versions/v{v}/version.md", $"VERSION: walls/v{v}", "BUILT BY: s-opus", $"RAN: it drew {v} walls");
        W39("tree/doors/spec.md", "PIECE: doors", "LAYER: view", "PURPOSE: Show a door in a wall.", "USES: piece walls : a door is cut in one", "STATE: bound");
        W39("requests/R0001.md", "REQUEST: R0001", "KIND: lacks", "WHAT: A door that turns.", "WHERE: src/Door.cs", "WAITING: doors", "STATE: open", "RAISED BY: binder on tree/doors");
        W39("requests/R0002.md", "REQUEST: R0002", "KIND: lacks", "WHAT: A window.", "WHERE: src/Window.cs", "WAITING: NONE", "STATE: open", "RAISED BY: binder on tree/walls");
        W39("evidence/E0001/evidence.md", "# What was run", "- Walls were drawn", "  on all three floors.");
        W39("evidence/E0001/out/page.html", "<script>alert(1)</script>");
        File.WriteAllBytes(Path.Combine(dir39, "evidence", "E0001", "out", "shot.png"), new byte[] { 1, 2, 3 });
        // Something that moved, recorded as three pictures 80 ms apart, numbered without zeros, and once as one file.
        W39("evidence/E0001/out/burst-v2.frames/frames.md", "SHOWS: Sparks leave a `square` and fade.", "EVERY: 80 ms");
        foreach (int n in new[] { 9, 10, 2 }) File.WriteAllBytes(Path.Combine(dir39, "evidence", "E0001", "out", "burst-v2.frames", $"{n}.png"), new[] { (byte)n });
        File.WriteAllBytes(Path.Combine(dir39, "evidence", "E0001", "flight.webm"), new byte[] { 4, 5, 6 });
        // A WebP file says in its 21st byte whether it holds moving pictures. One that does is a recording, and one that does not is a picture.
        byte[] Webp39(byte flags) => "RIFF\0\0\0\0WEBPVP8X\0\0\0\0"u8.ToArray().Append(flags).ToArray();
        File.WriteAllBytes(Path.Combine(dir39, "evidence", "E0001", "spin.webp"), Webp39(0x12));
        File.WriteAllBytes(Path.Combine(dir39, "evidence", "E0001", "still.webp"), Webp39(0x10));
        W39("issues/I0001.md", "ISSUE: I0001", "ABOUT: A door has a gap.", "FOUND BY: examiner on eighth", "ON: doors", "SEEN ON: eighth/v1", "EVIDENCE: E0001", "WEIGHT: serious", "TO FIX: Close `it`.", "STATE: asked", $"{StandInWork.Put}: it had it fixed once");
        W39("issues/I0002.md", "ISSUE: I0002", "ABOUT: A door creaks.", "FOUND BY: examiner on eighth", "ON: doors", "WEIGHT: serious", "STATE: asked");
        W39("issues/I0003.md", "ISSUE: I0003", "ABOUT: A door is dull.", "FOUND BY: examiner on eighth", "ON: doors", "WEIGHT: minor", "RANK: 1", "STATE: later");
        W39("issues/I0004.md", "ISSUE: I0004", "ABOUT: A door is slow.", "FOUND BY: examiner on eighth", "ON: doors", "WEIGHT: serious", "STATE: asked", $"{StandInWork.Put}: it had it fixed once");
        // 160 lines of the roles, then three things a person did, 5 and then 45 minutes apart.
        W39("ledger.md", Enumerable.Range(0, 160).Select(i => $"2026-12-01T08:00:{i % 60:00}-05:00 | builder | s-opus | walls |  | 0 | ok {i:000}")
            .Concat(new[] { "10:00", "10:05", "10:50" }.Select((t, i) => $"2026-12-01T{t}:00-05:00 | owner | Tester | P0001 |  | 0 | answered {i}")).ToArray());

        var runs39 = new PageRuns();
        (string Status, string Type, string Content, string? Location) Get39(string at) => Ask.Respond(D39(), "GET", at, "", "tok", runs39);
        (string Status, string Type, string Content, string? Location) Post39(string at, params (string Name, string Value)[] form) =>
            Ask.Respond(D39(), "POST", at, string.Join("&", form.Prepend((Name: "token", Value: "tok")).Select(f => $"{f.Name}={Uri.EscapeDataString(f.Value)}")), "tok", runs39);
        string All39() => string.Join("\n", Directory.GetFiles(dir39, "*", SearchOption.AllDirectories).Where(f => !Path.GetFileName(f).StartsWith('.')).OrderBy(f => f, StringComparer.Ordinal).Select(f => f + "\n" + File.ReadAllText(f)));
        string Get(string file, string label) => T.Get(T.Read(D39().Rel(file)), label) ?? "";
        bool Last39(string says) => T.Read(D39().Rel("ledger.md")).Last(l => l.Length > 0).EndsWith(says);
        string was39 = All39();

        string pieces39 = Get39("/pieces/").Content, walls39 = Get39("/pieces/walls").Content, doors39 = Get39("/pieces/doors").Content, v39 = Get39("/pieces/walls/v2").Content;
        Check(pieces39.IndexOf("<h2>view</h2>") is > 0 and var view39 && pieces39.IndexOf("<h2>model</h2>") > view39 && pieces39.Contains("roof<i>not specified yet</i>") && pieces39.Contains("assembled, v1")
              && pieces39.Contains("It waits on the platform: <a href=\"/R0001\">R0001</a> (open), A door that turns.") && doors39.Contains("What holds it back") && doors39.Contains("A door has a gap.")
              && walls39.Contains("Draw <code>every</code> wall.") && walls39.Contains("href=\"/pieces/walls/v1\"") && walls39.Contains("<b>chosen</b>") && walls39.Contains("<dt>Used by</dt><dd><a href=\"/pieces/tree\">eighth</a><br><a href=\"/pieces/doors\">doors</a>")
              && walls39.Contains("href=\"/evidence/E0001\"") && v39.Contains("it drew 2 walls") && Get39("/pieces/nothing").Content.Contains("There is no piece nothing here."),
            "the pieces are listed by layer with where each stands, and one the architecture names with no spec yet; a piece shows its versions, what uses it, its evidence and its issues, and one not built says what holds it back");

        string people39 = Get39("/history?who=you").Content, first39 = Get39("/history").Content, older39 = Get39("/history?who=all&before=13").Content, one39 = Get39("/history?on=answered+P0001").Content;
        Check(people39.Contains("answered 2") && !people39.Contains("ok 159") && people39.Contains("about 5 minutes") && first39.IndexOf("answered 2") is > 0 and var top39 && first39.IndexOf("ok 159") > top39
              && first39.Contains("ok 013") && !first39.Contains("ok 012") && first39.Contains("before=13") && older39.Contains("ok 012") && older39.Contains("ok 000") && !older39.Contains("ok 013") && !older39.Contains(">Older<")
              && one39.Contains("3 lines"),
            "the history has the newest first, a page at a time, by person or by what a line names; the time people spent leaves out a long gap");

        bool straight39 = Get39("/search?q=p1").Location == "/P0001" && Get39("/search?q=I0003").Location == "/I0003" && Get39("/search?q=doors").Location == "/pieces/doors" && Get39("/search?q=walls+v2").Location == "/pieces/walls/v2";
        string words39 = Get39("/search?q=turns+door").Content, none39 = Get39("/search?q=I0099").Content;
        string evidence39 = Get39("/evidence/E0001").Content, html39 = Get39("/evidence/E0001/out/page.html").Content;
        string outside39 = Get39("/evidence/E0001/..%2F..%2Fapp.md").Content, shot39 = Get39("/evidence/E0001/out/shot.png").Content;
        Check(straight39 && words39.Contains("href=\"/R0001\"") && words39.Contains("<mark>turns</mark>") && !words39.Contains("href=\"/R0002\"") && none39.Contains("There is no I0099 here.")
              && evidence39.Contains("Walls were drawn on all three floors.") && evidence39.Contains("href=\"/evidence/E0001/out/page.html\"") && html39.Contains("&lt;script&gt;alert(1)") && !html39.Contains("<script>alert(1)")
              && shot39.Contains("data:image/png;base64,AQID") && outside39.Contains("There is no file") && !outside39.Contains("PACK: ../pack"),
            "a search for an id, a piece or a version goes straight to it, and one for words finds what has them all; evidence shows its record and its files, a page among them as text, and no file outside its folder");
        // The pictures 2, 9 and 10 hold those numbers as their one byte: Ag==, CQ== and Cg== in the page.
        string film39 = Get39("/evidence/E0001/flight.webm").Content, all39 = Get39("/recordings").Content;
        int two39 = evidence39.IndexOf("base64,Ag==", StringComparison.Ordinal), nine39 = evidence39.IndexOf("base64,CQ==", StringComparison.Ordinal), ten39 = evidence39.IndexOf("base64,Cg==", StringComparison.Ordinal);
        Check(evidence39.Contains("<h2>What was recorded</h2>") && evidence39.Contains("<b>burst-v2</b> Sparks leave a `square` and fade.") && evidence39.Contains("3 pictures, 80 ms apart, 0.2 seconds")
              && evidence39.Contains("--n:3;animation-duration:240ms;animation-timing-function:steps(3)") && two39 > 0 && two39 < nine39 && nine39 < ten39
              && evidence39.Contains("<li>out/burst-v2.frames, 3 pictures, played above</li>") && !evidence39.Contains("<li><a href=\"/evidence/E0001/out/burst-v2.frames/")
              && evidence39.Contains("href=\"/evidence/E0001/out/burst-v2.frames/10.png\">3</a>") && evidence39.Contains("<video class=\"shot\" controls loop muted autoplay playsinline src=\"data:video/webm;base64,BAUG\"")
              && film39.Contains("data:video/webm;base64,BAUG") && walls39.Contains("(3 recordings)") && evidence39.Contains("<b>spin.webp</b>") && !evidence39.Contains("<b>still.webp</b>") && evidence39.Contains("href=\"/evidence/E0001/still.webp\"") && Get39("/I0001").Content.Contains("<h2>What was recorded</h2>")
              && all39.Contains("<h1>Recordings</h1>") && all39.Contains("href=\"/evidence/E0001\"") && all39.Contains("class=\"strip\"") && all39.Contains("What was run"),
            "what was recorded of something that moves is played with the evidence, on the issue it was found with and on a page of all recordings: a folder of numbered pictures in the order of their numbers, and a file of moving pictures, which a WebP file with one picture is not; the piece says how many there are");
        Check(All39() == was39, "the pieces, the history, the search and the evidence write nothing");

        // Issues. The two the stand-in has put to the owner wait. The one it decides itself does not, though the owner may.
        var led39 = Get39("/");
        string gap39 = Get39("/I0001").Content, stood39 = Get39("/I0002").Content;
        bool late39 = Ask.Respond(D39(), "POST", "/issue", "token=old&id=I0001&decided=fix", "tok", runs39).Content.Contains("out of date") && Get("issues/I0001.md", "STATE") == "asked";
        var fix39 = Post39("/issue", ("id", "I0001"), ("decided", "fix"), ("more", "Close it at the corner."));
        bool fixed39 = Get("issues/I0001.md", "STATE") == "fix" && Get("issues/I0001.md", "OWNER SAID").StartsWith("Close it at the corner. (") && Last39("| I0001 |  | 0 | issue: fix");
        string slow39 = Get39(fix39.Location ?? "/").Content;
        Post39("/issue", ("id", "I0004"), ("decided", "later"));
        var drop39 = Post39("/issue", ("id", "I0003"), ("decided", "drop"));
        string dropped39 = Get39(drop39.Location ?? "/").Content;
        Check(led39.Location == "/I0001" && gap39.Contains("data-waits=\"2\"") && gap39.Contains("Close <code>it</code>.") && gap39.Contains("Walls were drawn on all three floors.") && gap39.Contains("value=\"drop\"")
              && stood39.Contains("The stand-in decides it in your place") && late39 && fixed39 && fix39.Location == "/I0004?done=I0001.told" && slow39.Contains("I0001 is being fixed in doors, and with it I0003") && slow39.Contains("A door is slow.")
              && Get("issues/I0004.md", "STATE") == "later" && Get("issues/I0003.md", "STATE") == "dropped" && dropped39.Contains("I0003: dropped.") && Get39("/").Location == null,
            "an issue that waits for the owner is led to like a question, with its evidence and the fix proposed, and one the stand-in decides is not; fix, later and drop do what the command does, with the owner's words kept on it");

        // The build to try, and requests to the platform.
        string now39 = Get39("/now").Content;
        var accept39 = Post39("/accept", ("version", "v1"), ("words", "It works."));
        string after39 = Get39(accept39.Location ?? "/").Content;
        Check(now39.Contains("action=\"/accept\"") && now39.Contains("eighth/v1") && after39.Contains("eighth/v1: accepted.") && !after39.Contains("action=\"/accept\"")
              && Get("tree/versions/v1/version.md", Flow.Accepted).EndsWith(" : It works.") && Last39("accepted: It works."),
            "the build to try is accepted from the page, with what the owner says of it kept on it");
        string door39 = Get39("/R0001").Content;
        var told39 = Post39("/told", ("id", "R0001"), ("more", "Turn it on its left side."));
        var mend39 = Post39("/single", ("role", "repair"), ("target", "R0001"), ("model", "s-opus"), ("variant", ""));
        Task[] singles39;
        lock (runs39.Singles) singles39 = runs39.Singles.ToArray();
        await Task.WhenAll(singles39);
        string sent39 = Get("requests/R0001.md", "STATE"), made39 = Get39("/R0001").Content;
        Post39("/request", ("id", "R0001"), ("decided", "merged"));
        var no39 = Post39("/request", ("id", "R0002"), ("decided", "declined"));
        Check(door39.Contains("Start the change") && door39.Contains("href=\"/pieces/doors\"") && told39.Location == "/R0001?done=R0001.told" && Get("requests/R0001.md", Owner.MaintainerSaid).StartsWith("Turn it on its left side. (")
              && mend39.Location == "/running?done=APP.started" && sent39 == "sent" && made39.Contains("branch fix/r0001") && !made39.Contains("Start the change")
              && Get("requests/R0001.md", "STATE") == "merged" && Get("requests/R0002.md", "STATE") == "declined" && Get39(no39.Location ?? "/").Content.Contains("It was declined."),
            "a request on hold is started from the page by hand, with what the maintainer says about it in hand, and is recorded there as merged or declined");

        // About a piece.
        var choose39 = Post39("/choose", ("piece", "tree/walls"), ("version", "walls/v1"));
        bool chose39 = Get("tree/walls/spec.md", "CHOSEN") == "walls/v1" && Last39("chose walls/v1 by hand") && Get39(choose39.Location ?? "/").Content.Contains("walls/v1 is now the chosen version of walls.");
        string absent39 = Post39("/choose", ("piece", "tree/walls"), ("version", "walls/v9")).Content;
        var report39 = Post39("/report", ("piece", "walls"), ("words", "The wall leaks."), ("weight", "minor"));
        string unknown39 = Post39("/report", ("piece", "walls"), ("words", "It leaks again."), ("weight", "huge")).Content;
        bool reported39 = report39.Location == "/I0005?done=APP.told" && D39().Issues()[^1] is { Id: "I0005", About: "The wall leaks." } leak39 && leak39.On.SequenceEqual(new[] { "walls" }) && T.Get(leak39.L, Issue.OwnerWeighs) == "minor";
        Post39("/again", ("piece", "tree/walls"), ("words", "Start over."));
        Check(chose39 && absent39.Contains("has no version walls/v9") && reported39 && unknown39.Contains("A weight is one of") && unknown39.Contains(">It leaks again.</textarea>")
              && Get("tree/walls/spec.md", "STATE") == "stale" && Get("tree/walls/spec.md", "STALE BECAUSE") == "Start over." && Last39("to be built again: Start over.") && Get("tree/walls/versions/v1/version.md", "SUPERSEDED").Length > 0,
            "a version of a piece is chosen by hand on its page, an issue is reported in it, and it is sent to be built again, each on the owner's record; what could not be recorded is put back in the box");

        // 40. A run that goes on after the page is closed, started from the page. The page's own run makes way for it.
        var home40 = Path.Combine(tmp, "ninth");
        var dir40 = Path.Combine(home40, App.StateFolder);
        void W40(string file, params string[] lines) => T.Write(Path.Combine(dir40, file.Replace('/', Path.DirectorySeparatorChar)), lines);
        App D40() => new(espalier, home40);
        W40("app.md", "APP: ninth", "PACK: ../pack", "CODE: code");
        W40("description.md", "A tool that draws a maze.");
        W40("roles.md", "owner: Tester", "framer: s-opus", "answer-writer: s-small", "hold: cataloger");
        W40("points/P0001/point.md", "POINT: P0001", "RAISED BY: framer on app", "ABOUT: How thick is a wall?", "FOR: owner", "INTERRUPT: no", "PROPOSED: One brick.", "LEVEL: shape", "ROUTE: ask",
            "RULE NOW: One brick.", "STATE: open", "", "How thick is a wall?", "(a) One brick.", "(b) Two bricks.");
        void Call40(string result) => W40("calls/0001-framer-app/call.md", "ROLE: framer", "TARGET: app", "MODEL: s-opus", $"STARTED: {T.Now()}", $"NOTE: launched by process {Environment.ProcessId}", $"RESULT: {result}");
        var look40 = Persistent.LookEvery;
        Persistent.LookEvery = TimeSpan.FromMilliseconds(50);
        Persistent.Taken = _ => { };
        var starts40 = Ask.StartsRun;
        using var http40 = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        var only40 = new HashSet<string> { "answer-writer" };
        string? url40 = null, until40 = null;
        Task<int>? run40 = null;
        using var close40 = new CancellationTokenSource();
        var page40 = Ask.Run(D40(), true, only40, 0, false, close40.Token, u => url40 = u.Replace("localhost", "127.0.0.1"), TextWriter.Null);
        async Task<bool> Soon40(Func<Task<bool>> so)
        {
            for (int i = 0; i < 200; i++) { try { if (await so()) return true; } catch (Exception e) when (e is IOException or HttpRequestException) { } await Task.Delay(25); }
            return false;
        }
        await Soon40(() => Task.FromResult(url40 != null && File.Exists(Path.Combine(dir40, ".running"))));
        Task<string> Get40(string at) => http40.GetStringAsync(url40 + at);
        string token40 = Regex.Match(await Get40("running"), "name=\"token\" value=\"([0-9a-f]+)\"").Groups[1].Value;
        async Task<(string To, string Says)> Persist40(string until, string time, string with)
        {
            var sent = await http40.PostAsync(url40 + "work", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("token", with), new("do", "start"), new("at", "/now"), new("until", until), new("time", time) }));
            return (sent.Headers.Location?.ToString() ?? "", await sent.Content.ReadAsStringAsync());
        }

        int asked40 = 0;
        Ask.StartsRun = (_, _) => { asked40++; return () => false; };
        var stale40 = await Persist40("", "", "old");
        var never40 = await Persist40("time", "25:99", token40);
        await Task.Delay(200);
        bool none40 = asked40 == 0 && stale40.Says.Contains("out of date") && never40.Says.Contains("--until takes a time") && never40.Says.Contains("Not building");
        var fails40 = await Persist40("", "", token40);
        bool said40 = await Soon40(async () => await Get40("now") is var p && p.Contains("Building did not start") && p.Contains("Not building") && File.Exists(Path.Combine(dir40, ".running")));
        Check(none40 && fails40.To == "/now?done=APP.build" && said40 && asked40 == 1,
            "building that does not start is said not to have, on the page it was started from, and the page's own run goes on; a page out of date and a time that cannot be read start nothing");

        Ask.StartsRun = (app, until) =>
        {
            until40 = until;
            run40 = Scheduler.Run(D40(), 4, only40, false, TextWriter.Null, keep: new Persistent(app, until));
            return () => !run40.IsCompleted;
        };
        Call40("running");
        await Persist40("kept", "", token40);
        await Task.Delay(400);
        string waits40 = await Get40("running");
        var single40 = await http40.PostAsync(url40 + "single", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("token", token40), new("role", "framer"), new("target", "app"), new("model", "s-opus") }));
        bool held40 = until40 == null && waits40.Contains("Building starts when 1 call running here has finished") && waits40.Contains("Building is about to start") && (await single40.Content.ReadAsStringAsync()).Contains("so no call is started here");
        Call40("ok");
        bool goes40 = await Soon40(async () => await Get40("now") is var p && p.Contains("<b>Building</b> since") && p.Contains("until a build is kept") && p.Contains("Nothing has run since") && p.Contains("nothing held up by it: <a href=\"/P0001\">P0001</a>") && p.Contains("Building, with nothing ready now") && p.Contains(">Pause</button>"));
        string beside40 = await Get40("running");
        // Paused from the page, it takes the answers up again by itself, and can be started once more.
        await http40.PostAsync(url40 + "work", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("token", token40), new("do", "pause"), new("at", "/now") }));
        bool paused40 = run40 != null && await Task.WhenAny(run40, Task.Delay(5000)) == run40;
        bool back40 = await Soon40(async () => await Get40("running") is var p && p.Contains("Not building") && p.Contains("Your questions and answers are worked on") && File.Exists(Path.Combine(dir40, ".running")));
        await Persist40("", "", token40);
        bool more40 = await Soon40(async () => await Get40("now") is var p && p.Contains("until you pause it") && p.Contains("Building, with nothing ready now"));
        close40.Cancel();
        await page40;
        await Task.Delay(200);
        bool outlives40 = run40 is { IsCompleted: false } && Persistent.Status(D40()) != null;
        Owner.Stop(D40());
        bool ended40 = run40 != null && await Task.WhenAny(run40, Task.Delay(5000)) == run40;
        Check(held40 && goes40 && beside40.Contains("This page can be closed, and that window cannot") && !beside40.Contains("Start building</button>") && more40 && outlives40 && ended40,
            "building started from the page waits until the calls running there are done, and no other is started there meanwhile; it goes on after the page is closed; the page says since when nothing has run, and what is not answered yet");
        Check(until40 == "" && paused40 && back40,
            "building paused from the page ends, the page takes the questions and answers up again by itself, and building can be started once more");
        (Persistent.LookEvery, Persistent.Taken, Ask.StartsRun) = (look40, null, starts40);

        // 41. A piece that holds copies of other pieces' code. A change in one of them raises no issue on it and does not
        // have it built again: it is gathered again once, when the application is published, tried, and only then assembled.
        var home41 = Path.Combine(tmp, "tenth");
        void W41(string file, params string[] lines) => T.Write(Path.Combine(home41, App.StateFolder, file.Replace('/', Path.DirectorySeparatorChar)), lines);
        W41("app.md", "APP: tenth", "PACK: ../pack", "CODE: code");
        W41("description.md", "A tool that draws a maze.");
        W41("roles.md", "owner: Tester", "framer: s-opus", "decomposer: s-opus", "builder: s-opus", "comparer: s-opus", "examiner: s-codex", "triage: s-opus", "answer-writer: s-small", "hold: cataloger");
        var a41 = new App(espalier, home41);
        Node N41(string piece) => new(a41, piece == "tree" ? "tree" : "tree/" + piece);
        foreach (string f in new[] { "frame.md", "survey.md", "architecture.md" }) W41(f, "Written by hand.");
        W41("outfit.md", "OUTFIT: tenth", "AFTER SURVEY: yes");
        var day41 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        int hour41 = 0;
        void Build41(string piece, string version, params string[] more)
        {
            var x = N41(piece);
            x.WriteVersion(version, new[] { $"VERSION: {x.Piece}/{version}", "BUILT BY: s-opus", "RAN: built and ran on one maze", $"{Node.RefersTo}: src", $"BUILT AT: {day41.AddHours(++hour41):o}" }.Concat(more).ToList());
            T.WriteText(Path.Combine(x.CodeDir(version), "Piece.cs"), $"// {piece} {version}\n");
            T.Set(x.L, "CHOSEN", $"{x.Piece}/{version}");
            x.Set("STATE", "chosen");
        }
        void Spec41(string piece, params string[] uses) =>
            T.Write(N41(piece).SpecPath, new[] { $"PIECE: {(piece == "tree" ? "tenth" : piece)}", "STATE: bound", $"PURPOSE: Be {piece}.", $"OFFERS: what {piece} gives" }.Concat(uses).Append("SETS: 1 version : by hand"));
        void Settle41(string piece) { var x = N41(piece); x.Set(Flow.Tried, $"{x.Chosen} E0001 faults 0"); }
        List<Job> Ready41(bool publish, out string notes) { var l = new List<string>(); var r = Flow.Ready(a41, l, publish: publish); notes = string.Join("\n", l); return r; }
        string Reply41(string piece, string version)
        {
            var job = new Job("builder", "tree/" + piece, "s-opus", version);
            string dir = a41.NewCallDir("builder", job.Target, "s-opus");
            string message = Roles.Prepare(a41, job, dir).Message;
            Roles.Apply(a41, job, $"VERSION: {piece}/{version}\nUSED: NONE\nNOT USED: NONE\nASSUMES: NONE\nFLAGS: NONE\nRAN: built and ran on one maze\nCALLERS SEE: NOTHING\n", dir);
            Flow.Tidy(a41);
            return message;
        }
        Spec41("tree", "USES: piece floor : all", "USES: piece house : all", "USES: piece crate : all", "USES: piece truck : all");
        Spec41("floor", "USES: piece floor/plank : its wood");
        Spec41("floor/plank");
        Spec41("house", "USES: piece floor : what it stands on");
        Spec41("crate", "GATHERS: piece floor : its source", "GATHERS: piece house : its source");
        Spec41("truck", "GATHERS: piece crate : its files");
        foreach (string p in new[] { "floor/plank", "floor", "house", "crate", "truck", "tree" }) Build41(p, "v1");
        Flow.TidySrc(a41);
        foreach (string p in new[] { "floor", "house", "crate", "truck" }) Settle41(p);
        N41("tree").Set("EXAMINED", "tenth/v1 E0001 faults 0");
        Flow.TidyKept(a41);
        bool level41 = Flow.Published(a41) && Flow.Behind(a41.Nodes()).Count == 0 && Flow.WhenQuiet(a41, publish: true) == null;
        Build41("floor/plank", "v2", $"{Node.CallersSee}: a plank is longer");
        Flow.TidySrc(a41);
        Settle41("floor");
        var raised41 = a41.Issues();
        Ready41(false, out string says41);
        Check(level41 && raised41.Count == 1 && raised41[0].On.SequenceEqual(new[] { "house" }) && new[] { "crate", "truck" }.All(p => N41(p).State == "chosen" && N41(p).Versions().Count == 1)
              && says41.Contains("crate holds copies of other pieces' code and is behind 1 piece: floor/plank. It is gathered again when the application is published."),
            "a piece that gathers another's code is given no issue when that code changes, and is not built again, while one that calls it is given one; the board says what it is behind, even where the change is in a part of what it names");
        // An issue in two systems is seen to be gone only by the whole application's trial, so publishing does not wait for it.
        raised41[0].Set("STATE", "dropped");
        var across41 = a41.NewIssue("The floor and the house do not meet.", "examiner on house", "", new[] { "floor/plank", "house" }, "", "");
        T.Set(across41.L, "WEIGHT", "minor"); T.Set(across41.L, "ROUNDS", "1"); across41.Set("STATE", "fix");
        string? idle41 = Flow.WhenQuiet(a41);
        string? went41 = Flow.WhenQuiet(a41, publish: true);
        var first41 = Ready41(true, out _);
        Check(idle41 == null && (went41 ?? "").Contains("Gathered again first") && (went41 ?? "").Contains("crate (floor/plank)") && new[] { "tree", "crate", "truck" }.All(p => N41(p).State == "bound")
              && new[] { "floor", "floor/plank", "house" }.All(p => N41(p).State == "chosen") && first41.Where(j => j.Role == "builder").Select(j => j.Target).SequenceEqual(new[] { "tree/crate" }),
            "publishing sets aside the application and each piece that holds copies of changed code, and nothing else; the first is built again before one that gathers it, and an issue only the whole application can show to be gone does not hold publishing back");
        string task41 = Reply41("crate", "v2");
        var made41 = T.All(T.Read(N41("crate").VersionFile("v2")), Node.MadeOf);
        var trial41 = Ready41(true, out _);
        bool triedFirst41 = trial41.Any(j => j is { Role: "examiner", Target: "tree/crate" }) && trial41.All(j => j.Role != "builder");
        Settle41("crate");
        bool next41 = Ready41(true, out _).Where(j => j.Role == "builder").Select(j => j.Target).SequenceEqual(new[] { "tree/truck" });
        Reply41("truck", "v2");
        Settle41("truck");
        bool assembles41 = Ready41(true, out string clear41).Any(j => j is { Role: "builder", Target: "tree" }) && !clear41.Contains("holds copies");
        Check(task41.Contains("GATHERED: its code goes into this piece") && made41.OrderBy(x => x).SequenceEqual(new[] { "floor/plank/v2", "floor/v1", "house/v1" }) && triedFirst41 && next41 && assembles41,
            "a piece that is gathered again is told which code goes into it, records the versions it took, parts included, and is tried; then the piece that gathers it, and then the application is assembled");
        // More changes before the application is assembled: it is not assembled from what is behind.
        Build41("house", "v2", $"{Node.CallersSee}: NOTHING");
        Flow.TidySrc(a41);
        Settle41("house");
        bool held41 = Ready41(true, out string before41).All(j => j.Target != "tree") && before41.Contains("behind 1 piece: house. It is gathered again before the application is assembled.");
        bool left41 = Flow.WhenQuiet(a41) == null && N41("crate").State == "chosen";
        string? more41 = Flow.WhenQuiet(a41, publish: true);
        Check(held41 && left41 && (more41 ?? "").Contains("gathered again first: crate (house)") && N41("crate").State == "bound" && N41("truck").State == "bound",
            "code that changes after publishing began has what holds it gathered again before the application is assembled, although an issue is still being fixed, and only in a run that publishes");
        // One that gathers a piece that is behind is behind as well, whatever its own record says.
        Build41("crate", "v3", $"{Node.MadeOf}: floor/v1", $"{Node.MadeOf}: floor/plank/v2", $"{Node.MadeOf}: house/v1");
        Build41("truck", "v3", $"{Node.MadeOf}: crate/v3", $"{Node.MadeOf}: floor/v1", $"{Node.MadeOf}: floor/plank/v2", $"{Node.MadeOf}: house/v2");
        var chain41 = Flow.Behind(a41.Nodes());
        // Two pieces that would each be behind the other for ever: the one that reaches back is not counted.

        var house41 = N41("house");
        T.Add(house41.L, "USES", "piece crate : how it is shipped");
        house41.Save();
        bool noLoop41 = Flow.GatheredBy(a41.Nodes(), N41("crate")).All(x => x.Piece != "house") && Flow.Behind(a41.Nodes()).Count == 0;
        Flow.SpreadOffer(a41, "floor", new List<string>());
        Check(chain41.Count == 2 && chain41.Any(b => b.Piece.Piece == "crate" && b.Changed.SequenceEqual(new[] { "house" })) && chain41.Any(b => b.Piece.Piece == "truck" && b.Changed.SequenceEqual(new[] { "crate" }))
              && noLoop41 && N41("house").State == "stale" && N41("crate").State == "chosen",
            "what gathers a piece that is behind is behind too; two pieces built on each other do not keep each other behind; a change in what a piece offers does not have a piece that only gathers it specified again");

        // A call that breaks off after it was started says so on its own record. Left as running, the record would hold
        // whatever waits for the call for as long as the run that started it goes on.
        var scripted42 = Callers.Script;
        var breaks42 = new Job("outfitter", "app", "s-opus", "");
        int folders42 = Directory.GetDirectories(a.Rel("calls")).Length;
        Callers.Script = (_, _) => throw new IOException("The process cannot access the file because it is being used by another process.");
        bool broke42 = false;
        try { await Scheduler.Start(a, breaks42, CancellationToken.None); } catch (CallBroke) { broke42 = true; }
        Callers.Script = scripted42;
        var record42 = a.Calls().Last(c => c.Key == breaks42.Key);
        Check(broke42 && record42.Result.StartsWith("unusable: it broke off after it was started: The process cannot access the file")
              && Directory.GetDirectories(a.Rel("calls")).Length == folders42 + 1 && !a.Calls().Any(c => c.Key == breaks42.Key && c.Result == "running")
              && T.Read(a.Rel("ledger.md")).Last(l => l.Trim().Length > 0).Contains("unusable: it broke off after it was started"),
            "a call that breaks off after it was started says so on its own record and in the ledger, and is not left as running");

        // A file a tool left that another program still holds is read once it is let go, and given up only after a while.
        string held42 = Path.Combine(tmp, "held42.txt");
        T.WriteText(held42, "kept");
        var holder42 = new FileStream(held42, FileMode.Open, FileAccess.Read, FileShare.None);
        var reading42 = Task.Run(() => T.ReadTextWhenFree(held42));
        await Task.Delay(400);
        holder42.Dispose();
        string read42 = await reading42;
        T.HeldFor = TimeSpan.Zero;
        holder42 = new FileStream(held42, FileMode.Open, FileAccess.Read, FileShare.None);
        bool gaveUp42 = false;
        try { T.ReadTextWhenFree(held42); } catch (IOException) { gaveUp42 = true; }
        holder42.Dispose();
        T.HeldFor = TimeSpan.FromSeconds(10);
        // Only Windows is sure to refuse a second reader, so only there is giving up seen.
        Check(read42.Trim() == "kept" && (gaveUp42 || !OperatingSystem.IsWindows()),
            "a file that another program holds for a moment is read once it is let go, and reading it is given up after a while");

        // 43. What a run does at its end. A repair in another console does not keep it from what waits, and any other call
        // does and is named. The application's build stands when its spec does and nothing it is made of has changed.
        var home43 = Path.Combine(tmp, "eleventh");
        void W43(string file, params string[] lines) => T.Write(Path.Combine(home43, App.StateFolder, file.Replace('/', Path.DirectorySeparatorChar)), lines);
        W43("app.md", "APP: eleventh", "PACK: ../pack", "CODE: code");
        W43("description.md", "A tool that draws a maze.");
        W43("roles.md", "owner: Tester", "framer: s-opus", "decomposer: s-opus", "builder: s-opus", "comparer: s-opus", "examiner: s-codex", "triage: s-opus", "answer-writer: s-small", "hold: cataloger");
        var a43 = new App(espalier, home43);
        Node N43(string piece) => new(a43, piece == "tree" ? "tree" : "tree/" + piece);
        foreach (string f in new[] { "frame.md", "survey.md", "architecture.md" }) W43(f, "Written by hand.");
        W43("outfit.md", "OUTFIT: eleventh", "AFTER SURVEY: yes");
        int hour43 = 0;
        void Build43(string piece, string version)
        {
            var x = N43(piece);
            x.WriteVersion(version, new[] { $"VERSION: {x.Piece}/{version}", "BUILT BY: s-opus", "RAN: built and ran on one maze", $"{Node.RefersTo}: src", $"BUILT AT: {day41.AddHours(++hour43):o}" }.ToList());
            T.WriteText(Path.Combine(x.CodeDir(version), "Piece.cs"), $"// {piece} {version}\n");
            T.Set(x.L, "CHOSEN", $"{x.Piece}/{version}");
            x.Set("STATE", "chosen");
            Flow.TidySrc(a43);
            x = N43(piece);
            x.Set(piece == "tree" ? "EXAMINED" : Flow.Tried, $"{x.Chosen} E0001 faults 0");
        }
        void Spec43(string piece, params string[] more) =>
            T.Write(N43(piece).SpecPath, new[] { $"PIECE: {(piece == "tree" ? "eleventh" : piece)}", "STATE: bound", $"PURPOSE: Be {piece}.", $"OFFERS: what {piece} gives" }.Concat(more).Append("SETS: 1 version : by hand"));
        void Point43(string id, string by) => W43($"points/{id}/point.md", $"POINT: {id}", $"RAISED BY: {by}", "ABOUT: Should the floor say that it is flat?", "RULE NOW: It says so.", "ROUTE: decided", "STATE: answered");
        Point43("P0001", "decomposer on floor"); Point43("P0002", "decomposer on floor"); Point43("P0003", "examiner on eleventh");
        Spec43("tree", "USES: piece floor : all", "RESTS ON: P0002 : it is flat");
        Spec43("floor");
        Build43("floor", "v1");
        Build43("tree", "v1");
        Flow.TidyKept(a43);
        // Its documents are taken as written: this is about the changes that wait.
        { var kept43 = T.Read(N43("tree").VersionFile("v1")); T.Set(kept43, Documents.Done, "written before"); N43("tree").WriteVersion("v1", kept43); }
        W43("flags/F0001.md", "FLAG: F0001", "BY: eleventh/v1", "STATE: held", "ASSUMED: A maze has one floor.");
        var stands43 = Callers.Script;
        var asked43 = new List<string>();
        Callers.Script = (job, _) => { asked43.Add($"{job.Role} {job.Target}"); return "STANDS: it says nothing of how flat the floor is.\nNODES: NONE\nLEAVES: NONE\nPOINTS: NONE\n"; };
        async Task<string> Run43(string elsewhere)
        {
            string dir = a43.NewCallDir(elsewhere, elsewhere == "repair" ? "R0001" : "tree/floor", "s-opus");
            T.Write(Path.Combine(dir, "call.md"), new[] { $"ROLE: {elsewhere}", $"TARGET: {(elsewhere == "repair" ? "R0001" : "tree/floor")}", "MODEL: s-opus", "VARIANT: ", $"STARTED: {T.Now()}", "RESULT: running", "NOTE: launched by process 4242" });
            Scheduler.AliveCheck = pid => pid == 4242;
            var said = new StringWriter();
            await Scheduler.Run(a43, 4, null, false, said, publish: true);
            Scheduler.AliveCheck = null;
            Directory.Delete(dir, true);
            return said.ToString();
        }
        Flow.Change(N43("tree"), "P0001 was settled", "P0001 answer 1: floor raised it because what a piece beside it offers must change");
        string held43 = await Run43("examiner");
        bool waits43 = asked43.Count == 0 && T.All(N43("tree").L, Flow.Waiting).Count == 1 && held43.Contains("The run ends while examiner on tree/floor runs in another console.");
        string free43 = await Run43("repair");
        Check(waits43 && asked43.Contains("decomposer tree") && T.All(N43("tree").L, Flow.Waiting).Count == 0 && !free43.Contains("The run ends while"),
            "a repair running in another console does not keep a run from the changes that wait; another call does, and the run says so when it ends");
        var back43 = N43("tree");
        Check(asked43.SequenceEqual(new[] { "decomposer tree" }) && back43 is { State: "chosen", Chosen: "eleventh/v1" } && back43.Versions().Count == 1 && back43.Live().Count == 1 && T.Get(back43.L, "STALE BECAUSE") == null
              && T.Get(back43.Versions()[0].L, Node.WasChosen) == null && T.Get(T.Read(a43.Rel("flags/F0001.md")), "STATE") == "held" && Flow.Published(a43)
              && a43.Calls().Last(c => c.Role == "decomposer").Result.Contains("eleventh/v1 stands too: nothing it is made of has changed."),
            "the application's spec was read again for a rule and stands: with nothing it is made of changed, its build is chosen again with its guesses, and is neither built nor tried again");
        // Each of these has it built again, as before.
        string Again43(string because, Action? meanwhile = null)
        {
            Flow.MarkStale(N43("tree"), "", because);
            meanwhile?.Invoke();
            Roles.Apply(a43, new Job("decomposer", "tree", "s-opus", "revise"), "STANDS: it still holds.\nNODES: NONE\nLEAVES: NONE\nPOINTS: NONE\n", a43.NewCallDir("decomposer", "tree", "s-opus"));
            string state = N43("tree").State;
            Build43("tree", $"v{N43("tree").Versions().Count + 1}");
            return state;
        }
        string[] built43 = { Again43("P0002 answer 1"), Again43("P0003 answer 1: the examiner raised it"), Again43("marked by hand: try it again"), Again43("P0001 answer 1; what floor offers changed"), Again43("P0001 answer 1", () => Build43("floor", "v2")) };
        Callers.Script = stands43;
        Check(built43.All(s => s == "bound") && Again43("P0001 answer 1") == "chosen",
            "it is built again where its spec rests on the rule, the examiner raised the point, a person marked it, an offer changed, or a piece was built since");

        // 44. The lock is waited for when access to it is denied, as Windows says of one that is just being let go of.
        string lock44 = a43.Rel(".lock");
        File.WriteAllText(lock44, "");
        File.SetAttributes(lock44, FileAttributes.ReadOnly);
        var freed44 = Task.Run(async () => { await Task.Delay(300); File.SetAttributes(lock44, FileAttributes.Normal); });
        bool held44 = false;
        try { using (a43.Lock()) held44 = freed44.Wait(5000); }
        catch (UnauthorizedAccessException) { }
        await freed44;
        Check(held44 && !File.Exists(lock44), "a lock that access is denied to for a moment is waited for, and does not end the run");

        // 45. What a trial goes through. In the trial application each went through everything, and one call ran alone for
        // most of the time, since one system's issues were sent and waited for before the next system's.
        foreach (var open in a.Issues().Where(i => i.Open)) open.Set("STATE", "dropped");
        foreach (string key in new[] { "tree/park/path", "tree/park/gate", "tree/yard", "tree/boat", "tree/pond" }) { Version(key, "v20", "s-opus", "RAN: built and ran"); Chosen(key, "v20"); }
        Version("tree/park", "v20", "s-opus", "RAN: built and ran"); Chosen("tree/park", "v20");
        Version("tree", "v20", "s-opus"); Chosen("tree", "v20");
        N("tree").Set("EXAMINED", "maze/v20 E0001 faults 0");
        var many45 = new List<Issue>();
        foreach (var (piece, count) in new[] { ("park/path", 4), ("yard", 7), ("boat", 5) })
            for (int k = 0; k < count; k++)
            {
                var one = Found29($"{piece} squeaks in {k} places", piece);
                one.Set("WEIGHT", "minor"); one.Set("RANK", $"{many45.Count + 1}"); one.Set("STATE", "later");
                many45.Add(one);
            }
        Flow.WhenQuiet(a);
        var sent45 = many45.Where(i => Now29(i).State == "fix").Select(i => i.On[0]).ToList();
        Check(sent45.Count == 9 && sent45.Count(p => p == "park/path") == 4 && sent45.Count(p => p == "boat") == 5,
            "issues kept for later are taken up in several systems at once, 10 at the most; a system whose issues do not fit is left whole for the next time");
        foreach (var i in many45) Now29(i).Set("STATE", "dropped");
        foreach (string key in new[] { "tree/park/path", "tree/boat" }) { Version(key, "v21", "s-opus", "RAN: built and ran"); Chosen(key, "v21"); }

        var commit45 = App.CommitOf;
        string at45 = "abc123";
        App.CommitOf = _ => at45;
        (string Task, string Result) Trial45(string on, string reply)
        {
            var job = new Job("examiner", on, "s-opus");
            string dir = a.NewCallDir("examiner", on, "s-opus");
            string task = Roles.Prepare(a, job, dir).Message;
            return (task, Roles.Apply(a, job, File_("evidence/NEW-1/evidence.md", "Ran it.") + $"EVIDENCE: NEW-1\nTRIED: 3\nFAULT: NONE\n{reply}NOT TRIED: NONE\nPOINTS: NONE\n", dir));
        }
        const string Since45 = "--- what changed since it was last tried ---";
        var first45 = Trial45("tree/park", "");
        string e45 = (T.Get(N("tree/park").L, Flow.Tried) ?? "").Split(' ').ElementAtOrDefault(1) ?? "";
        var hinge45 = Found29("the gate squeaks", "park/gate"); hinge45.Set("STATE", "later");
        var stone45 = Found29("a stone lies on the path", "park/path"); stone45.Set("STATE", "later");
        Version("tree/park/path", "v22", "s-opus", "RAN: built and ran"); Chosen("tree/park/path", "v22");
        // As putting the new version in its src folder does.
        var held45 = N("tree/park"); T.Remove(held45.L, Flow.Tried); held45.Save();
        string next45 = Roles.Prepare(a, new Job("examiner", "tree/park", "s-opus"), a.NewCallDir("examiner", "tree/park", "s-opus")).Message;
        Check(first45.Result.StartsWith("ok") && !first45.Task.Contains(Since45) && File.Exists(a.Rel($"evidence/{e45}/{Flow.TriedWith}"))
              && next45.Contains($"{Since45}\nIt was last tried in evidence/{e45}.\nPieces with other code since: park/path\n") && next45.Contains("taken out since: none\n")
              && next45.Contains($"or they are about speed: {hinge45.Id}."),
            "a system tried before is tried again only for what changed: the examiner is told which pieces have other code, and to leave alone an issue whose code is as it was");
        File.AppendAllText(a.Rel("frame.md"), "\n95. STATED: The gate is green.\n");
        string frame45 = Roles.Prepare(a, new Job("examiner", "tree/park", "s-opus"), a.NewCallDir("examiner", "tree/park", "s-opus")).Message;
        at45 = "def456";
        string moved45 = Roles.Prepare(a, new Job("examiner", "tree/park", "s-opus"), a.NewCallDir("examiner", "tree/park", "s-opus")).Message;
        at45 = "abc123";
        var specWas45 = T.Get(N("tree/park").L, Roles.WrittenIn);
        N("tree/park").Set(Roles.WrittenIn, "9999-decomposer");
        string spec45 = Roles.Prepare(a, new Job("examiner", "tree/park", "s-opus"), a.NewCallDir("examiner", "tree/park", "s-opus")).Message;
        if (specWas45 != null) N("tree/park").Set(Roles.WrittenIn, specWas45); else { var p45 = N("tree/park"); T.Remove(p45.L, Roles.WrittenIn); p45.Save(); }
        Check(frame45.Contains("taken out since: 95\n") && !moved45.Contains(Since45) && !spec45.Contains(Since45) && !spec45.Contains("leave these alone"),
            "a sentence of the frame that is new is named as changed; where the platform or the system's own spec is another one, everything is tried again");

        // Speed is measured apart: on the whole application the first time, then seldom, and after a fix for a miss.
        var aims45 = a.FrameSentences().Where(s => s.Aim).Select(s => s.Number).ToList();
        Version("tree", "v30", "s-opus"); Chosen("tree", "v30");
        var whole45 = Trial45("tree", string.Concat(aims45.Select(n => $"AIM: {n} MET: it was quick\n")));
        Version("tree", "v31", "s-opus"); Chosen("tree", "v31");
        var soon45 = Flow.AimsDue(a, N("tree"));
        string quiet45 = Trial45("tree", "").Task;
        Version("tree", "v35", "s-opus"); Chosen("tree", "v35");
        var later45 = Flow.AimsDue(a, N("tree"));
        Chosen("tree", "v31");
        var slow45 = Found29("Aim missed", "park/path"); slow45.Set("AIM", $"{aims45[0]}"); slow45.Set("STATE", "fix");
        Check(aims45.Count > 1 && whole45.Task.Contains($"SPEED: measure these aims of the frame, and no other: {string.Join(", ", aims45)}.") && soon45.Count == 0
              && quiet45.Contains("SPEED: measure no aim in this trial, and time nothing.") && !quiet45.Contains(Since45) && later45.SequenceEqual(aims45)
              && first45.Task.Contains("SPEED: measure no aim") && Flow.AimsDue(a, N("tree/park")).SequenceEqual(new[] { aims45[0] }) && Flow.AimsDue(a, N("tree")).SequenceEqual(new[] { aims45[0] })
              && Flow.AimsDue(a, N("tree/yard")).Count == 0,
            "aims are measured on the whole application the first time and then once in five versions, and on a system only once a miss was sent to be fixed there; the whole application still goes through every promise");
        App.CommitOf = commit45;

        // 46. The page is where everything starts. With no application it sets one up, and it becomes that one's page. What
        // is asked is kept apart by seat, and a build is started, gone through and reported on from it.
        var windows46 = new List<string>();
        var (opens46, opener46) = (Ask.OpensPage, Tryout.Opener);
        Ask.OpensPage = (_, at) => { windows46.Add(at); return true; };
        Tryout.Opener = (work, script) => { windows46.Add(Path.Combine(work, script)); return () => true; };
        static string Sent46(params (string Name, string Value)[] all) => string.Join("&", all.Select(x => $"{x.Name}={Uri.EscapeDataString(x.Value)}"));
        var site46 = new Site(espalier) { From = Path.Combine(tmp, "twelfth") };
        var runs46 = new PageRuns();
        (string Status, string Type, string Content, string? Location) Get46(string path) => Ask.Respond(site46, "GET", path, "", "tok", runs46);
        (string Status, string Type, string Content, string? Location) Post46(string path, params (string, string)[] all) => Ask.Respond(site46, "POST", path, Sent46(all), "tok", runs46);
        string home46 = Path.Combine(tmp, "twelfth"), other46 = Path.Combine(tmp, "engine");
        T.WriteText(Path.Combine(home46, "code", "mine.txt"), "mine");
        T.WriteText(Path.Combine(home46, "CLAUDE.md"), "# Mine");
        T.WriteText(Path.Combine(other46, "Engine.cs"), "// another platform");
        Setup.Remember(home);
        string start46 = Get46("/").Content;
        string part46 = Post46("/setup", ("token", "tok"), ("folder", home46), ("pack", ""), ("platform", "engine"), ("owner", "Ada")).Content;
        string old46 = Post46("/setup", ("token", "old"), ("folder", home46), ("pack", ""), ("platform", other46)).Content;
        bool nothing46 = site46.App == null && !Directory.Exists(Path.Combine(home46, App.StateFolder));
        var made46 = Post46("/setup", ("token", "tok"), ("folder", home46), ("pack", ""), ("platform", other46), ("owner", "Ada"));
        var app46 = site46.App;
        Check(start46.Contains("<h1>Start with Espalier</h1>") && start46.Contains($"value=\"{home}\"") && part46.Contains("is only a part of one") && part46.Contains("value=\"Ada\"") && old46.Contains("out of date") && nothing46
              && made46.Location == "/start?done=APP.told" && app46 is { Name: "twelfth" } && app46.PeopleFor("owner").SequenceEqual(new[] { "Ada" }) && Path.GetFileName(app46.Code) == "espalier-code"
              && T.ReadText(Path.Combine(home46, "code", "mine.txt")).Trim() == "mine" && T.ReadText(Path.Combine(home46, "CLAUDE.md")).StartsWith("# Mine") && !File.Exists(Path.Combine(other46, "pack.md"))
              && app46.PackDir == Path.Combine(tmp, "engine-pack") && Path.GetFullPath(app46.Platform) == other46 && Setup.Applications(espalier).Take(2).SequenceEqual(new[] { home46, home })
              && Get46("/start").Content.Contains("<h1>Start</h1>") && Get46("/version").Content != "no application",
            "with no application the page sets one up, in a folder that holds a project as well, whose own files stay as they were; it then is that application's page");
        string others46 = Get46("/applications").Content;
        var opened46 = Post46("/open", ("token", "tok"), ("folder", home));
        string seats46 = T.ReadText(app46!.Rel("roles.md")), print46 = Regex.Match(Get46("/files/roles").Content, "name=\"was\" value=\"([0-9A-F]+)\"").Groups[1].Value;
        var given46 = Post46("/roles", ("token", "tok"), ("was", print46), ("text", seats46.Replace("tech-lead: Ada", "tech-lead: Bea")));
        string twice46 = Post46("/roles", ("token", "tok"), ("was", print46), ("text", "owner: Eve")).Content;
        Check(others46.Contains($"value=\"{home}\"") && !others46.Contains($"value=\"{home46}\"") && opened46.Location == "/applications?done=APP.told" && windows46.SequenceEqual(new[] { home }) && site46.App == app46
              && given46.Location == "/files/roles?done=APP.told" && app46.PeopleFor("tech-lead").SequenceEqual(new[] { "Bea" }) && twice46.Contains("changed by something else") && twice46.Contains("owner: Eve</textarea>") && app46.PeopleFor("owner").SequenceEqual(new[] { "Ada" }),
            "another application opens in a window of its own; who holds each seat is changed from the page, and a change made meanwhile is not written over");

        // What the page tells of, and to whom.
        var items46 = Ask.Respond(a, "GET", "/decisions", "", "tok", runs46);
        string list46 = Ask.Respond(a, "GET", items46.Location ?? "/decisions", "", "tok", runs46).Content, version46 = Ask.Respond(a, "GET", "/version", "", "tok", runs46).Content;
        string failed46 = Ask.Respond(a, "POST", "/answer", "token=old&id=P0003&text=no", "tok", runs46).Content;
        Check(list46.Contains("<div data-for=\"tech-lead\"><h3>For the tech lead: Tester") && list46.Contains("<div data-for=\"owner\"><h3>For the owner: Tester") && list46.Contains("<button type=\"button\" value=\"tech-lead\"")
              && list46.Contains($"data-version=\"{version46}\"") && list46.Contains($"data-at=\"{items46.Location}\"") && failed46.Contains("data-at=\"/P0003\"")
              && Regex.IsMatch(list46, "<a data-key=\"P\\d{4} question \\d+\" href=\"/P\\d{4}\">P\\d{4}, a question for the tech lead: ") && Regex.IsMatch(list46, "<a data-key=\"build maze/v\\d+\" href=\"/try\">"),
            "the questions are listed by the seat they are for; every page says where it can be asked for again and as of when, and carries what is new with a link to each");

        // A build is tried from a copy of what was committed, so that work on the pieces does not reach it.
        string frame46 = T.ReadText(a.Rel("frame.md")), kept46 = Flow.LatestKept(a)!.Value.Version.Split('/')[^1];
        T.WriteText(a.Rel("frame.md"), frame46 + "\n### Walk-throughs\n\n71. PROPOSED: You start it and see a maze.\n    - Consequence: none.\n72. PROPOSED: You ask for none, and see nothing.\n\n### After\n\n73. STATED: It is quiet.\n");
        string bare46 = Ask.Respond(a, "GET", "/try", "", "tok", runs46).Content;
        string away46 = Ask.Respond(a, "POST", "/commands", Sent46(("token", "tok"), ("version", kept46), ("tostart", "run it"), ("opens", "http://elsewhere.example/")), "tok", runs46).Content;
        Ask.Respond(a, "POST", "/commands", Sent46(("token", "tok"), ("version", kept46), ("tobuild", "make it"), ("tostart", "run it 9 9 7"), ("opens", "http://localhost:5000")), "tok", runs46);
        string ready46 = Ask.Respond(a, "GET", "/try", "", "tok", runs46).Content;
        windows46.Clear();
        var going46 = Ask.Respond(a, "POST", "/build", Sent46(("token", "tok"), ("version", kept46), ("what", "start")), "tok", runs46);
        string script46 = windows46.Count == 1 ? T.ReadText(windows46[0]) : "", copy46 = Path.Combine(home, $"code-try-{kept46}");
        string open46 = Ask.Respond(a, "GET", "/try", "", "tok", runs46).Content, again46 = Ask.Respond(a, "POST", "/build", Sent46(("token", "tok"), ("version", kept46), ("what", "start")), "tok", runs46).Content;
        Check(bare46.Contains("Nothing says how to start it yet") && away46.Contains("has to be on this machine") && ready46.Contains("<code>run it 9 9 7</code>") && ready46.Contains("as you gave them")
              && going46.Location == $"/try?build={kept46}&done=APP.told" && windows46.Count == 1 && windows46[0].StartsWith(Path.Combine(copy46, "_app", Node.SrcFolder)) && script46.Contains("set \"NoDefaultCurrentDirectoryInExePath=\"") && script46.IndexOf("call make it", StringComparison.Ordinal) is > 0 and var first46
              && script46.IndexOf("call run it 9 9 7", StringComparison.Ordinal) > first46 && T.ReadText(Path.Combine(copy46, ".gitignore")).Trim() == "*" && open46.Contains("href=\"http://localhost:5000\"") && again46.Contains("Close that window first")
              && (a.GitIn(home, "status", "--porcelain") ?? "").Split('\n').All(l => !l.Contains("code-try-")),
            "a build is started from the page, in a window of its own and from a copy of the code it was kept with; an address elsewhere is refused, and so is a second start while the first is open");
        // The copy is of other code by now, and its window is still open: Windows does not let the folder go then. Once it is closed, it is made again.
        string Again46() { try { return Tryout.Take(a, kept46); } catch (EspalierError e) { return e.Message; } }
        string work46 = Path.Combine(copy46, "_app", Node.SrcFolder), theirs46 = Path.Combine(copy46, "mine.txt"), held46;
        T.WriteText(Path.Combine(copy46, "espalier-try.txt"), "other code");
        using (new FileStream(Path.Combine(work46, "held.txt"), FileMode.Create, FileAccess.Write, FileShare.None)) held46 = Again46();
        string freed46 = Again46();
        Flow.DeleteTree(copy46);
        Directory.CreateDirectory(work46);
        string hollow46 = Again46();
        Flow.DeleteTree(copy46);
        T.WriteText(theirs46, "a person's own");
        string refused46 = Again46();
        bool left46 = File.Exists(theirs46);
        Flow.DeleteTree(copy46);
        Check((held46.Contains("is in use") || !OperatingSystem.IsWindows()) && freed46 == work46 && hollow46 == work46 && refused46.Contains("did not make") && left46 && Again46() == work46,
            "a copy to try that could not be removed, because its window was open, is made again once it is closed; a folder of that name with a person's own files in it is left alone");
        int issues46 = a.Issues().Count;
        string silent46 = Ask.Respond(a, "POST", "/tried", Sent46(("token", "tok"), ("version", kept46), ("n", "72"), ("how", "not")), "tok", runs46).Content;
        Ask.Respond(a, "POST", "/tried", Sent46(("token", "tok"), ("version", kept46), ("n", "72"), ("how", "not"), ("words", "One wall | was drawn.")), "tok", runs46);
        Ask.Respond(a, "POST", "/tried", Sent46(("token", "tok"), ("version", kept46), ("n", "71"), ("how", "not"), ("words", "Nothing came.")), "tok", runs46);
        var tried46 = Ask.Respond(a, "POST", "/tried", Sent46(("token", "tok"), ("version", kept46), ("n", "71"), ("how", "works")), "tok", runs46);
        var said46 = Tryout.Said(T.Read(N("tree").VersionFile(kept46)));
        string through46 = Ask.Respond(a, "GET", "/try", "", "tok", runs46).Content;
        Check(Tryout.Walks(a).Select(w => w.Number).SequenceEqual(new[] { 71, 72 }) && silent46.Contains("Say what happened instead") && a.Issues().Count == issues46 + 2 && a.Issues()[^2].About.Contains("One wall | was drawn.")
              && tried46.Location == $"/try?build={kept46}&done=APP.told#walk-71" && said46.Count == 2 && said46[71] is [{ Works: true }] && said46[72] is [{ Works: false } not46] && not46.Said.Contains(a.Issues()[^2].Id) && through46.Contains("1 of 2 works, and 1 does not"),
            "the frame's walk-throughs are gone through on the page; one that did not go as it says is an issue in the person's words, and what a person said last of each is kept on the build");
        // Someone let in from elsewhere tries the same build. What they say stands beside what the owner said, under their own name.
        var ben46 = new Visitor("Ben", "tb");
        Ask.Respond(a, "POST", "/tried", Sent46(("token", "tb"), ("version", kept46), ("n", "71"), ("how", "not"), ("words", "It stopped at once.")), "tb", runs46, ben46);
        var both46 = Tryout.Said(T.Read(N("tree").VersionFile(kept46)));
        Ask.Respond(a, "POST", "/tried", Sent46(("token", "tb"), ("version", kept46), ("n", "71"), ("how", "works"), ("words", "After a restart.")), "tb", runs46, ben46);
        var after46 = Tryout.Said(T.Read(N("tree").VersionFile(kept46)));
        string his46 = Ask.Respond(a, "GET", "/try", "", "tb", runs46, ben46).Content, mine46 = Ask.Respond(a, "GET", "/try", "", "tok", runs46).Content;
        string record46 = T.ReadText(N("tree").VersionFile(kept46));
        Check(both46[71] is [{ Works: true } owner46, { Works: false } guest46] && owner46.Said.Contains("by Tester") && guest46.Said.EndsWith("by Ben, " + a.Issues()[^1].Id)
              && (T.Get(a.Issues()[^1].L, "FOUND BY") ?? "").StartsWith("guest (Ben,") && a.Issues()[^1].Reported && a.Issues()[^1].About.Contains("It stopped at once.")
              && after46[71] is [{ Works: true }, { Works: true } later46] && later46.Said.EndsWith("by Ben") && after46[72].Count == 1 && !record46.Contains("It stopped at once.") && !record46.Contains("After a restart.")
              && his46.Contains("action=\"/tried\"") && his46.Contains("It is recorded under your name") && !his46.Contains("How much it matters") && his46.Contains("<fieldset disabled class=\"setup notyours\"")
              && his46.Contains("on the computer this page runs on") && mine46.Contains("How much it matters") && !mine46.Contains("notyours"),
            "what two people say of the same walk-through is kept side by side on the build, each under their own name, and a person's later word takes the place of their own earlier one; the words of someone who is not an owner " +
            "are kept on what they reported and not on the build's record, which roles are given; someone with no seat is not asked how much an issue matters, and is not offered the commands");
        T.WriteText(a.Rel("frame.md"), frame46);

        // The builder of the whole application says how it is started. What a person gave stands before it.
        T.WriteText(Path.Combine(N("tree").CodeDir("v46"), "App.cs"), "// the application");
        string built46 = Roles.Apply(a, new Job("builder", "tree", "s-opus", "v46"), "VERSION: maze/v46\nUSED: NONE\nNOT USED: NONE\nASSUMES: NONE\nFLAGS: NONE\nRAN: built and ran\nCALLERS SEE: NOTHING\nTO BUILD: `make all`\nTO START: run all\nTO TEST: NONE\nOPENS: http://evil.example\n",
            a.NewCallDir("builder", "tree", "s-opus"));
        var own46 = Tryout.CommandsFor(a, "v46");
        Tryout.SetCommands(a, "", "", "", "", "Tester");
        Check(built46.StartsWith("ok") && own46.Start == "run it 9 9 7" && Tryout.CommandsFor(a, "v46") == new Commands("make all", "run all", "", "", "its builder") && !a.Has(Tryout.OwnFile),
            "the builder of the whole application says how it is built, started and checked, and an address that is not on this machine is left out");
        (Ask.OpensPage, Tryout.Opener) = (opens46, opener46);

        // 47 to 50 are in SelfCheck.Away.cs.
        await Away(tmp, espalier, Check);
        // 51 and 52 are in SelfCheck.Pause.cs.
        await Paused(tmp, espalier, Check);
        // 53 to 57 are in SelfCheck.Computer.cs.
        await OnThisComputer(tmp, Check);
        // 58 to 64 are in SelfCheck.Looks.cs.
        LookedAt(tmp, espalier, Check);
        // 65 to 70 are in SelfCheck.Elsewhere.cs.
        await Elsewhere(tmp, espalier, Check);
        // 71 to 75 are in SelfCheck.Scratch.cs.
        await Cleaned(tmp, espalier, Check);
        // 76 to 79 are in SelfCheck.Design.cs.
        Designed(tmp, espalier, Check);
        DesignsCompared(tmp, espalier, Check);
        // 84 to 87 are in SelfCheck.DesignerAsks.cs.
        DesignerAsked(tmp, espalier, Check);
        // 88 to 90 are in SelfCheck.Qr.cs.
        QrCodes(tmp, espalier, Check);
        // 91 to 93 are in SelfCheck.Quality.cs.
        ReadAndDocumented(tmp, espalier, Check);
        // 94 and 95 are in SelfCheck.Pictures.cs.
        PicturesDrawn(tmp, espalier, Check);
        NewBuildAsked(tmp, espalier, Check);
        // Unity 1 to 3 are in SelfCheck.Unity.cs.
        OnUnity(tmp, espalier, Check);

        Check(EspalierFiles() == before, "Espalier's folder was not written to: every file the run made is in the application's folder or the pack");
        Check(File.Exists(Path.Combine(home, "code", "grid", "cells", Node.SrcFolder, "Piece.cs")) && Directory.Exists(Path.Combine(home, App.StateFolder, "calls")),
            "code and state are both inside the application's folder");

        Console.WriteLine(Lines());
        Console.WriteLine("---- board.md ----");
        var notes = new List<string>();
        Console.WriteLine(Board.Write(a, Flow.Ready(a, notes), Array.Empty<Job>(), notes));
        Console.WriteLine("---- checks ----");
        foreach (var (ok, what) in checks) Console.WriteLine($"{(ok ? "ok  " : "FAIL")}  {what}");
        int failed = checks.Count(c => !c.Ok);
        Console.WriteLine($"\n{checks.Count - failed} of {checks.Count} checks passed. State kept in {tmp}");
        Console.WriteLine("This checks the orchestration with scripted replies. No model was called.");
        return failed == 0 ? 0 : 1;
    }

    static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
    }

    static string File_(string path, params string[] lines) => $"=== FILE: {path} ===\n{string.Join("\n", lines)}\n=== END FILE ===\n";

    /// <summary>What the scripted stand-in says of an issue, a piece or a look, and the task it was given last.</summary>
    static string standInSays = "", task37 = "";
    /// <summary>What the scripted model says for each call.</summary>
    /// <summary>How the scripted comparer writes its FORWARD line: by name, by the folder of the code, or NONE.</summary>
    static string forwardAs = "";
    /// <summary>Whether the scripted examiner raises a point. It raises none in the main run, so that the points there keep their numbers.</summary>
    static bool examinerAsks;
    /// <summary>The piece the scripted examiner names as the one at fault. It names none in the main run.</summary>
    static string examinerNames = "UNKNOWN";
    /// <summary>When set, the scripted builder asks the run that is going to stop, as "espalier stop" does, while its own call runs.</summary>
    static bool builderAsksToStop;
    /// <summary>What the scripted builder says a piece that uses its piece sees differently.</summary>
    static string builderCallersSee = "NOTHING";
    /// <summary>What the scripted examiner says of the issues it is shown: STILL, GONE, or nothing at all.</summary>
    static string examinerSays = "STILL";
    /// <summary>The fault the scripted examiner names when it tries one system on its own. It names none in the main run.</summary>
    static string systemFault = "NONE";
    /// <summary>How the scripted triage weighs each issue, where it says the change goes (AS NAMED: where the finder said), and the fix it gives.</summary>
    static string triageWeight = "MINOR", triageAtFault = "UNKNOWN", triageToFix = "NONE";
    /// <summary>Whether the scripted architect gives an interface in two forms and raises the point for it. It raises none in the main run.</summary>
    static bool architectAsks;
    /// <summary>Which items of a request the scripted follow-up finds the platform now meets.</summary>
    static string followUpMet = "NONE";

    static string Reply(App a, Job job, string message)
    {
        // One call that takes a while, to show what the scheduler does meanwhile.
        if (job.Role == "framer" && message.Contains("was answered slowly")) Thread.Sleep(4500);
        bool blocks = message.Contains("blocks");
        switch (job.Role)
        {
            case "framer" when job.Variant == "revise" && message.Contains("Also draw a margin."):
                // A second change of course. The frame rests on what it keeps and on one answer that had been set aside.
                return File_("frame.md", "# Frame", "1. STATED: It draws a maze so a player can see the walls.", "2. ANSWERED (P0001): Walls are drawn as filled blocks.", "3. STATED: It has a margin.")
                     + "STATEMENTS: 2 stated, 0 proposed, 1 answered\nPOINTS: NONE\nNOW: You want the picture of the maze, with a margin.\n" +
                       "KEEP: P0002, P0003, P0009, P0011, P0012, P0013, P0014\nDROP: NONE\nRESTORE: P0010\n";

            case "framer" when job.Variant == "revise" && message.Contains("THE OWNER HAS SAID THIS"):
                // The owner said something about the whole application: the frame is written again from the
                // description, a detail is decided, a point is dropped, and what was understood is read back.
                return File_("frame.md", "# Frame", "1. STATED: It draws a maze so a player can see the walls.", "2. ANSWERED (P0001): Walls are drawn as filled blocks.")
                     + File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: How wide is the margin?", "FOR: owner", "INTERRUPT: no", "LEVEL: detail", "PROPOSED: One cell wide.",
                           "", "(a) One cell, which is built on.", "(b) None.")
                     + "STATEMENTS: 1 stated, 0 proposed, 1 answered\nPOINTS: NEW-1\nNOW: You want only the picture of the maze, with no sound.\n" +
                       "KEEP: P0002, P0003, P0011, P0012, P0013\nDROP: P0014 | sound is no longer wanted\nDROP: P0077 | there is no such point\nRESTORE: NONE\n";

            case "framer" when job.Variant == "revise":
                // The owner answered a point raised on the frame: the frame is written again, and raises nothing new.
                bool told = message.Contains("THE FRAME AS IT STANDS") && message.Contains("The rule changed on: P0001") && message.Contains("P0001 (answered, being read back)");
                return File_("frame.md", "# Frame", "1. STATED: It draws a maze so a player can see the walls.",
                           told ? "2. ANSWERED (P0001): Walls are drawn as filled blocks." : "2. the framer was not told what changed", "3. PROPOSED (P0002): A maze with no cells draws nothing.")
                     + "STATEMENTS: 1 stated, 1 proposed, 1 answered\nPOINTS: NONE\n";

            case "framer":
                // Each proposal the owner could want otherwise has a point, and the point says what is built on meanwhile.
                return File_("frame.md", "# Frame", "1. STATED: It draws a maze so a player can see the walls.", "2. PROPOSED (NEW-1): Walls are thin lines.",
                           "3. PROPOSED (NEW-2): A maze with no cells draws nothing.")
                     + File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: Are walls drawn as lines or as filled blocks?", "FOR: owner", "INTERRUPT: no", "PROPOSED: Walls are thin lines.",
                           "", "(a) Thin lines, which the frame builds on.", "(b) Filled blocks, which read better when the maze is small.")
                     + File_("points/NEW-2/point.md", "POINT: NEW-2", "ABOUT: What is drawn for a maze with no cells?", "FOR: owner", "INTERRUPT: no", "PROPOSED: A maze with no cells draws nothing.")
                     + "STATEMENTS: 1 stated, 2 proposed, 0 answered\nPOINTS: NEW-1, NEW-2\n";

            case "overseer":
            {
                // The ids are the application's own: the overseer names questions by the ids it was shown.
                string Q(string about) => a.Points().First(x => x.About == about).Id;
                if (message.Contains("THE OWNER SAID THIS ABOUT IT"))
                    return $"RESTORE: {Q("Does a gate echo?")} | the owner says the echo matters\nKEEP: {Q("What color is the floor?")}, {Q("What color is a gate?")}\n" +
                           "SUMMARY: I brought the echo question back and gave the floor back to you.\n";
                return File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: Which edges of the maze are drawn?", "FOR: owner", "INTERRUPT: no", "LEVEL: shape", "PROPOSED: All four edges are drawn.",
                           $"REPLACES: {Q("Is the north edge drawn?")}, {Q("Is the south edge drawn?")}", "", "(a) All four.", "(b) None, so mazes can be set side by side.")
                     + $"SAME: {Q("Which color are gates drawn in?")} as {Q("What color is a gate?")} | both ask the color of a gate\n" +
                       $"SETTLED: {Q("What color is the floor?")} | The floor is grey, like the walls | the owner's own answer to it\n" +
                       $"DETAIL: {Q("How thick is a wall line?")} | One pixel wide | whoever draws the wall can settle it\n" +
                       $"GONE: {Q("Does a gate echo?")} | sound was dropped\nGONE: P0077 | there is no such point\nSAME: {Q("What color is a gate?")} as P0077 | nothing\n" +
                       $"KEEP: {Q("What color is a gate?")}, {Q("Is there a roof?")}\n" +
                       "SUMMARY: Two questions asked the color of a gate, so one is left. Your own answer settles the floor.\n";
            }

            case "cataloger" when job.Target == "pack":
                // The first listing drafts pack.md too, and names two things that are not paths. The refresh adds a
                // part, keeps Draw and Grid as they were, and says that Samples is examples.
                bool again = job.Variant == "refresh";
                return File_("pack/parts.md", new[]
                           {
                               "LEFT OUT: tests, bin and obj folders", "", "PART: Draw", "KIND: library", "FILES: Draw, docs/draw.md, NoSuchFolder", "FOR: Drawing lines.",
                               "", "PART: Grid", "FILES: Grid/", "FOR: Holding cells.",
                               "", "PART: Samples", again ? "KIND: examples" : "KIND: library", "FILES: samples", "FOR: Seeing how a maze is drawn.",
                           }
                           .Concat(again ? new[] { "", "PART: Sound", "FILES: Sound", "FOR: Playing a note." } : Array.Empty<string>()).ToArray())
                     + (again ? "" : File_("pack/pack.md", "PACK: other", "PLATFORM: /elsewhere", "MAINTAINER: Somebody else", "RULES: README.md", "BUILD: make", "BUILD OUTPUT: bin, obj", "", "Guides are in docs/."))
                     + $"PARTS: {(again ? 4 : 3)}\nPACK: {(again ? "LEFT AS IT IS" : "RULES, BUILD and the notes")}\nNOT READ: NONE\n";

            case "cataloger" when job.Target == "pack/Samples":
                // Read as a library the first time. Read as examples once the list says so: one line for the sample, none of its types.
                bool examples = message.Contains("KIND: examples") && message.Contains("This part is EXAMPLES") && !message.Contains("Demo.Main");
                return File_("pack/purpose-index.md", "## Samples", examples ? "- See how a maze is drawn: `samples/Demo.cs`. Calls `Lib.Draw.Line`." : "- Run the demo: `Demo.Main`. no guide")
                     + "PART: Samples\nPROVIDES: 1\nDISAGREEMENTS: 0\nREQUESTS: NONE\nNOT READ: NONE\n";

            case "cataloger" when job.Target == "pack/Draw" && job.Variant == "":
                return File_("pack/purpose-index.md", "## Draw", "", "- Draw a line between two points: `Lib.Draw.Line`. docs/draw.md")
                     + File_("pack/vocabulary.md", "## Draw", "- stroke: a line that has a width")
                     + File_("requests/NEW-1.md", "REQUEST: NEW-1", "KIND: documents", "WHAT: 1 place where the Draw guide and the source disagree", "WHERE: docs/draw.md",
                           "WAITING: NONE", "", "- docs/draw.md:3 says Line takes a width. Draw/Draw.cs:1 takes none. Wrong: document",
                           // Two items as a model writes them when it forgets the rule: a file by its bare name, and a path that is not there.
                           "- draw.md:5 says Line returns its length. Draw.cs:2 returns nothing. Wrong: source",
                           "- Old/Gone.md:1 says Line is slow. Draw/Draw.cs:1 does no such thing. Wrong: cannot tell")
                     + "PART: Draw\nPROVIDES: 1\nDISAGREEMENTS: 1\nREQUESTS: NEW-1\nNOT READ: NONE\n";

            case "cataloger" when job.Target == "pack/Draw":
                // The refresh is given the section as it stands, with the line a survey added, and writes it again in full.
                bool given = message.Contains("its section of pack/purpose-index.md as it stands") && message.Contains("Lib.Draw.Path") && message.Contains("Draw/Draw.cs") && !message.Contains("tests/T.cs");
                return File_("pack/purpose-index.md", "## Draw", "- Draw a line of a given width between two points: `Lib.Draw.Line`. docs/draw.md",
                           given ? "- Draw a wall as a run of lines: Lib.Draw.Path" : "- the refresh was not given what it needs")
                     + "PART: Draw\nPROVIDES: 2\nDISAGREEMENTS: 0\nREQUESTS: NONE\nNOT READ: NONE\n";

            case "cataloger":
                string part = job.Target["pack/".Length..];
                return File_("pack/purpose-index.md", $"## {part}", part == "Grid" ? "- Hold a grid of cells: `Lib.Grid`. no guide" : "- Play one note: `Lib.Sound.Note`. no guide")
                     + $"PART: {part}\nPROVIDES: 1\nDISAGREEMENTS: 0\nREQUESTS: NONE\nNOT READ: NONE\n";

            case "surveyor":
                // It hands in only what it adds. Two of these three lines are in the pack already.
                return File_("survey.md", "Draw a wall: EXISTS, Lib.Draw", "Hold the cells: EXISTS, Lib.Grid", "Thick walls: MISSING")
                     + File_("pack/purpose-index.md", "## Draw", "Draw a line between two points: Lib.Draw.Line. docs/draw.md", "Draw a wall as a run of lines: Lib.Draw.Path",
                           "## Grid", "- Hold a grid of cells: `Lib.Grid`. No guide.")
                     + "NEEDS: 2 exist, 0 partial, 1 missing\nAGAINST THE FRAME: 0\nDISAGREEMENTS: 0\nNOT READ: NONE\n";

            case "decomposer" when job.Target == "tree" && job.Variant == "":
                return File_("tree/spec.md", "PIECE: maze", "STATE: draft", "PURPOSE: Show a player where the walls are.", "OFFERS: a picture of a maze",
                           "USES: piece grid : the cells", "USES: piece draw : the picture", "SETS: 1 version : it only joins the two systems")
                     + File_("tree/grid/spec.md", "PIECE: grid", "PURPOSE: Hold the maze.", "OFFERS: the cells and which walls each has")
                     + File_("tree/draw/spec.md", "PIECE: draw", "PURPOSE: Turn cells into a picture.", "OFFERS: a picture of the walls",
                           "USES: piece grid : which walls each cell has", "USES: platform Lib.Draw.Line : to draw each wall", "USES: platform Lib.Draw.Thick : for thick walls",
                           "RESTS ON: P0001 : walls are drawn as lines", "LEAVES OPEN: the order walls are drawn in", "SETS: 2 versions : the wall order could be read two ways",
                           "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid.Cells |", "| 2 | Lib.Draw.Line |", "| 3 | a |", "| 4 | b |", "| 5 | c |", "| 6 | d |")
                     + "NODES: tree, tree/grid, tree/draw\nLEAVES: tree/draw\nPOINTS: NONE\n";

            case "decomposer" when job.Target == "tree/grid" && job.Variant == "":
                return File_("tree/grid/spec.md", "PIECE: grid", "PURPOSE: Hold the maze.", "OFFERS: the cells and which walls each has", "USES: piece grid/cells : the cells")
                     + File_("tree/grid/cells/spec.md", "PIECE: grid/cells", "PURPOSE: Hold the cells.", "OFFERS: each cell's walls", "USES: platform Lib.Grid : to hold them",
                           "RESTS ON: P0002 : an empty maze has no cells", "SETS: 1 version : a direct table of calls", "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid |")
                     + File_("tree/grid/cells/alt-2/spec.md", "PIECE: grid/cells/alt-2", "PURPOSE: Hold the cells, one list per row.", "OFFERS: each cell's walls",
                           "USES: platform Lib.Grid : to hold them", "SETS: 1 version : the design is unsure", "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid |")
                     + "NODES: tree/grid, tree/grid/cells, tree/grid/cells/alt-2\nLEAVES: tree/grid/cells\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise" && job.Target == "tree/grid/cells" && message.Contains("marked by hand: row order"):
                // As a model writes it: the spec again, without the lines Espalier keeps.
                return File_("tree/grid/cells/spec.md", "PIECE: grid/cells", "PURPOSE: Hold the cells.", "OFFERS: each cell's walls, and which cells are its neighbors, in row order",
                           "USES: platform Lib.Grid : to hold them", "RESTS ON: P0002 : an empty maze has no cells", "SETS: 1 version : a direct table of calls",
                           "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid |")
                     + "NODES: tree/grid/cells\nLEAVES: tree/grid/cells\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise" && job.Target == "tree/grid" && message.Contains("in row order"):
                // Nothing grid says depends on the order of the cells, so it writes no file.
                return "STANDS: grid takes only the cells from grid/cells, and they are still offered.\nNODES: NONE\nLEAVES: NONE\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise" && job.Target == "tree/grid/cells":
                return File_("tree/grid/cells/spec.md", "PIECE: grid/cells", "PURPOSE: Hold the cells.", "OFFERS: each cell's walls, and which cells are its neighbors",
                           "USES: platform Lib.Grid : to hold them", "RESTS ON: P0002 : an empty maze has no cells", "SETS: 1 version : a direct table of calls",
                           "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid |")
                     + "NODES: tree/grid/cells\nLEAVES: tree/grid/cells\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise" && job.Target == "tree/grid/cells/alt-2":
                return File_("tree/grid/cells/alt-2/spec.md", "PIECE: grid/cells/alt-2", "PURPOSE: Hold the cells, one list per row.", "OFFERS: each cell's walls, and which cells are its neighbors",
                           "USES: platform Lib.Grid : to hold them", "SETS: 1 version : the design is unsure", "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid |")
                     + "NODES: tree/grid/cells/alt-2\nLEAVES: tree/grid/cells/alt-2\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise" && job.Target == "tree/grid":
                return File_("tree/grid/spec.md", "PIECE: grid", "PURPOSE: Hold the maze.", "OFFERS: The cells, and which walls each has.", "USES: piece grid/cells : the cells and their neighbors")
                     + "NODES: tree/grid\nLEAVES: NONE\nPOINTS: NONE\n";

            case "decomposer" when job.Variant == "revise":
                return File_("tree/draw/spec.md", "PIECE: draw", "PURPOSE: Turn cells into a picture.", "OFFERS: a picture of the walls",
                           "USES: piece grid : which walls each cell has", "USES: platform Lib.Draw.Line : to outline each block",
                           "RESTS ON: P0001 : walls are drawn as filled blocks", "SETS: 2 versions : the fill order could be read two ways",
                           "PLAN:", "| step | call |", "|---|---|", "| 1 | Lib.Grid.Cells |", "| 2 | Lib.Draw.Line |", "| 3 | a |", "| 4 | b |", "| 5 | c |", "| 6 | d |")
                     + "NODES: tree/draw\nLEAVES: tree/draw\nPOINTS: NONE\n";

            case "binder" when message.Contains("THE BINDING AS IT WAS MADE"):
                return File_($"{job.Target}/binding.md", "USES: platform Lib.Draw.Line: bound as written. Draw/Draw.cs:1, read again.")
                     + "BOUND: 1\nREBOUND: 0\nRESHAPED: 0\nASKED: NONE\nADAPTERS: NONE\nREQUESTS: NONE\n";

            case "binder":
                bool thick = T.ReadText(a.FindNode(job.Target)!.SpecPath).Contains("Lib.Draw.Thick");   // a role with tools opens the file itself
                return File_($"{job.Target}/binding.md", "USES: platform (each line): bound as written")
                     + (thick ? File_("requests/NEW-1.md", "REQUEST: NEW-1", "KIND: missing", "WHAT: a way to draw a thick wall", "WHERE: Lib.Draw",
                                      "WHY: draw needs it", "TRIED FIRST: Line twice; it leaves gaps", "BREAKS: NOTHING", "WAITING: tree/draw") : "")
                     + $"BOUND: 1\nREBOUND: 0\nRESHAPED: 0\nASKED: NONE\nADAPTERS: NONE\nREQUESTS: {(thick ? "NEW-1" : "NONE")}\n";

            case "question-writer":
                // P0003 is the question the collision check raises. The writers disagree on it, as on P0001, so it waits for the owner.
                string kind = job.Target is "P0001" or "P0003" && job.Model == "s-opus" ? "CHOICE" : "SETTLED";
                string rule = job.Target == "P0001" ? "Walls are drawn as lines." : "A maze with no cells draws nothing.";
                return $"KIND: {kind}\nFOR THE OWNER\nHow should a wall look?\nA: a thin line\nB: a filled block\nIf you do not answer I will draw lines.\n" +
                       $"RULE: {rule}\nBREAKS: NOTHING\nTOUCHES: NONE\nCHECKS\nEvidence: read the frame\nOutside practice: none found\nAgainst: blocks read better when small\nDOUBTS: none\n";

            // The stand-in, in the fourth application. P0005 and P0007 it is unsure of. One pushback objects to its answer on P0003, before its reply and after.
            case Flow.StandInName when standInSays.Length > 0:
                return standInSays;
            case Flow.StandInName when job.Variant == StandInWork.Look:
                return "Nothing goes against the record.\nOVERTURN: NONE\n";
            case Flow.StandInName when message.Contains("THE OBJECTIONS TO YOUR ANSWER"):
                return "It stands.\nREPLY: The owner chose the same on the first application.\n";
            case Flow.StandInName:
                bool unsure = job.Target is "P0005" or "P0007";
                return $"ANSWER: (b)\nFROM: {(unsure ? "my own judgment" : "the first application, P0001")}\nSURE: {(unsure ? "low" : "high")}\nWHY: The owner answered the same there.\n";
            case "answer-writer" when message.Contains("WHO GAVE IT"):
                return $"AS TYPED: (b)\nRULE AS READ: Otherwise, for {job.Target}.\nADDED: NONE\nDEFERS: no\nBEYOND: Draw every maze in blue.\nCONSEQUENCE: None worth naming.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: NONE\n";
            case "pushback" when message.Contains("WHO GAVE IT") && job.Target == "P0003" && job.Model == "s-codex":
                return "Otherwise is not a choice anyone can build.\nRULE AS READ: Otherwise.\nVERDICT: OBJECT\nOBJECTS TO: ANSWER\nCHANGES: NOTHING\nFOLLOW-UP: NONE\nCHOICES: NONE\nEVIDENCE: NONE\n";

            case "pushback" when job.Target == "P0013" && message.Contains("WHAT YOU SAID OF THE FIRST READ-BACK"):
                return "It still says more than the answer.\nRULE AS READ: Doors are grey.\nVERDICT: OBJECT\nOBJECTS TO: READ-BACK\nCHANGES: NOTHING\nFOLLOW-UP: NONE\nCHOICES: NONE\nEVIDENCE: NONE\n";

            case "pushback" when job.Target == "P0012" && job.Model == "s-codex" && message.Contains("THE PERSON HAS REPLIED ONCE ALREADY"):
                return "It is still not a color that was offered.\nRULE AS READ: Walls are grey.\nVERDICT: OBJECT\nOBJECTS TO: ANSWER\nCHANGES: NOTHING\nFOLLOW-UP: NONE\nCHOICES: NONE\nEVIDENCE: NONE\n";

            case "pushback" when message.Contains("Which language"):
                return "It can be built.\nRULE AS READ: The application is written in TypeScript.\nVERDICT: ACCEPT\nCHANGES: NOTHING\nFOLLOW-UP: NONE\nEVIDENCE: NONE\n";

            case "pushback":
                return message.Contains("GIVEN BY: nobody yet")
                    ? "It can be built.\nRULE AS READ: A maze with no cells draws nothing.\nVERDICT: ACCEPT\nCHANGES: NOTHING\nFOLLOW-UP: NONE\nEVIDENCE: NONE\n"
                    : "It can be built and the picture changes.\nRULE AS READ: Walls are drawn as filled blocks.\nVERDICT: NOTICE\nCHANGES: every picture drawn so far\nFOLLOW-UP: NONE\nEVIDENCE: NONE\n";

            case "answer-writer" when message.Contains("THE OBJECTIONS TO YOUR READ-BACK"):
                return "AS TYPED: grey\nRULE AS READ: Doors are grey.\nADDED: NONE\nDEFERS: no\nBEYOND: NONE\nCONSEQUENCE: None.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: NONE\n";

            case "answer-writer" when message.Contains("too detailed"):
                return "AS TYPED: This is too detailed. I only want the picture.\nRULE AS READ: A click.\nADDED: NONE\nDEFERS: yes\nBEYOND: I only want the picture.\nCONSEQUENCE: None.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: NONE\n";

            case "answer-writer" when message.Contains("The person replied: (a) The floor's grey"):
                return "AS TYPED: grey\nRULE AS READ: Walls are the grey of the floor.\nADDED: NONE\nDEFERS: no\nCONSEQUENCE: A wall cannot be told from the floor by its color.\nWHY IT CHANGED: You said which grey.\nRESTS: NONE\n";

            case "answer-writer" when message.Contains("unsure"):
                return "AS TYPED: b. unsure, really & truly\nRULE AS READ: One unit.\nADDED: NONE\nDEFERS: yes\nCONSEQUENCE: None.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: NONE\n";

            case "answer-writer" when message.Contains("Which language"):
                return "AS TYPED: TypeScript\nRULE AS READ: The application is written in TypeScript.\nADDED: NONE\nDEFERS: no\nCONSEQUENCE: None.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: NONE\n";

            case "answer-writer":
                return "AS TYPED: blocks\nRULE AS READ: Walls are drawn as filled blocks.\nADDED: NONE\nDEFERS: no\n" +
                       "CONSEQUENCE: Two walls that meet at a corner overlap, so the corner is drawn twice.\nWHY IT CHANGED: FIRST ANSWER\nRESTS: draw\n";

            case "collision":
                return message.Contains("ANSWER: Walls are drawn as filled blocks")
                    ? "Blocks need a size, and an empty maze gives none.\n\nCOLLISION: P0001, P0002\nQUESTION: How big is a block when the maze has no cells?\n" +
                      "CASE: A block's size comes from the cells.\nAn empty maze has none.\nCHOICES:\n(a) Draw nothing.\n(b) Draw one block.\n"
                    : "NONE\n";

            case "builder":
                if (builderAsksToStop) T.WriteText(a.Rel(Scheduler.StopFile), "asked by the self-check\n");
                string v = job.Variant;
                bool guess = job.Target == "tree/draw" && v == "v1";
                // As a model did on its first real run: a flag and a question about the same guess, under one number.
                if (job.Target == "tree/extra/second")
                    return File_("code/Total.cs", "// the total, by the small model")
                         + File_("flags/NEW-1.md", "FLAG: NEW-1", "ASSUMED: the total starts at zero")
                         + File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: Where does the total start?", "LEVEL: detail", "PROPOSED: At zero.")
                         + $"VERSION: {job.Target}/{v}\nCODE: here\nUSED: NONE\nNOT USED: NONE\nASSUMES: NEW-1=at zero\nFLAGS: NEW-1\nRAN: could not run without tools\nCALLERS SEE: {builderCallersSee}\n";
                return (job.Model == "s-small" ? File_("code/Cells.cs", "// cells, by the small model") : "")
                     + (guess ? File_("flags/NEW-1.md", "FLAG: NEW-1", "ASSUMED: walls on the outer edge are drawn too", "STATE: held") : "")
                     + $"VERSION: {job.Target}/{v}\nCODE: here\nUSED: Lib.Grid{(job.Target == "tree/draw" ? ", Lib.Draw.Line" : "")}\nNOT USED: NONE\n" +
                       $"ASSUMES: {(guess ? "P0001=" + (blocks ? "blocks" : "lines") : "NONE")}\nFLAGS: {(guess ? "NEW-1" : "NONE")}\nRAN: built and ran on one maze\nCALLERS SEE: {builderCallersSee}\n";

            case "follow-up":
                return $"MET: {followUpMet}\nBECAUSE: the guide now agrees with the source\n";

            case "architect":
                return File_("architecture.md", "ARCHITECTURE: maze", "", "## In short", "A maze is made as cells, and a picture is drawn of them.", "",
                             "## Flows", "EXTERNAL: player : whoever asks for a maze", "FLOW: player -> draw : a size", "FLOW: grid -> draw : the cells", "FLOW: draw -> player : a picture", "", "## Layers", "LAYER: model : the maze and its cells", "LAYER: view : what is drawn", "",
                             "## Systems", "SYSTEM: grid : LAYER model : the cells of a maze", "USES: nothing", "OFFERS: Cells(width, height) gives the cells, row by row",
                             "SYSTEM: draw : LAYER view : the picture of a maze", "USES: grid", "OFFERS: Draw(cells) gives the picture as text",
                             "", "## Other shapes", "SHAPE: one system : grid and draw are one system", "Less to join up. Nothing else can use the cells.", "SYSTEM: maze : LAYER model : cells and picture", "FLOW: maze -> player : a picture")
                     + (architectAsks ? File_("points/NEW-1/point.md", "Should grid hand out its cells as one list or one at a time?", "", "(a) One list.", "(b) One at a time.") : "")
                     + $"SYSTEMS: 2\nFORMS: {(architectAsks ? "grid" : "NONE")}\nPOINTS: {(architectAsks ? "NEW-1" : "NONE")}\n";

            case "examiner":
            {
                // What it is shown as known already it does not name again: it says whether each is still so.
                int at = message.IndexOf("--- issues already known ---", StringComparison.Ordinal);
                var shown = at < 0 ? new List<string>() : Regex.Matches(message[at..], @"^(I\d{4}) \(", RegexOptions.Multiline).Select(m => m.Groups[1].Value).ToList();
                string fault = job.Target != "tree" ? systemFault
                    : examinerNames == "UNKNOWN" && shown.Count > 0 ? "NONE" : $"{examinerNames}: a maze of one cell gives no picture";
                return File_("evidence/NEW-1/evidence.md", "Promise 1: kept. Ran the top level on one maze, twice: the same picture both times.",
                             "Promise 2: broken. A maze of one cell gives no picture.")
                     + (examinerAsks ? File_("points/NEW-2/point.md", "A maze of one cell: should it give an empty picture or be refused?", "", "(a) An empty picture.", "(b) Refused.") : "")
                     + $"EVIDENCE: NEW-1\nTRIED: 2\nFAULT: {fault}\n"
                     + (shown.Count > 0 && examinerSays.Length > 0 ? $"{examinerSays}: {string.Join(", ", shown)}\n" : "")
                     + $"NOT TRIED: the screen, which no tool here can open\nPOINTS: {(examinerAsks ? "NEW-2" : "NONE")}\n";
            }

            case "triage":
            {
                // One block for each issue it was given to weigh, and the order of what is kept for later, newest first.
                string weigh = message[message.IndexOf("--- the issues to weigh ---", StringComparison.Ordinal)..message.IndexOf("--- the issues already open ---", StringComparison.Ordinal)];
                var toWeigh = Regex.Split(weigh, @"\n(?=I\d{4}\n)").Where(x => Regex.IsMatch(x, @"^I\d{4}\n"))
                    .Select(x => (Id: x[..5], Named: Regex.Match(x, @"^    IT NAMED: (.*)$", RegexOptions.Multiline).Groups[1].Value)).ToList();
                var open = Regex.Matches(message[message.IndexOf("--- the issues already open ---", StringComparison.Ordinal)..], @"^(I\d{4}) \(later", RegexOptions.Multiline).Select(m => m.Groups[1].Value);
                return string.Concat(toWeigh.Select(g =>
                           $"ISSUE: {g.Id}\nWEIGHT: {triageWeight}\nAT FAULT: {(triageAtFault == "AS NAMED" ? g.Named : triageAtFault)}\nTO FIX: {triageToFix}\nBECAUSE: a maze of one cell is rare\n\n"))
                     + $"LATER ORDER: {string.Join(", ", toWeigh.Select(g => g.Id).Concat(open).Reverse())}\n";
            }

            case "repair":
                return $"The change is on a branch.\nREQUEST: {job.Target}\nCHANGE: branch fix/{job.Target.ToLowerInvariant()}\nBREAKS: NOTHING\nDOCS: NONE\nSOURCE WRONG: NONE\n";

            case "outfitter":
            {
                // A role with tools opens the files itself. A point is raised only once the description asks for a second
                // language, so that the points of the main run keep their numbers.
                bool asked = T.ReadText(a.Rel("description.md")).Contains("a second language");
                var language = a.Points().FirstOrDefault(p => p.RaisedByRole == "outfitter");
                bool other = job.Variant == "revise" && language != null && language.RuleNow.Contains("TypeScript");
                bool surveyed = message.Contains("survey.md");
                string onPoint = language != null ? $" ({language.Id})" : asked ? " (NEW-1)" : "";
                return File_("outfit.md", "OUTFIT: demo", "",
                           (other ? "- Language: TypeScript. The answer asks for it." : "- Language: C#. The platform is written in it.") + onPoint,
                           "- Runs on: what the platform's samples run on.",
                           surveyed ? "- From outside the platform: nothing. The survey marks no need MISSING." : "- From outside the platform: not known before the survey.")
                     + (asked && language == null ? File_("points/NEW-1/point.md", "POINT: NEW-1", "ABOUT: Which language is the application written in?", "LEVEL: detail", "PROPOSED: C#, as the platform is.") : "")
                     + $"REPLACED: {(other ? "C#, by TypeScript" : "NONE")}\nPOINTS: {(asked && language == null ? "NEW-1" : "NONE")}\n";
            }

            case "comparer":
                var versions = Regex.Matches(message, @"VERSION (\S+/v\d+):").Select(m => m.Groups[1].Value).ToList();
                if (forwardAs == "none")
                    return File_("evidence/NEW-1/evidence.md", "The only version does not build: a name in it means two things.")
                         + "EVIDENCE: NEW-1\nINPUTS: 0 real, 0 generated\nDIFFERENCE: BUG: 1: it does not build\nFORWARD: NONE\nPOINTS: NONE\n";
                string sent = forwardAs == "folder" ? $"{a.Code.Replace('\\', '/')}/{versions.LastOrDefault()}" : versions.LastOrDefault() ?? "";
                return File_("evidence/NEW-1/evidence.md", "Ran each version on 3 mazes, twice.", "No bug. One trade-off: time.")
                     + $"EVIDENCE: NEW-1\nINPUTS: 0 real, 3 generated\nDIFFERENCE: TRADE-OFF: 3: the second is faster\nFORWARD: {sent}\nPOINTS: NONE\n";
        }
        return "";
    }
}
