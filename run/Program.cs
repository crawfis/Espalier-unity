using System.Text.RegularExpressions;

namespace Espalier;

static class Program
{
    const string Usage = """
        espalier: keeps the state of an application under its .espalier folder, and runs what is ready.

          espalier                                   open the page, where all of this can be done. Outside an application
                                                     it is the start page: set one up, or open one you have
          espalier help                              this list

        Run these in the application's own folder (or add --app <folder>). After "init", the application
        has its own way in: .espalier\espalier.cmd, and .espalier/espalier.sh for a Bash shell.

          espalier init [--repositories <folder>] [--code <folder>] [--name <n>] [--owner <n>]
                                                     set this folder up as a Unity game, or point it at Espalier again.
                                                     The Unity pack is started where there is none, from the repositories
                                                     in that folder, or in the one Espalier's own folder is in
          espalier init --pack <folder> [--platform <folder>]
                                                     the same, built on another pack, or on a platform that has none yet
          espalier run [--max <n>] [--only <role,role>] [--under <part>] [--watch] [--publish]
                                                     run everything that is ready, until nothing is.
                                                     --watch keeps going and picks up new answers.
                                                     --publish then assembles the whole application from
                                                     what is chosen and examines it; without it, once a
                                                     build has been kept, the systems are mended on their own
          espalier run --persist [--until <when>]    keep going: with nothing to do the run rests, uses no model,
                                                     and goes on when something becomes ready. It ends when it is
                                                     asked to stop, or at --until: a time (07:00), or 'kept', when
                                                     a build is kept. What it prints is also in .espalier\run.log.
                                                     The options of run above can go with it
          espalier ready [--under <part>]            say what would run now, and write the board
                                                     <part> is 'pack' (reading the platform), a system
                                                     (tree/render), or 'app' for the rest
          espalier board                             print what is waiting on whom

          espalier ask [--run <roles>|all|none] [--port <n>] [--door <n>] [--no-open]
                                                     open the page in your browser, as espalier alone does: what waits
                                                     on you, the questions, the build to try, what is running. While
                                                     it is open, answers are read back and pushed back on
          espalier show <point>                      a point, its briefs and its answers
          espalier answer <point> <your answer>      answer a point; it is read back, not taken as final
          espalier reply <point> <your reply> [--to <model>|added]
                                                     reply to what was asked about your answer, or add to it.
                                                     The answer is kept, and is read back again with the reply
          espalier confirm <point>                   the read-back is right
          espalier leave <point>                     leave what was decided for you as it is. It is put on the
                                                     list to check again if its rule changes
          espalier say <your words>                  say something about the whole application, or about how the
                                                     questions are going. It goes into the description, the frame
                                                     is written again from it, and questions that no longer
                                                     arise are dropped
          espalier restore <point>                   bring back a question that was dropped, or an answer that was
                                                     set aside when you changed course
          espalier oversee                           have all the questions looked over together at the next run:
                                                     the same question asked twice, what an answer already
                                                     settles, and details are taken off your list
          espalier flag <flag> confirmed|overturned  a guess a builder made
          espalier choose <piece> <version>           choose a version by hand; what was built on the other is built again
          espalier accept [<version>] ["<your words>"] accept an assembled version: the one chosen now, or one you name.
                                                     Nothing stops; it marks a build you have tried
          espalier issue "<what you saw>" [--on <piece>] [--weight blocking|serious|minor|"nice to have"]
                                                     something you found. It is weighed like what the examiner finds,
                                                     unless you give its weight yourself
          espalier issue <issue> fix|later|drop ["<your words>"]
                                                     fix it now, keep it for later, or drop it
          espalier issue <issue> weigh               take up what someone who is not an owner reported on the
                                                     page: it is then weighed like one of your own
          espalier stop                              ask the run that is going to stop: it starts no new call and
                                                     ends when its running calls have finished
          espalier pause --until <when>              pause a run started with --persist, or with Start building on
                                                     the page, until a time (07:00, or "2026-12-26 07:00"). It then
                                                     goes on by itself. Your own answers are dealt with meanwhile
          espalier resume                            have it go on now
          espalier retry                             try everything again that gave up after two tries
          espalier onward                            when nothing is ready or running: take the changes that waited
                                                     on built pieces, or else the issues kept for later. A run does
                                                     this by itself; a Project's desk asks for it
          espalier architecture                       write architecture.html: the architecture in short, with a diagram
          espalier request <request> merged|declined what the platform maintainer decided
          espalier request <request> say "<words>"   how the maintainer wants it met; repair is given it
          espalier requests                          write every open request to the platform in full into
                                                     requests.md: the one file to give to whoever works there
          espalier stale <piece>                     have a piece specified and built again
          espalier stale pack | pack/<part>          have the platform's parts, or one of them, read again

          espalier call <role> <target> [--model <m>] [--variant <v>]    run one role call by hand
          espalier begin <role> <target> [--model <m>] [--variant <v>]   open a call for someone else to do: it makes
                                                     the call's folder and says what to read
          espalier apply --call <folder>             hand that call in: its reply.md and the files it left

          espalier computer [--save] [--try]         what this computer has to call, and who might hold each seat. It
                                                     calls no model. --save keeps it for this computer, outside
                                                     Espalier's folder. --try first sends each model one line
          espalier models [--try]                    the models in the machine file; --try sends each one line
          espalier selfcheck                         run a scripted application end to end, with no model

        Espalier's own folder is never written to by a run.
        """;

    /// <summary>
    /// A source file that has changed since the program now running was built, when that program is
    /// the one the launcher keeps in run/out. The launcher builds only when there is none. The role
    /// texts are read from disk at each call, so an older program then runs with newer roles, and
    /// a role can be told of a line of its reply that this program does not read.
    /// </summary>
    public static string? NewerSource(string root)
    {
        string run = Path.Combine(root, "run");
        string here = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!here.Equals(Path.GetFullPath(Path.Combine(run, "out")), StringComparison.OrdinalIgnoreCase)) return null;
        return NewerThan(Path.Combine(here, "espalier.dll"), run);
    }

    public static string? NewerThan(string built, string run)
    {
        if (!File.Exists(built) || !Directory.Exists(run)) return null;
        var at = File.GetLastWriteTimeUtc(built).AddSeconds(2);
        return Directory.GetFiles(run, "*.cs").Concat(Directory.GetFiles(run, "*.csproj"))
            .Where(f => File.GetLastWriteTimeUtc(f) > at).OrderByDescending(File.GetLastWriteTimeUtc).Select(Path.GetFileName).FirstOrDefault();
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern uint SetErrorMode(uint mode);

    /// <summary>
    /// Nobody is there to close a dialog. On Windows a program that dies of an error it did not handle may put one up,
    /// and it stays until someone closes it. This tells Windows to show none, for this program and for every program
    /// it starts: a program takes the setting from the one that started it. The program that died still ends with its
    /// error on standard error and its exit code, which is what a call reads.
    /// </summary>
    static void NoErrorDialogs()
    {
        if (!OperatingSystem.IsWindows()) return;
        const uint failCriticalErrors = 0x0001, noFaultDialog = 0x0002, noOpenFileDialog = 0x8000;
        SetErrorMode(failCriticalErrors | noFaultDialog | noOpenFileDialog);
    }

    static async Task<int> Main(string[] argv)
    {
        NoErrorDialogs();
        try { return await Go(argv); }
        catch (EspalierError e) { Console.Error.WriteLine(e.Message); return 2; }
    }

    static async Task<int> Go(string[] argv)
    {
        var pos = new List<string>();
        var opt = new Dictionary<string, string>();
        for (int i = 0; i < argv.Length; i++)
        {
            if (!argv[i].StartsWith("--")) { pos.Add(argv[i]); continue; }
            bool flag = argv[i] is "--try" or "--dry" or "--watch" or "--no-open" or "--publish" or "--persist" or "--save" || i + 1 >= argv.Length;
            opt[argv[i][2..]] = flag ? "yes" : argv[++i];
        }
        if (pos.Count > 0 && pos[0] is "help" or "-h" || opt.ContainsKey("help")) { Console.WriteLine(Usage); return 0; }
        // With no command the page is opened: it is where everything starts.
        string cmd = pos.Count > 0 ? pos[0] : "ask";
        string root = FindRoot(opt.GetValueOrDefault("root"));
        if (NewerSource(root) is { } newer)
            Console.Error.WriteLine($"  note    This is an older build of Espalier: run/{newer} has changed since it was built, and the roles already use their newer texts.\n" +
                                    $"          Close the answering page if it is open, delete {Path.Combine(root, "run", "out")} and run this again.");
        if (cmd == "selfcheck") return await SelfCheck.Run(root);
        if (Computer.Behind(root)) Console.Error.WriteLine($"  note    Espalier's own machine.md has changed since this computer's file was saved, and this computer's is the one that is read. To see what differs: espalier computer");
        if (cmd == "computer") return await ThisComputer(root, opt.ContainsKey("save"), opt.ContainsKey("try"));
        if (cmd == "models") return await Models(root, opt.ContainsKey("try"));
        if (cmd == "init") { Console.WriteLine(Setup.Init(root, Path.GetFullPath(opt.GetValueOrDefault("app") ?? Directory.GetCurrentDirectory()), opt)); return 0; }

        // The person may have gone to the default branch, where the application's files are not.
        if (Branch.GoBack(root, Path.GetFullPath(opt.GetValueOrDefault("app") ?? Directory.GetCurrentDirectory())) is { } back) Console.Error.WriteLine("  note    " + back);

        // The page opens with no application as well, and sets one up. An application that is named has to be there.
        if (cmd == "ask" && opt.GetValueOrDefault("app") is null && InApplication() == null) return await OpenPage(new Site(root) { From = Directory.GetCurrentDirectory(), Usual = 8699 }, opt);

        var a = new App(root, FindHome(opt.GetValueOrDefault("app")));
        string Arg(int i, string what) => pos.Count > i ? pos[i] : throw new EspalierError($"'{cmd}' needs {what}.");
        switch (cmd)
        {
            case "run":
                if (opt.ContainsKey("until") && !opt.ContainsKey("persist")) throw new EspalierError("--until says when a persistent run ends: espalier run --persist --until 07:00");
                if (opt.ContainsKey("persist") && opt.ContainsKey("dry")) throw new EspalierError("--dry starts nothing, so it does not go with --persist.");
                // Its window opens out of the way when the page starts it, so it says whose it is.
                if (opt.ContainsKey("persist") && OperatingSystem.IsWindows())
                    try { Console.Title = $"Espalier: building {a.Name}"; } catch (IOException) { }
                return await Scheduler.Run(a, int.TryParse(opt.GetValueOrDefault("max"), out var mx) ? mx : 10,
                    opt.TryGetValue("only", out var o) ? o.Split(',').Select(x => x.Trim()).ToHashSet() : null,
                    opt.ContainsKey("dry"), Console.Out, opt.GetValueOrDefault("under"), opt.ContainsKey("watch"), publish: opt.ContainsKey("publish"),
                    keep: opt.ContainsKey("persist") ? new Persistent(a, opt.GetValueOrDefault("until")) : null);

            case "ready":
                return await Scheduler.Run(a, 99, null, true, Console.Out, opt.GetValueOrDefault("under"));

            case "board":
            {
                var notes = new List<string>();
                using (a.Lock()) { Flow.Tidy(a); Console.Write(Board.Write(a, Flow.Ready(a, notes), Array.Empty<Job>(), notes)); }
                return 0;
            }

            case "requests":
            {
                // Every open request in one file, with each item's number, files and lines.
                string? file;
                using (a.Lock()) file = Requests.Write(a, always: true);
                Console.WriteLine(Requests.Summary(Requests.All(a).Where(r => r.Open).ToList()));
                if (file != null) Console.WriteLine($"In full, to give to whoever works on the platform: {file}");
                return 0;
            }

            case "show":
            {
                var p = FindPoint(a, Arg(1, "a point id"));
                Console.WriteLine(string.Join("\n", p.L));
                foreach (var b in p.Briefs()) Console.WriteLine($"\n--- brief by {b.Writer} ---\n{b.Text}");
                Console.WriteLine("\n--- answers ---\n" + T.ReadText(p.AnswersFile));
                return 0;
            }

            case "answer":
                Console.WriteLine(Owner.Answer(a, FindPoint(a, Arg(1, "a point id")), string.Join(" ", pos.Skip(2)), opt.GetValueOrDefault("by")));
                return 0;

            case "reply":
                // --to names the pushback model replied to, or "added" for what the read-back added.
                Console.WriteLine(Owner.Reply(a, FindPoint(a, Arg(1, "a point id")), new[] { (opt.GetValueOrDefault("to") ?? "", string.Join(" ", pos.Skip(2))) }, opt.GetValueOrDefault("by")));
                return 0;

            case "say":
                // Something about the whole application, or about how the questions are going.
                Console.WriteLine(Owner.Say(a, string.Join(" ", pos.Skip(1)), opt.GetValueOrDefault("by")));
                return 0;

            case "oversee":
                Console.WriteLine(Owner.Oversee(a, opt.GetValueOrDefault("by")));
                return 0;

            case "restore":
                Console.WriteLine(Owner.Restore(a, FindPoint(a, Arg(1, "a point id")), opt.GetValueOrDefault("by")));
                return 0;

            case "confirm":
                Console.WriteLine(Owner.Confirm(a, FindPoint(a, Arg(1, "a point id")), opt.GetValueOrDefault("by")));
                return 0;

            case "leave":
                Console.WriteLine(Owner.Leave(a, FindPoint(a, Arg(1, "a point id")), opt.GetValueOrDefault("by")));
                return 0;

            case "request" when pos.Count > 2 && pos[2].Equals("say", StringComparison.OrdinalIgnoreCase):
                // How the maintainer wants a request met, in their words. It goes to repair with the request.
                Console.WriteLine(Owner.Told(a, pos[1], string.Join(" ", pos.Skip(3)), opt.GetValueOrDefault("by")));
                return 0;

            case "flag":
            case "request":
                Console.WriteLine(Owner.Decide(a, cmd == "flag", Arg(1, cmd == "flag" ? "a flag id" : "a request id"),
                    Arg(2, cmd == "flag" ? "confirmed or overturned" : "merged or declined"), opt.GetValueOrDefault("by")));
                return 0;

            case "architecture":
                Console.WriteLine(Architecture.Write(a) is { } page
                    ? $"The architecture for a person, in short and with a diagram of each shape, is written to {page}\nOpen it in a browser."
                    : "There is no architecture yet. It is written before the breakdown, or by: espalier call architect app");
                return 0;

            case "accept":
            {
                // A version, then words, or words alone.
                bool named = pos.Count > 1 && Regex.IsMatch(pos[1], @"^(.+/)?v\d+$");
                Console.WriteLine(Owner.Accept(a, named ? pos[1] : null, string.Join(" ", pos.Skip(named ? 2 : 1)), opt.GetValueOrDefault("by")));
                return 0;
            }

            case "issue" when pos.Count > 2 && Regex.IsMatch(pos[1], @"^[Ii]\d+$"):
                Console.WriteLine(Owner.DecideIssue(a, pos[1], pos[2], string.Join(" ", pos.Skip(3)), opt.GetValueOrDefault("by")));
                return 0;

            case "issue":
                Console.WriteLine(Owner.NewIssue(a, string.Join(" ", pos.Skip(1)), opt.GetValueOrDefault("on"), opt.GetValueOrDefault("by"), opt.GetValueOrDefault("weight")));
                return 0;

            case "stop":
                Console.WriteLine(Owner.Stop(a, opt.GetValueOrDefault("by")));
                return 0;

            case "pause":
                Console.WriteLine(Owner.Pause(a, opt.GetValueOrDefault("until") ?? throw new EspalierError("Say until when: espalier pause --until 07:00. To end the run: espalier stop"), opt.GetValueOrDefault("by")));
                return 0;

            case "resume":
                Console.WriteLine(Owner.Resume(a));
                return 0;

            case "retry":
                Console.WriteLine(Owner.TryAgain(a, opt.GetValueOrDefault("by")));
                return 0;

            case "onward":
                Console.WriteLine(Owner.Onward(a));
                return 0;

            case "choose":
                Console.WriteLine(Owner.Choose(a, Arg(1, "a piece, such as grid/cells"), Arg(2, "a version, such as v2"), opt.GetValueOrDefault("by")));
                return 0;

            case "ask":
                Setup.Remember(a.Home);
                return await OpenPage(new Site(root) { App = a, Usual = Ask.UsualPort(a.Home) }, opt);

            case "stale":
            {
                string what = Arg(1, "a piece, 'pack', or 'pack/<part>'");
                if (a.FindNode(what) is not { } n)
                {
                    // The platform's parts, or one of them: read again at the next run.
                    bool all = what.Equals("pack", StringComparison.OrdinalIgnoreCase);
                    if (!all && !what.StartsWith("pack/", StringComparison.OrdinalIgnoreCase)) throw new EspalierError($"No piece {what}.");
                    using (a.Lock())
                    using (a.PackLock())
                    {
                        var pack = a.Pack();
                        var again = all ? pack.Parts : pack.Parts.Where(p => p.Name.Equals(what["pack/".Length..], StringComparison.OrdinalIgnoreCase)).ToList();
                        if (again.Count == 0)
                            throw new EspalierError(all ? "The platform's parts have not been listed yet. The next run lists them."
                                : $"No part {what}. Parts: {string.Join(", ", pack.Parts.Select(p => p.Name))}");
                        foreach (var p in again) p.ReadAt = "";
                        pack.Save();
                        Console.WriteLine($"{string.Join(", ", again.Select(p => p.Name))}: to be read again at the next run.");
                    }
                    return 0;
                }
                Console.WriteLine(Owner.BuildAgain(a, n, opt.GetValueOrDefault("because"), opt.GetValueOrDefault("by")));
                return 0;
            }

            case "call":
            {
                var job = JobFor(a, Arg(1, "a role"), Arg(2, "a target"), opt);
                // The same call may be running already: from another console, or from the page or a run.
                if (Flow.InHand(a.Calls().Where(Scheduler.RunningElsewhere).ToList(), job) is { } other)
                    throw new AlreadyRunning($"Not started: {job.Role} on {job.Target} is already running, started from another console, a run or the answering page " +
                                             $"({other.Folder}, since {other.Started}). Let it finish, or stop it first.");
                Console.WriteLine($"start   {job}");
                var (callDir, result) = await Scheduler.Start(a, job, CancellationToken.None);
                Console.WriteLine($"done    {result.Seconds:0}s  {Scheduler.Finish(a, job, callDir, result)}\n        {callDir}");
                return 0;
            }

            case "begin":
            case "message":
            {
                // Opens a call for someone else to do: a subagent in a Project's thread, or a person.
                var job = JobFor(a, Arg(1, "a role"), Arg(2, "a target"), opt);
                var (callDir, _) = Scheduler.Open(a, job);
                string dir = callDir.Replace('\\', '/'), sh = a.Rel("espalier.sh").Replace('\\', '/'), bat = a.Rel("espalier.cmd").Replace('\\', '/');
                Console.WriteLine(
                    $"CALL: {dir}\n" +
                    $"1. Read {dir}/role.md. It is your role for this call.\n" +
                    $"2. Read {dir}/task.md. It says what to read, where to work and where to write.\n" +
                    $"3. Do the role's work. Then write your reply, the labeled lines your role lists, to {dir}/reply.md\n" +
                    "4. Run one of these, and report the one line it prints:\n" +
                    $"     Bash:        \"{sh}\" apply --call \"{dir}\"\n" +
                    $"     PowerShell:  & \"{bat}\" apply --call \"{dir}\"");
                return 0;
            }

            case "apply" when opt.ContainsKey("call"):
            {
                // Hands in a call opened with "begin": its reply.md, and the files left under _out/ where it worked.
                var callDir = Path.GetFullPath(opt["call"]);
                var c = T.Read(Path.Combine(callDir, "call.md"));
                if (T.Get(c, "ROLE") is not { Length: > 0 } role) throw new EspalierError($"{callDir} is not a call folder.");
                if (T.Get(c, "RESULT") is { } done && done != "running") throw new EspalierError($"This call was already handed in: {done}");
                var job = new Job(role, T.Get(c, "TARGET") ?? "", T.Get(c, "MODEL") ?? "", T.Get(c, "VARIANT") ?? "");
                var replyFile = Path.Combine(callDir, "reply.md");
                if (!File.Exists(replyFile)) throw new EspalierError($"Write your reply to {replyFile} first.");
                var reply = T.ReadText(replyFile);
                string outDir;
                using (a.Lock()) outDir = Scratch.Out(a, job.Role, job.Target, callDir, T.Get(c, "WORK") ?? "");
                if (job.Role != "repair" && (T.Get(c, "WORK") ?? "").Length > 0 && Directory.Exists(outDir)) reply = Scheduler.TakeOut(outDir, callDir) + reply;
                double took = DateTimeOffset.TryParse(T.Get(c, "STARTED"), out var t0) ? (DateTimeOffset.Now - t0).TotalSeconds : 0;
                Console.WriteLine(Scheduler.Finish(a, job, callDir, new CallResult(0, took, reply, "handed in")));
                Scratch.Clear(a, callDir);
                return 0;
            }

            case "apply":
            {
                var job = JobFor(a, Arg(1, "a role"), Arg(2, "a target"), opt);
                if (opt.TryGetValue("by", out var by)) job = job with { Model = by };
                var file = opt.GetValueOrDefault("reply") ?? throw new EspalierError("'apply' needs --reply <file>.");
                if (!File.Exists(file)) throw new EspalierError($"No reply file {file}.");
                string callDir;
                using (a.Lock()) callDir = a.NewCallDir(job.Role, job.Target, job.Model);
                var reply = T.ReadText(file);
                if (opt.TryGetValue("out", out var outDir) && Directory.Exists(outDir)) reply = Scheduler.TakeOut(outDir, callDir) + reply;
                T.WriteText(Path.Combine(callDir, "reply.md"), reply);
                double secs = double.TryParse(opt.GetValueOrDefault("seconds"), out var s) ? s : 0;
                Console.WriteLine(Scheduler.Finish(a, job, callDir, new CallResult(0, secs, reply, "applied by hand or by a thread")));
                return 0;
            }
        }
        throw new EspalierError($"Unknown command '{cmd}'.\n\n{Usage}");
    }

    /// <summary>The job a hand-run command means, with the model and variant the scheduler would have picked.</summary>
    static Job JobFor(App a, string role, string target, Dictionary<string, string> opt)
    {
        if (!Roles.All.Contains(role)) throw new EspalierError($"Unknown role '{role}'. Roles: {string.Join(", ", Roles.All)}");
        var node = role is "decomposer" or "binder" or "builder" or "comparer" or "examiner" or Looks.Seat or Design.Seat or Review.Seat ? a.FindNode(target) : null;
        if (node != null) target = node.Key;
        if (role is "question-writer" or "pushback" or "answer-writer" or "repair") target = target.ToUpperInvariant();
        // The designer is called on the application, on the assembled tree, or on a question that is for its seat.
        bool asked = role == Design.Seat && Regex.IsMatch(target, @"^P\d{4}$", RegexOptions.IgnoreCase);
        if (asked) target = target.ToUpperInvariant();
        // The stand-in answers a point, decides an issue, says what is done with a piece, or looks over what was decided (app).
        if (role == Flow.StandInName && target != "app")
            target = Regex.IsMatch(target, @"^[PI]\d{4}$", RegexOptions.IgnoreCase) ? target.ToUpperInvariant()
                : (a.FindNode(target) ?? throw new EspalierError($"The stand-in is called on a point, an issue, a piece or app, and there is no {target}.")).Key;
        // The cataloger's target is the pack, or one part of the platform by name.
        var pack = role == "cataloger" ? a.Pack() : null;
        PackPart? part = null;
        if (pack != null)
        {
            if (target.StartsWith("pack/", StringComparison.OrdinalIgnoreCase)) target = target["pack/".Length..];
            if (target.Equals("pack", StringComparison.OrdinalIgnoreCase)) target = "pack";
            else
            {
                part = pack.Find(target) ?? throw new EspalierError(
                    $"No part '{target}' in {pack.PartsFile}. Parts: {string.Join(", ", pack.Parts.Select(p => p.Name).DefaultIfEmpty("none listed yet; the target 'pack' lists them"))}");
                target = part.Target;
            }
        }
        string variant = opt.GetValueOrDefault("variant") ?? "";
        if (variant.Length == 0)
            variant = role switch
            {
                "cataloger" when part != null => part.ReadAt.Length > 0 ? "refresh" : "",
                "cataloger" => pack!.Parts.Count > 0 ? "refresh" : "",
                "builder" when node != null => "v" + (node.Versions().Select(v => Node.VersionNumber(v.Name)).DefaultIfEmpty(0).Max() + 1),
                "decomposer" when node is { State: "stale" } => "revise",
                "outfitter" when a.OutfitStale().Count > 0 => "revise",
                "architect" when a.ArchitectureStale().Count > 0 => "revise",
                "outfitter" when a.Has("outfit.md") && a.Has("survey.md") && !Flow.Outfitted(a) => "survey",
                "framer" when a.Has("frame.md") => "revise",
                "pushback" or "answer-writer" => $"a{FindPoint(a, target).Last?.N ?? 0}",
                "collision" => Flow.CollisionBatch(a).Key,
                Flow.StandInName when target == "app" => StandInWork.Look,
                Flow.StandInName when target.StartsWith('P') && FindPoint(a, target).Last is { ByStandIn: true, Status: "sent back" } sentBack => $"a{sentBack.N}",
                "triage" => Flow.IssueBatch(a.Issues().Where(i => i.State == "found").ToList()),
                Design.Seat when asked => FindPoint(a, target).Last is { ByDesigner: true, Status: "sent back" } objected ? $"a{objected.N}" : Design.Answering,
                Design.Seat => node?.Key == "tree" ? Design.Review : Design.Write,
                Looks.Seat when target == "app" => Design.Choose,
                _ => "",
            };
        string? model = opt.GetValueOrDefault("model") ?? opt.GetValueOrDefault("by");
        model ??= role switch
        {
            "builder" when node != null => Flow.PickBuilder(a, node, Node.VersionNumber(variant), a.Calls())?.Name,
            "pushback" when FindPoint(a, target).Last is { ByMethod: true } => Flow.SettlePusher(a, FindPoint(a, target))?.Name,
            "cataloger" => Flow.PickCataloger(a, part == null ? 0 : pack!.Parts.IndexOf(part))?.Name,
            "overseer" => Flow.Overseer(a)?.Name,
            "outfitter" => Flow.Outfitter(a)?.Name,
            "examiner" => Flow.Examiner(a)?.Name,
            Looks.Seat => (variant == Design.Choose ? Design.Judge(a) : Looks.Holder(a))?.Name,
            Design.Seat when asked => (FindPoint(a, target).Last is { ByDesigner: true } mine ? Design.Gave(a, mine) : Design.Answerer(a))?.Name,
            Design.Seat => (variant == Design.Review ? Design.Looker(a) : Design.Writers(a).FirstOrDefault(m => !Design.HandedIn(a, m.Name)) ?? Design.Holder(a))?.Name,
            "triage" => Flow.Triage(a)?.Name,
            Documents.Role => Documents.Writer(a)?.Name,
            "architect" => Flow.Architect(a)?.Name,
            "follow-up" => Flow.FollowUp(a)?.Name,
            Flow.StandInName => Flow.StandIn(a)?.Name,
            _ => a.SeatModels(role).FirstOrDefault()?.Name,
        };
        return new Job(role, target, model ?? throw new EspalierError($"No model holds the {role} seat in roles.md; name one with --model."), variant);
    }

    static Point FindPoint(App a, string id)
    {
        var p = new Point(a, id.ToUpperInvariant());
        return p.L.Count > 0 ? p : throw new EspalierError($"No point {id} in {a.Name}.");
    }

    /// <summary>The application's folder: the one given, or the nearest folder at or above this one that holds .espalier.</summary>
    static string FindHome(string? given)
    {
        if (!string.IsNullOrWhiteSpace(given)) return Path.GetFullPath(given);
        if (InApplication() is { } home) return home;
        throw new EspalierError("This folder is not inside an application. Go to the application's folder, or add --app <its folder>.\n" +
                               "To set a folder up as an application, run in it: espalier init");
    }

    /// <summary>The application the current folder is in, or the one the environment names. Null where there is none.</summary>
    static string? InApplication()
    {
        if (Environment.GetEnvironmentVariable("ESPALIER_APP") is { Length: > 0 } env) return Path.GetFullPath(env);
        for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, App.StateFolder, "app.md"))) return d.FullName;
        return null;
    }

    /// <summary>
    /// The answering page. While it is open it also runs the roles that deal with an answer, unless told otherwise, so
    /// a read-back appears on the page soon after the answer. The outfitter is one of them: its choices are questions,
    /// and an answer has it write the outfit again.
    /// </summary>
    static async Task<int> OpenPage(Site site, Dictionary<string, string> opt)
    {
        string runs = opt.GetValueOrDefault("run") ?? string.Join(",", Ask.Answers);
        HashSet<string>? roles = runs == "none" ? null : runs == "all" ? new HashSet<string>() : runs.Split(',').Select(x => x.Trim()).ToHashSet();
        return await Ask.Run(site, runs != "none", roles, int.TryParse(opt.GetValueOrDefault("port"), out var port) ? port : 0, !opt.ContainsKey("no-open"), CancellationToken.None,
            door: int.TryParse(opt.GetValueOrDefault("door"), out var door) ? door : 0);
    }

    static string FindRoot(string? given)
    {
        var starts = new[] { given, Environment.GetEnvironmentVariable("ESPALIER_ROOT"), AppContext.BaseDirectory, Directory.GetCurrentDirectory() };
        foreach (var start in starts.Where(s => !string.IsNullOrWhiteSpace(s)))
            for (var d = new DirectoryInfo(start!); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "method", "layout.md"))) return d.FullName;
        throw new EspalierError("Cannot find Espalier's folder (the one holding method/layout.md). Run from inside it, or set ESPALIER_ROOT.");
    }

    static async Task<int> Models(string root, bool tryThem)
    {
        var machine = new Machine(root);
        if (machine.Models.Count == 0) throw new EspalierError($"No models listed in {machine.From}.");
        Console.WriteLine($"From {machine.From}");
        foreach (var m in machine.Models.Values)
            Console.WriteLine($"{m.Name,-18} {m.Via,-7} {m.Id,-52} tools={(m.Tools ? "yes" : "no"),-3} limit={m.Limit}s");
        if (tryThem) await TryModels(root, machine.Models.Values.Where(m => m.Via != "script").ToList());
        return 0;
    }

    /// <summary>Sends each model one line, and says what came of it as each answers.</summary>
    static async Task<Dictionary<string, Computer.Tried>> TryModels(string root, List<Model> models)
    {
        var came = new Dictionary<string, Computer.Tried>(StringComparer.OrdinalIgnoreCase);
        Console.WriteLine($"\nSending one line to each of {models.Count}, through the account its tool is signed in to:");
        await Computer.Try(root, models, CancellationToken.None, (m, x) =>
        {
            lock (came)
            {
                came[m.Name] = x;
                Console.WriteLine($"  {m.Name,-18} {(x.Answered ? "answered" : "NO ANSWER")} in {x.Seconds:0}s: {x.Said}{(x.Answered ? "" : $"\n      see {x.Folder}")}");
            }
        }, n => { lock (came) Console.WriteLine("  " + n); });
        return came;
    }

    /// <summary>What this computer has, in the console, as the page's "This computer" has it.</summary>
    static async Task<int> ThisComputer(string root, bool save, bool tryThem)
    {
        var machine = new Machine(root);
        var look = await Computer.Find(machine);
        foreach (var t in look.Tools)
        {
            Console.WriteLine($"{t.Title,-12} {(!t.Here ? "not found" : $"{(t.Version.Length > 0 ? t.Version + ", " : "")}{t.Exe}")}" +
                              (t.SignedIn switch { true => $"\n{"",-12} signed in with {t.Account}", false => $"\n{"",-12} signed out", _ => "" }));
            foreach (var q in t.Quotas) Console.WriteLine($"{"",-12} {q.Of}, {q.Over}: {q.Left}% left{(q.Left < 100 && q.Back is { } back ? $", whole again {back:yyyy-MM-dd HH:mm}" : "")}");
        }
        var tried = tryThem ? await TryModels(root, Computer.Stand(machine, look).Where(s => s.Callable).Select(s => s.Model).ToList()) : null;
        var stand = Computer.Stand(machine, look, tried);
        Console.WriteLine($"\nThe models in {machine.From}");
        foreach (var s in stand) Console.WriteLine($"  {s.Model.Name,-18} {s.Model.Via,-7} {s.Why}");
        if (Computer.Unlisted(machine, look) is { Count: > 0 } more) Console.WriteLine($"  Local models that are not in it: {string.Join(", ", more)}");
        foreach (string d in Computer.Differs(root)) Console.WriteLine($"  In Espalier's own machine.md: {d}");

        Console.WriteLine($"\nWho holds each seat in a new application{(Computer.Saved ? ", as saved" : ", as suggested")}");
        var seats = new Dictionary<string, string>();
        foreach (var seat in Computer.Seats)
        {
            string could = string.Join(", ", Computer.Suggest(seat, machine, n => stand.Any(s => s.Usable && s.Model.Name == n))), why = Computer.WhyNot(seat, stand);
            string holds = seats[seat.Name] = machine.Seat(seat.Name) ?? could;
            Console.WriteLine($"  {seat.Name,-18} {(holds.Length > 0 ? holds : "nobody can"),-26}{(holds != could && could.Length > 0 ? $" suggested now: {could}." : "")}{(why.Length > 0 ? $" {why}" : "")}");
        }
        Console.WriteLine(save ? "\n" + Computer.Save(root, seats, Array.Empty<string>(), false)
            : $"\nNothing was written. To {(Computer.Saved ? "save it again" : "keep this for this computer")}: espalier computer --save. To choose the seats yourself, use This computer on the page.");
        return 0;
    }
}
