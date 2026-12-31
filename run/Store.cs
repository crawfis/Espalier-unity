using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>One model this machine can call. Read from machine.md.</summary>
record Model(string Name, string Via, string Id, bool Tools, int Limit);

/// <summary>The models on this machine and how each is called: this computer's own file where it has one, and Espalier's machine.md otherwise.</summary>
class Machine
{
    public readonly Dictionary<string, Model> Models = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The file it was read from.</summary>
    public readonly string From;
    public readonly List<string> Lines;

    /// <summary>
    /// A model that only Espalier's own file lists is a model here too. A name that is no model is taken to be a person's, so
    /// one that a seat was given after this computer's file was saved would have its work wait for somebody.
    /// </summary>
    public Machine(string root) : this(Computer.FileOf(root), Computer.Saved ? new Machine(Computer.SharedFile(root), null) : null) { }

    /// <param name="keep">Its models are kept where this file has none of that name.</param>
    public Machine(string file, Machine? keep)
    {
        From = file;
        Lines = T.Read(file);
        foreach (var line in Lines)
        {
            var s = line.Trim();
            if (!s.StartsWith('|')) continue;
            var c = s.Trim('|').Split('|').Select(x => x.Trim().Trim('`')).ToArray();
            if (c.Length < 5 || c[0] == "name" || c[0].Replace("-", "").Replace(":", "").Length == 0) continue;
            Models[c[0]] = new Model(c[0], c[1].ToLowerInvariant(), c[2],
                c[3].StartsWith("y", StringComparison.OrdinalIgnoreCase), int.TryParse(c[4], out var n) ? n : 900);
        }
        if (keep != null) foreach (var m in keep.Models.Values) Models.TryAdd(m.Name, m);
    }

    public string Setting(string label, string fallback) => T.Get(Lines, label) is { Length: > 0 } v ? v : fallback;

    /// <summary>Who holds a seat in a new application, as this computer's file says. Null where it does not.</summary>
    public string? Seat(string name) => T.Get(Lines, name) is { Length: > 0 } v ? v : null;

    public string[] List(string label, string fallback) =>
        Setting(label, fallback).Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();

    /// <summary>How many calls may run at once through one tool, from "PARALLEL: claude 3, codex 2, ollama 1".</summary>
    public int Parallel(string via)
    {
        foreach (var part in List("PARALLEL", "claude 3, codex 2, ollama 1"))
        {
            var w = part.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (w.Length == 2 && w[0].Equals(via, StringComparison.OrdinalIgnoreCase) && int.TryParse(w[1], out var n)) return n;
        }
        return via == "ollama" ? 1 : 2;
    }
}

/// <summary>One node of the spec tree: a folder holding spec.md.</summary>
class Node
{
    public readonly App App;
    public readonly string Key;                 // "tree", "tree/render", "tree/render/layout", ".../alt-2"
    public List<string> L;

    public Node(App app, string key) { App = app; Key = key; L = T.Read(SpecPath); }

    public string Dir => App.Rel(Key);
    public string SpecPath => Path.Combine(Dir, "spec.md");
    public string Piece => Key == "tree" ? App.Name : Key["tree/".Length..];
    public string ParentKey => Key.Contains('/') ? Key[..Key.LastIndexOf('/')] : "";
    public bool IsAlt => Key.Split('/')[^1].StartsWith("alt-", StringComparison.Ordinal);
    public string State => (T.Get(L, "STATE") ?? "draft").ToLowerInvariant();
    public int Plan => T.PlanRows(L);
    public string? Chosen => T.Get(L, "CHOSEN");
    public List<string> UsesPlatform => T.All(L, "USES").Where(u => u.StartsWith("platform ")).ToList();
    List<string> PiecesOn(string label) =>
        T.All(L, label).Where(u => u.StartsWith("piece ")).Select(u => u["piece ".Length..].Split(':')[0].Trim()).ToList();
    /// <summary>The pieces its code calls, or is assembled from.</summary>
    public List<string> CallsPieces => PiecesOn("USES");
    /// <summary>The pieces whose code goes into what this one puts out: it holds copies, which fall behind.</summary>
    public List<string> Gathers => PiecesOn("GATHERS");
    /// <summary>Every piece it is built from, called or gathered.</summary>
    public List<string> UsesPieces { get { var calls = CallsPieces; return calls.Concat(Gathers.Except(calls)).ToList(); } }
    public List<string> RestsOn => T.All(L, "RESTS ON").Select(r => r.Split(':')[0].Trim()).ToList();

    /// <summary>How many versions the spec asks for: the first number on its SETS line.</summary>
    public int Sets
    {
        get
        {
            var m = Regex.Match(T.Get(L, "SETS") ?? "", @"\d+");
            return m.Success ? Math.Clamp(int.Parse(m.Value), 1, 5) : 1;
        }
    }

    public void Set(string label, string value)
    {
        // What a spec was before it went stale is kept, so that it can be left standing if nothing in it has to change.
        if (label == "STATE" && value == "stale" && State != "stale") T.Set(L, "STATE BEFORE", State);
        T.Set(L, label, value);
        Save();
    }
    public void Save() => T.Write(SpecPath, L);

    /// <summary>Every version built for this spec, oldest first.</summary>
    public List<(string Name, List<string> L)> Versions()
    {
        var dir = Path.Combine(Dir, "versions");
        if (!Directory.Exists(dir)) return new();
        return Directory.GetDirectories(dir)
            .Where(d => File.Exists(Path.Combine(d, "version.md")))
            .Select(d => (Name: Path.GetFileName(d), L: T.Read(Path.Combine(d, "version.md"))))
            .OrderBy(v => VersionNumber(v.Name)).ToList();
    }

    /// <summary>Versions built for the spec as it now stands.</summary>
    public List<(string Name, List<string> L)> Live() => Versions().Where(v => T.Get(v.L, "SUPERSEDED") == null).ToList();

    public static int VersionNumber(string name) => int.TryParse(name.TrimStart('v'), out var n) ? n : 0;

    public string VersionFile(string v) => Path.Combine(Dir, "versions", v, "version.md");

    /// <summary>
    /// The folder a version is built in when it is not built in place: beside the piece's src folder, so that its code
    /// refers to other pieces by the same paths. A version of a different spec for the piece is named after that spec.
    /// Once a version is chosen it is put in src, and these folders are removed.
    /// </summary>
    public string CodeDir(string v) => IsAlt
        ? Path.Combine(App.Code, MainFolder, $"{Piece[(Piece.LastIndexOf('/') + 1)..]}-{v}")
        : Path.Combine(App.Code, MainFolder, v);

    string MainFolder => (Key == "tree" ? "_app" : IsAlt ? ParentKey["tree/".Length..] : Piece).Replace('/', Path.DirectorySeparatorChar);

    /// <summary>
    /// The piece's code: the version chosen now, which a build of the piece writes over. A piece that uses this one
    /// refers to it here and never to a numbered version, so it follows what is chosen. Git keeps what was here before.
    /// A different spec for the piece shares its piece's.
    /// </summary>
    public string SrcDir => Path.Combine(App.Code, MainFolder, SrcFolder);
    public const string SrcFolder = "src";
    /// <summary>The line of a spec that says which version's code is in its src folder. Kept by Espalier.</summary>
    public const string InSrc = "IN SRC";
    /// <summary>The line of a spec written again since its src folder was: several versions are built and compared again.</summary>
    public const string CompareAgain = "COMPARE AGAIN";
    /// <summary>The line of a published build's record that names the commit it was kept in.</summary>
    public const string Commit = "COMMIT";
    /// <summary>The line of a version's record that says its code refers to the src folders of the pieces it uses.</summary>
    public const string RefersTo = "REFERS TO";

    /// <summary>
    /// Where a version's code is now: src where it is the version put there, else the folder it was built in, which
    /// may be gone. A record written before the application was moved names a folder elsewhere; the folder is then
    /// looked for where the version would be built now, and where a different spec's version was built before.
    /// </summary>
    public string CodeOf(string v)
    {
        var main = IsAlt ? App.FindNode(ParentKey) ?? this : this;
        if (T.Get(main.L, InSrc) == $"{Piece}/{v}" && Directory.Exists(main.SrcDir)) return main.SrcDir;
        string? said = T.Get(T.Read(VersionFile(v)), "CODE");
        if (said != null && Directory.Exists(said)) return said;
        if (Directory.Exists(CodeDir(v))) return CodeDir(v);
        string before = Path.Combine(App.Code, Piece.Replace('/', Path.DirectorySeparatorChar), v);
        return IsAlt && Directory.Exists(before) ? before : CodeDir(v);
    }
    /// <summary>The line of a version's record where its builder said what a piece that uses it would see differently.</summary>
    public const string CallersSee = "CALLERS SEE";
    /// <summary>
    /// True where a builder said that callers see nothing different, alone or with a word on why. One that goes on to
    /// name an exception has said something: an issue too many is dropped by triage, and one too few is never seen.
    /// </summary>
    public static bool SeesNothing(string said) =>
        Regex.Match(said.Trim(), @"^(?:(?i:NOTHING|NONE)(?=\s*(?:$|[.;:,(\u2013\u2014-]))|(?:NOTHING|NONE)(?=\s))(.*)$", RegexOptions.Singleline) is { Success: true } m
        && !Regex.IsMatch(m.Groups[1].Value, @"\b(?:except|but|apart|other than|unless|however|save for|beyond|though)\b", RegexOptions.IgnoreCase);
    /// <summary>The lines of a published build's record: the version of each piece that was in its src folder.</summary>
    public const string MadeOf = "MADE OF";

    /// <summary>A version whose code refers to the src folders of what it uses, and to no numbered version.</summary>
    public static bool FollowsSrc(List<string> version) => T.Get(version, RefersTo) == "src";

    /// <summary>The line of a version's record that says it was the chosen one when it was set aside.</summary>
    public const string WasChosen = "WAS CHOSEN";

    /// <summary>The line of a version's record that says when the version was built.</summary>
    public const string BuiltAtLabel = "BUILT AT";

    /// <summary>
    /// When a version was built. Its record is written again when the version is set aside, kept, accepted or tried,
    /// so the time of the record's file is not when it was built. A record from before the line was kept has none,
    /// and then the file's time stands in for it, as it always did.
    /// </summary>
    public DateTime BuiltAt(string v)
    {
        string file = VersionFile(v);
        return DateTime.TryParse(T.Get(T.Read(file), BuiltAtLabel), null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)
            ? at.ToUniversalTime() : File.GetLastWriteTimeUtc(file);
    }

    /// <summary>
    /// Writes a version's record without changing when the version counts as built: a record with no such line is
    /// given the time its file had, or this moment where it is new. Every write of a version's record goes through here.
    /// </summary>
    public void WriteVersion(string v, List<string> lines)
    {
        string file = VersionFile(v);
        if (T.Get(lines, BuiltAtLabel) == null) T.Set(lines, BuiltAtLabel, (File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.UtcNow).ToString("o"));
        T.Write(file, lines);
    }

    /// <summary>
    /// The version a new build of this spec starts from: the one in the piece's src folder, where it is a version of
    /// this spec, since a different spec for the piece is a different design. Else the last one that was chosen and
    /// then set aside, or else the last one set aside, whose code is still there. Null where nothing was built
    /// before, or its code is gone.
    /// </summary>
    public (string Name, List<string> L)? Replaced()
    {
        // A folder that holds only what a build wrote, as one that could not all be removed may, holds no code.
        var leave = App.BuildOutput() ?? new List<string>();
        bool HasCode(string dir) => Directory.Exists(dir) && Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
            .Any(f => !Path.GetRelativePath(dir, f).Split(Path.DirectorySeparatorChar).SkipLast(1).Any(d => leave.Contains(d, StringComparer.OrdinalIgnoreCase)));
        var main = IsAlt ? App.FindNode(ParentKey) ?? this : this;
        if (T.Get(main.L, InSrc) is { Length: > 0 } inSrc && inSrc[..inSrc.LastIndexOf('/')] == Piece && HasCode(main.SrcDir)
            && File.Exists(VersionFile(inSrc.Split('/')[^1])))
            return (inSrc.Split('/')[^1], T.Read(VersionFile(inSrc.Split('/')[^1])));
        foreach (var v in Versions().Where(v => T.Get(v.L, "SUPERSEDED") != null)
                     .OrderByDescending(v => T.Get(v.L, WasChosen) != null).ThenByDescending(v => VersionNumber(v.Name)))
            if (HasCode(CodeOf(v.Name)))
                return v;
        return null;
    }

    /// <summary>The spec changed, so what was built from it no longer counts.</summary>
    public void Supersede(string why)
    {
        string? chosen = T.Get(L, "CHOSEN");
        foreach (var v in Live())
        {
            T.Set(v.L, "SUPERSEDED", why);
            // The version that was built on is the one a later build of the piece starts from.
            if (chosen == $"{Piece}/{v.Name}") T.Set(v.L, WasChosen, "yes");
            WriteVersion(v.Name, v.L);
            // A guess made by a version that no longer counts is no longer held.
            foreach (var f in App.Items("flags", "F").Where(f => T.Get(f.L, "BY") == $"{Piece}/{v.Name}" && T.Get(f.L, "STATE") == "held"))
            {
                T.Set(f.L, "STATE", "superseded");
                T.Write(f.File, f.L);
            }
        }
        T.Remove(L, "CHOSEN");
        T.Remove(L, "EVIDENCE");
    }
}

/// <summary>One recorded answer to a point: a block in answers.md.</summary>
class Answer
{
    public List<string> L = new();
    public int N => int.TryParse(Regex.Match(L.FirstOrDefault() ?? "", @"\d+").Value, out var n) ? n : 0;
    public string Get(string label) => T.Get(L, label) ?? "";
    public string Status => Get("STATUS").ToLowerInvariant();
    public string By => Regex.Replace(Get("BY"), @"\s+ON:.*$", "").Trim();
    public bool ByMethod => By.StartsWith("method", StringComparison.OrdinalIgnoreCase);
    /// <summary>Given by the stand-in, a model that answers as the owner would, and not by a person.</summary>
    public bool ByStandIn => By == Flow.StandInName || By.StartsWith(Flow.StandInName + " ", StringComparison.Ordinal);
    /// <summary>Given by a model in the designer seat, to a question about how something looks that no person holds the seat for.</summary>
    public bool ByDesigner => By.StartsWith(Design.Seat + " (", StringComparison.Ordinal);
    /// <summary>Given by a model in the owner's place, the stand-in or the designer: decided for the owner, who may overturn it.</summary>
    public bool InPlace => ByStandIn || ByDesigner;
    /// <summary>Which of the two gave it, as a person reads it.</summary>
    public string Role => ByDesigner ? Design.Seat : Flow.StandInName;
    /// <summary>Given by a person: not the rule taken from the briefs, and not one a model gave in their place.</summary>
    public bool ByPerson => !ByMethod && !InPlace;
    public List<string> Pushbacks => T.All(L, "PUSHBACK");
    /// <summary>
    /// The objections to this answer, and what each is against: the person's own answer, or the
    /// read-back, where it added, left out or made firmer something the person did not say. A line
    /// written before objections said which is taken as against the answer.
    /// </summary>
    public List<(string Model, bool ReadBack)> Objections => Pushbacks.Where(p => Regex.IsMatch(p, @"^\S+ OBJECT\b"))
        .Select(p => (p.Split(' ')[0], Regex.IsMatch(p, @"\|\s*objects to:\s*read-back", RegexOptions.IgnoreCase))).ToList();

    /// <summary>The person has had their say on what was asked about this answer: it carries their replies.</summary>
    public bool Replied => Replies.Count > 0;

    /// <summary>The read-back was written a second time, after a model objected to the first.</summary>
    public bool Reread => Get("REREAD").StartsWith("y", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// An objection to what the person answered sends the answer back to them, once. A question
    /// alone does not: it is shown beside the read-back. Once they have replied, nothing sends it back.
    /// </summary>
    public bool SentBack => !Replied && Objections.Any(o => !o.ReadBack);

    /// <summary>
    /// A model objected to the read-back and not to the answer: that is between the models. The
    /// answer writer writes the read-back again, once, before the person is shown it.
    /// </summary>
    public bool NeedsReread => !Reread && !ByMethod && !SentBack && Objections.Any(o => o.ReadBack);

    /// <summary>The person left the choice to the application ("unsure", "either"): what was proposed stands.</summary>
    public bool Deferred => Get("DEFERS").StartsWith("y", StringComparison.OrdinalIgnoreCase);
    public bool PushedBy(string model) => Pushbacks.Any(p => p.StartsWith(model + " ", StringComparison.Ordinal));

    /// <summary>
    /// What the person replied when something was put to them about an earlier reading of this answer.
    /// The replies are part of the answer. To is what was put to them, or "in their own words"
    /// where they replied to nothing in particular ("unasked" in older state).
    /// </summary>
    public List<(string To, string Text)> Replies => T.All(L, "REPLY").Select(r => r.Split(" | ", 2))
        .Select(x => x.Length == 2 ? (x[0].Trim(), x[1].Trim()) : (Owner.OwnWords, x[0].Trim())).ToList();

    /// <summary>Sets a labeled line, keeping STATUS last.</summary>
    public void Put(string label, string value)
    {
        int i = L.FindIndex(l => l.StartsWith(label + ":", StringComparison.Ordinal));
        if (i >= 0) L[i] = $"{label}: {value}";
        else AddLine(label, value);
    }

    public void AddLine(string label, string value)
    {
        int s = label == "STATUS" ? -1 : L.FindIndex(l => l.StartsWith("STATUS:", StringComparison.Ordinal));
        L.Insert(s >= 0 ? s : L.Count, $"{label}: {value}");
    }
}

/// <summary>Something open that someone must settle: a folder under points/.</summary>
class Point
{
    public readonly App App;
    public readonly string Id;
    public List<string> L;
    public List<string> Preamble = new();
    public List<Answer> Answers = new();

    public Point(App app, string id)
    {
        App = app; Id = id; L = T.Read(File);
        Answer? cur = null;
        foreach (var line in T.Read(AnswersFile))
        {
            if (Regex.IsMatch(line, @"^ANSWER \d+")) { cur = new Answer(); Answers.Add(cur); }
            if (cur != null) cur.L.Add(line); else Preamble.Add(line);
        }
        foreach (var a in Answers)
            while (a.L.Count > 0 && a.L[^1].Trim().Length == 0) a.L.RemoveAt(a.L.Count - 1);
    }

    public string Dir => App.Rel("points/" + Id);
    public string File => Path.Combine(Dir, "point.md");
    public string AnswersFile => Path.Combine(Dir, "answers.md");
    public string State => (T.Get(L, "STATE") ?? "open").ToLowerInvariant();
    public string For => (T.Get(L, "FOR") ?? "owner").Trim();
    public string Route => (T.Get(L, "ROUTE") ?? "").ToLowerInvariant();

    /// <summary>
    /// A detail: its answer does not change what the application is for or what its main parts
    /// are. A detail is not asked. What was proposed is built on, and the owner may overturn it.
    /// </summary>
    public bool Detail => (T.Get(L, "LEVEL") ?? "").Trim().StartsWith("detail", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Decided for the owner and not asked: a detail built on at what was proposed, or a question
    /// the overseer settled. It is listed for the owner, and answering it overturns the decision.
    /// </summary>
    public bool Decided => State == "open" && Route == "decided";

    /// <summary>The question no longer arises, since the owner said something about the whole application. It can be brought back.</summary>
    public bool Dropped => State == "dropped";
    /// <summary>
    /// Set aside when the owner changed course: answered or asked about the application as it was
    /// before, and not something the new frame rests on. It is kept, it is no rule, and it can be brought back.
    /// </summary>
    public bool Aside => Dropped && T.Get(L, "SET ASIDE") != null;

    /// <summary>
    /// The point reads back to the owner what they said about the whole application. Its rule is
    /// in the description and the frame already, so it is not an answer the collision check reads.
    /// </summary>
    public bool ReadsBack => T.Get(L, "READS BACK") != null;
    /// <summary>Reads back to the owner what the overseer did with the questions. It states no rule of the application.</summary>
    public bool Oversaw => ReadsBack && RaisedByRole == "overseer";
    public string About => T.Get(L, "ABOUT") ?? "";
    public string RuleNow => T.Get(L, "RULE NOW") ?? "";
    /// <summary>
    /// What to do, or what could be tried, when the degree this point is about cannot be met. Written
    /// with the point and kept. None is chosen until something measured says the degree is missed.
    /// </summary>
    public List<string> IfNotMet => T.All(L, "IF NOT MET").Select(T.OneLine).Where(x => x.Length > 0).ToList();
    public bool Interrupt => (T.Get(L, "INTERRUPT") ?? "no").StartsWith("y", StringComparison.OrdinalIgnoreCase);
    public Answer? Last => Answers.LastOrDefault();

    /// <summary>
    /// Why a point the stand-in answered is put to the person all the same: a model still objects to its
    /// answer, or the stand-in said it was unsure. Empty when it is not. Its answer is built on meanwhile.
    /// </summary>
    public string PutToOwner => T.Get(L, "PUT TO OWNER") ?? "";

    /// <summary>When the point began to wait for a person. A wait line in roles.md counts from here.</summary>
    public DateTimeOffset? AskedAt => DateTimeOffset.TryParse(T.Get(L, "ASKED") ?? "", out var t) ? t : null;

    /// <summary>The role that raised the point, from "RAISED BY: role on piece".</summary>
    public string RaisedByRole => (T.Get(L, "RAISED BY") ?? "").Trim().Split(' ')[0];

    /// <summary>
    /// What the role that raised the point wrote below its labeled lines: for a point on the
    /// frame, the question and its choices in everyday words.
    /// </summary>
    public List<string> Text()
    {
        var text = L.SkipWhile(l => l.Trim().Length > 0).Where(l => !PointLabel.IsMatch(l)).ToList();
        while (text.Count > 0 && text[0].Trim().Length == 0) text.RemoveAt(0);
        while (text.Count > 0 && text[^1].Trim().Length == 0) text.RemoveAt(text.Count - 1);
        return text;
    }

    static readonly Regex PointLabel = new(@"^(POINT|RAISED BY|ABOUT|FOR|INTERRUPT|PROPOSED|KIND|ROUTE|RULE NOW|COLLISION|TOUCHES|FOUND BY|ALSO|LEVEL|DROPPED|SET ASIDE|DECIDED|REPLACES|READS BACK|ASKED|PUT TO OWNER|LOOKED OVER|STATE):");

    /// <summary>For a question the collision check raised: the points whose answers it arises between.</summary>
    public List<string> Touches => Regex.Matches(T.Get(L, "TOUCHES") ?? "", @"P\d+").Select(m => m.Value).ToList();

    /// <summary>The piece that raised the point, from "RAISED BY: role on piece".</summary>
    public string RaisedOn
    {
        get
        {
            var m = Regex.Match(T.Get(L, "RAISED BY") ?? "", @"\bon\s+(\S+)");
            return m.Success ? m.Groups[1].Value : "";
        }
    }

    public string BriefFile(string writer) => Path.Combine(Dir, $"brief-{writer}.md");

    /// <summary>The briefs written for this point, in the order the question-writer seat lists its models.</summary>
    public List<(string Writer, string Text)> Briefs()
    {
        if (!Directory.Exists(Dir)) return new();
        var seat = App.Seat("question-writer");
        return Directory.GetFiles(Dir, "brief-*.md")
            .Select(f => (Writer: Path.GetFileNameWithoutExtension(f)["brief-".Length..], Text: T.ReadText(f)))
            .OrderBy(b => seat.IndexOf(b.Writer) is var i && i >= 0 ? i : int.MaxValue).ThenBy(b => b.Writer).ToList();
    }

    public void Set(string label, string value) { T.Set(L, label, value); Save(); }
    public void Save() => T.Write(File, L);

    public Answer NewAnswer(string by, string asTyped, string status)
    {
        var a = new Answer();
        a.L.Add($"ANSWER {Answers.Count + 1}");
        a.L.Add($"BY: {by}    ON: {DateTime.Now:yyyy-MM-dd}");
        a.L.Add($"AS TYPED: {T.OneLine(asTyped)}");
        a.L.Add($"STATUS: {status}");
        Answers.Add(a);
        return a;
    }

    static readonly string[] Order =
        { "ANSWER", "BY", "AS TYPED", "FROM", "SURE", "WHY", "REPLY", "BEYOND", "RULE AS READ", "ADDED", "DEFERS", "CONSEQUENCE", "WHY IT CHANGED", "REREAD", "EARLIER PUSHBACK", "PUSHBACK", "CONFIRMED", "STATUS" };

    public void SaveAnswers()
    {
        var lines = new List<string>(Preamble.Where(l => l.Trim().Length > 0));
        foreach (var a in Answers)
        {
            if (lines.Count > 0) lines.Add("");
            // One order for every block, whatever order the roles reported in.
            lines.AddRange(a.L.Select((l, i) => (l, i)).OrderBy(x =>
            {
                int rank = Array.FindIndex(Order, o => x.l.StartsWith(o + (o == "ANSWER" ? " " : ":"), StringComparison.Ordinal));
                return rank < 0 ? Order.Length - 2 : rank;
            }).ThenBy(x => x.i).Select(x => x.l));
        }
        T.Write(AnswersFile, lines);
    }
}

/// <summary>
/// Something found wrong with what was built, or noted by the owner: a file under issues/. Every
/// fault the examiner names becomes one. Triage weighs it, and its state says what is done with it:
/// found (not weighed yet), fix (being fixed now), later (kept, and built on by nothing), asked
/// (serious, and no good fix is known: it waits for the owner), gone, dropped or merged. One that
/// someone who is not an owner wrote down is reported first: it holds nothing up, and no role is
/// given it, until an owner takes it up.
/// </summary>
class Issue
{
    public readonly App App;
    public readonly string Id;
    public List<string> L;

    public Issue(App app, string id) { App = app; Id = id; L = T.Read(File); }

    /// <summary>The line of an issue that holds the weight its owner gave it. Triage keeps to it.</summary>
    public const string OwnerWeighs = "OWNER WEIGHS";
    /// <summary>The line that says which owner took up what someone else reported, and when.</summary>
    public const string TakenUp = "TAKEN UP";
    /// <summary>The owner wrote it down, or took up what someone else reported. A model may not drop what the owner found.</summary>
    public bool ByOwner => (T.Get(L, "FOUND BY") ?? "").StartsWith("owner (", StringComparison.Ordinal) || T.Get(L, TakenUp) != null;
    /// <summary>Someone who is not an owner wrote it down, and no owner has taken it up yet.</summary>
    public bool Reported => State == "reported";
    /// <summary>A model in the designer seat reported it, from the pictures of an assembled version.</summary>
    public bool ByDesigner => (T.Get(L, "FOUND BY") ?? "").StartsWith(Design.Seat + " (", StringComparison.Ordinal);
    /// <summary>A model in the reviewer seat reported it, from reading the code. It breaks no promise, and is weighed by what it costs whoever changes the code next.</summary>
    public bool ByReviewer => (T.Get(L, "FOUND BY") ?? "").StartsWith(Review.Seat + " on ", StringComparison.Ordinal);
    /// <summary>The name of the person who found it, where a person did: Ada in "owner (Ada, 2026-12-24)".</summary>
    public string Finder => Regex.Match(T.Get(L, "FOUND BY") ?? "", @"\(([^,)]+)") is { Success: true } m ? m.Groups[1].Value.Trim() : "";

    /// <summary>The four weights, most serious first. The first two are fixed now. The other two wait.</summary>
    public static readonly string[] Levels = { "blocking", "serious", "minor", "nice to have" };

    public string File => App.Rel($"issues/{Id}.md");
    public string State => (T.Get(L, "STATE") ?? "found").ToLowerInvariant();
    public string About => T.Get(L, "ABOUT") ?? "";
    public string Evidence => (T.Get(L, "EVIDENCE") ?? "").Trim();
    public string SeenOn => (T.Get(L, "SEEN ON") ?? "").Trim();
    public string Weight => (T.Get(L, "WEIGHT") ?? "").Trim().ToLowerInvariant();
    /// <summary>0 for blocking down to 3 for nice to have. 9 for one that has not been weighed.</summary>
    public int Level => Array.IndexOf(Levels, Weight) is >= 0 and var i ? i : 9;
    public bool FixedNow => Level <= 1;
    /// <summary>Its place among the ones kept for later, as triage ordered them.</summary>
    public int Rank => int.TryParse(T.Get(L, "RANK"), out int n) ? n : int.MaxValue;
    /// <summary>How often it has been sent to be fixed.</summary>
    public int Rounds => int.TryParse(T.Get(L, "ROUNDS"), out int n) ? n : 0;
    /// <summary>
    /// The number of the frame's sentence, where the issue is an aim that was missed and not a broken
    /// promise. Such an issue never holds a build back, and what is tried for it is one of the options
    /// kept with the aim.
    /// </summary>
    public string Aim => (T.Get(L, "AIM") ?? "").Trim();
    /// <summary>Still to be dealt with.</summary>
    public bool Open => State is "found" or "fix" or "later" or "asked";

    /// <summary>The pieces whose code or spec must change, by path, as triage or its finder named them.</summary>
    public List<string> On => (T.Get(L, "ON") ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

    /// <summary>The line of an issue that names the request to the platform that has to be met before anything is built for it.</summary>
    public const string WaitsOnLabel = "WAITS ON";
    /// <summary>The request it waits on, such as R0008, or "" where it waits on none.</summary>
    public string WaitsOn => Regex.Match(T.Get(L, WaitsOnLabel) ?? "", @"\bR\d{4}\b", RegexOptions.IgnoreCase).Value.ToUpperInvariant();
    /// <summary>The state of the request it waits on: open, sent, merged or declined; "" where it waits on none, or the request is gone.</summary>
    public string RequestState =>
        WaitsOn.Length > 0 && System.IO.File.Exists(App.Rel($"requests/{WaitsOn}.md")) ? (T.Get(T.Read(App.Rel($"requests/{WaitsOn}.md")), "STATE") ?? "open").Trim().ToLowerInvariant() : "";
    /// <summary>The request it waits on is still open or sent. Nothing is built for it meanwhile, and no run takes it up.</summary>
    public bool Held => RequestState is "open" or "sent";

    public void Set(string label, string value) { T.Set(L, label, value); Save(); }
    public void Save() => T.Write(File, L);
}

/// <summary>
/// One numbered sentence of the frame. A sentence is a promise unless it is marked AIM, a degree
/// to strive for, or LEFT OPEN, a degree nobody has asked for yet.
/// </summary>
record FrameSentence(int Number, string Marks, List<string> Points, string Text)
{
    public bool Aim => Regex.IsMatch(Marks, @"\bAIM\b");
    public bool LeftOpen => Marks.Contains("LEFT OPEN");
    /// <summary>The owner stated or answered it. Otherwise a role put it in and nobody was asked.</summary>
    public bool Owners => Regex.IsMatch(Marks, @"\b(STATED|ANSWERED)\b");
}

/// <summary>One role call that has run: a folder under calls/.</summary>
record CallRecord(string Role, string Target, string Model, string Variant, string Result)
{
    public string Key => $"{Role}|{Target}|{Model}|{Variant}";
    /// <summary>When the call started, as written in its call.md.</summary>
    public string Started { get; init; } = "";
    /// <summary>How long it took, once it has finished.</summary>
    public int Seconds { get; init; }
    /// <summary>The record's note. For a call a tool was launched for, it names the process that launched it.</summary>
    public string Note { get; init; } = "";
    /// <summary>The name of the call's folder under calls/.</summary>
    public string Folder { get; init; } = "";
    /// <summary>What kept the call from writing its files, in the words of the tool or of a rule on this machine. Empty where nothing did.</summary>
    public string Refused { get; init; } = "";
    /// <summary>It was made before tries began to be counted again, so it is not counted as one.</summary>
    public bool Before { get; init; }
}

/// <summary>
/// One application. It lives in its own folder (Home): its state is under .espalier/ there, and
/// its code is beside that. Espalier's folder (Root) holds the method and the program, and no
/// run ever writes to it. The pack, which describes the platform, is wherever app.md says.
/// </summary>
class App
{
    public const string StateFolder = ".espalier";
    public readonly string Root, Home, Name, Dir, PackDir, Platform, Code;

    /// <summary>
    /// The folders a build writes inside a version's folder, as the pack's BUILD OUTPUT line names them. They are
    /// left out when a version's code is copied: NONE where a build writes nothing there. Null where the pack does not
    /// say, and then no copy is made, since what a build leaves can be far larger than the code.
    /// </summary>
    public List<string>? BuildOutput()
    {
        string said = (T.Get(T.Read(Path.Combine(PackDir, "pack.md")), "BUILD OUTPUT") ?? "").Trim();
        if (said.Length == 0 || said.StartsWith('<')) return null;
        if (said.TrimEnd('.').Equals("NONE", StringComparison.OrdinalIgnoreCase)) return new();
        return said.Split(',', ';').Select(x => x.Trim().Trim('`', '/', '\\')).Where(x => x.Length > 0).ToList();
    }

    /// <summary>Runs git in a folder of the application's. Its output, or null when git is missing or says no.</summary>
    public string? GitIn(string folder, params string[] args) => Git(Machine, folder, args);

    /// <summary>The same where there is no application yet.</summary>
    public static string? Git(Machine machine, string folder, params string[] args) => Git(machine, folder, TimeSpan.FromMinutes(2), args);

    /// <param name="limit">How long it may take. One that is cut off can leave the repository locked, so what writes many files is given long.</param>
    public static string? Git(Machine machine, string folder, TimeSpan limit, params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(machine.Setting("GIT", "git").Trim('`', '"'))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var x in new[] { "-c", "core.quotepath=off", "-C", folder }.Concat(args)) psi.ArgumentList.Add(x);
            using var p = Process.Start(psi);
            if (p == null) return null;
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(limit)) { try { p.Kill(true); } catch (InvalidOperationException) { } return null; }
            return p.ExitCode == 0 && stdout.Wait(5000) && stderr.Wait(5000) ? stdout.Result : null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
    public Machine Machine { get; private set; }
    /// <summary>The lines of roles.md, as they were when it was last read.</summary>
    public List<string> Seats { get; private set; }
    DateTime _seatsAt;

    public App(string root, string home)
    {
        Root = root;
        Home = Path.GetFullPath(home);
        Dir = Path.Combine(Home, StateFolder);
        if (!File.Exists(Path.Combine(Dir, "app.md")))
            throw new EspalierError($"{Home} is not set up as an application: {Path.Combine(Dir, "app.md")} is missing.\n" +
                                   "Run this in the application's folder: espalier init");
        var app = T.Read(Path.Combine(Dir, "app.md"));
        Name = T.Get(app, "APP") is { Length: > 0 } n ? n : Path.GetFileName(Home);
        // PACK and CODE are folders. A path that is not absolute starts at the application's folder.
        PackDir = T.Get(app, "PACK") is { Length: > 0 } pack ? Path.GetFullPath(Path.Combine(Home, pack)) : Path.Combine(Dir, "no-pack");
        var packLines = T.Read(Path.Combine(PackDir, "pack.md"));
        Platform = (T.Get(packLines, "PLATFORM") ?? "").Trim();
        Repositories = (T.Get(packLines, "REPOSITORIES") ?? "").Split(',', ';').Select(x => x.Trim().Trim('`', '/', '\\')).Where(x => x.Length > 0 && !x.StartsWith('<')).ToList();
        Code = Path.GetFullPath(Path.Combine(Home, T.Get(app, "CODE") is { Length: > 0 } code ? code : "code"));
        Machine = new Machine(root);
        _seatsAt = File.GetLastWriteTimeUtc(Path.Combine(Dir, "roles.md"));
        Seats = T.Read(Path.Combine(Dir, "roles.md"));
    }

    /// <summary>
    /// Reads roles.md again where it was saved since it was last read, so that a change to who holds a role, or to the
    /// ask or the wait line, holds from the next look of a run that is going. True when it was read again. A file that is
    /// empty or missing is one being saved in this moment, and is left for the next look.
    /// </summary>
    /// <param name="always">It was just written here. Two writes close together can bear the same time.</param>
    public bool RereadSeats(bool always = false)
    {
        string file = Path.Combine(Dir, "roles.md");
        var at = File.GetLastWriteTimeUtc(file);
        if (at == _seatsAt && !always) return false;
        var lines = T.Read(file);
        if (lines.All(l => l.Trim().Length == 0)) return false;
        _seatsAt = at;
        // A seat may have been given to a model that was added to the machine file since. One that is gone from it may still be running here.
        Machine = new Machine(Computer.FileOf(Root), new Machine(Computer.SharedFile(Root), Machine));
        Seats = lines;
        return true;
    }

    /// <summary>
    /// A path inside the application's state. An id or a name that a form, a reply or a file gave may be part of it. A
    /// part that would climb out of the state, or start somewhere else, is read as a name that is not there, so that
    /// nothing outside the state is reached through here.
    /// </summary>
    public string Rel(string rel)
    {
        if (Path.IsPathRooted(rel)) rel = rel.Replace(':', '_').TrimStart('/', '\\');
        if (rel.Contains("..")) rel = string.Join('/', rel.Split('/', '\\').Select(p => p.Trim() == ".." ? "__" : p));
        return Path.Combine(Dir, rel.Replace('/', Path.DirectorySeparatorChar));
    }
    public bool Has(string rel) => File.Exists(Rel(rel)) && new FileInfo(Rel(rel)).Length > 0;

    /// <summary>
    /// Why the frame is to be written again: one line for each point raised on it whose rule has
    /// changed since the frame was written. Empty when the frame is up to date.
    /// </summary>
    public List<string> FrameStale() => T.Read(Rel("frame-stale.md")).Where(l => l.Trim().Length > 0).ToList();

    /// <summary>The points the outfit rests on whose rule has changed since it was written.</summary>
    public List<string> OutfitStale() => T.Read(Rel("outfit-stale.md")).Where(l => l.Trim().Length > 0).ToList();
    /// <summary>The points whose rule changed since the architecture was written: it states the old rule, so it is written again.</summary>
    public List<string> ArchitectureStale() => T.Read(Rel("architecture-stale.md")).Where(l => l.Trim().Length > 0).ToList();

    // ---------- seats ----------

    public List<string> Seat(string seat) =>
        (T.Get(Seats, seat) ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

    public List<Model> SeatModels(string seat) =>
        Seat(seat).Where(Machine.Models.ContainsKey).Select(h => Machine.Models[h]).ToList();

    /// <summary>The people in a seat. A holder that is not a model in machine.md is a person.</summary>
    public List<string> SeatPeople(string seat) => Seat(seat).Where(h => !Machine.Models.ContainsKey(h)).ToList();

    /// <summary>The people who answer points sent to a seat. A seat that is not listed falls to the owner.</summary>
    public List<string> PeopleFor(string seat) => Seat(seat).Count > 0 ? SeatPeople(seat) : SeatPeople("owner");

    /// <summary>True when only models hold the seat, so its points are settled without waiting on a person.</summary>
    public bool ModelsOnly(string seat) => Seat(seat).Count > 0 && SeatPeople(seat).Count == 0;

    public bool Hold(string role) => Seat("hold").Contains(role, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// What still reaches a person, from the ask line of roles.md: nothing, only what is critical, or every point
    /// of shape. A detail never does: the stand-in answers it. With no line, or a word Espalier does not know,
    /// every point of shape reaches the person, as before there was a line.
    /// </summary>
    public string Asks => (T.Get(Seats, "ask") ?? "").Trim().ToLowerInvariant() is ("nothing" or "critical" or "shape") and var s ? s : "shape";

    /// <summary>
    /// How long a point waits for a person before the stand-in answers it, from the wait line of roles.md, such as
    /// "wait: 2h" or "wait: 90m". Null where there is no such line: a point waits as long as it takes.
    /// </summary>
    public TimeSpan? Wait
    {
        get
        {
            var m = Regex.Match(T.Get(Seats, "wait") ?? "", @"^\s*(\d+(?:\.\d+)?)\s*(h|hours?|m|mins?|minutes?)\s*$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            double n = double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            return m.Groups[2].Value.StartsWith("h", StringComparison.OrdinalIgnoreCase) ? TimeSpan.FromHours(n) : TimeSpan.FromMinutes(n);
        }
    }

    /// <summary>
    /// The other applications whose owner's answers the stand-in is shown, from the RECORD lines of owner.md. A line
    /// names an application's folder, or its state folder; words after two spaces are a note. A folder that is not
    /// there is left out. Relative folders are taken from this application's folder.
    /// </summary>
    public List<string> RecordFolders() => T.All(T.Read(Rel("owner.md")), "RECORD")
        .Select(v => Regex.Split(v.Trim(), @"\s{2,}")[0].Trim()).Where(v => v.Length > 0)
        .Select(v => Path.GetFullPath(Path.Combine(Home, v)))
        .Select(f => Directory.Exists(Path.Combine(f, StateFolder, "points")) ? Path.Combine(f, StateFolder, "points") : Path.Combine(f, "points"))
        .Where(Directory.Exists).Distinct().ToList();
    public int SmallPlan => int.TryParse(T.Get(Seats, "small plan"), out var n) ? n : 5;

    // ---------- the tree ----------

    public List<Node> Nodes()
    {
        var nodes = new List<Node>();
        void Walk(string dir, string key)
        {
            if (File.Exists(Path.Combine(dir, "spec.md"))) nodes.Add(new Node(this, key));
            foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x))
            {
                var name = Path.GetFileName(d);
                if (name == "versions") continue;
                Walk(d, key + "/" + name);
            }
        }
        if (Directory.Exists(Rel("tree"))) Walk(Rel("tree"), "tree");
        return nodes;
    }

    public Node? FindNode(string target)
    {
        var key = target == "tree" || target.StartsWith("tree/") ? target : "tree/" + target;
        return File.Exists(Path.Combine(Rel(key), "spec.md")) ? new Node(this, key) : null;
    }

    /// <summary>
    /// The spec a point was raised on: the piece its role was working on, or the application's own
    /// spec for a point raised on the whole, as the examiner's are. Null for a point raised on the
    /// frame, the outfit or the architecture, each of which is written again itself, and for one
    /// raised while the platform was read.
    /// </summary>
    public Node? RaisedOnNode(Point p)
    {
        if (p.RaisedByRole is "" or "framer" or "collision" or "overseer" or "outfitter" or "architect" or "cataloger" or "surveyor") return null;
        string on = p.RaisedOn.Trim('`', '.', ',');
        if (on.Length == 0) return null;
        return on == Name || on is "app" or "tree" ? FindNode("tree") : FindNode(on);
    }

    /// <summary>
    /// The spec that has to take a point in, though none of its RESTS ON lines names it: the spec the
    /// point was raised on, where the role that raised it works on what is already specified. A
    /// builder, a binder, a comparer and the examiner do. The decomposer does not: it writes the
    /// specs, and names the points it raises in the ones that depend on them.
    /// </summary>
    public Node? TakenInBy(Point p) => p.RaisedByRole is "builder" or "binder" or "comparer" or "examiner" ? RaisedOnNode(p) : null;

    /// <summary>
    /// The points a spec rests on: the ones its RESTS ON lines name, and the ones raised on it since
    /// it was written, by a builder, a binder, a comparer or the examiner.
    /// </summary>
    public List<string> RestsOn(Node n) =>
        n.RestsOn.Concat(Points().Where(p => !p.Dropped && TakenInBy(p)?.Key == n.Key).Select(p => p.Id)).Distinct().ToList();

    // ---------- points, requests, flags ----------

    public List<Point> Points() =>
        Ids("points", "P").Where(id => File.Exists(Path.Combine(Rel("points/" + id), "point.md")))
            .Select(id => new Point(this, id)).ToList();

    public List<Issue> Issues() =>
        Ids("issues", "I").Select(id => new Issue(this, id)).Where(i => i.L.Any(l => l.Trim().Length > 0)).ToList();

    static readonly Regex Sentence = new(@"^\s*(\d+)\.\s+((?:AIM|LEFT OPEN|STATED|ANSWERED|PROPOSED)(?:\s*,\s*(?:AIM|LEFT OPEN|STATED|ANSWERED|PROPOSED))*)\s*(?:\(([^)]*)\))?\s*:\s*(.*)$");

    /// <summary>
    /// The numbered sentences of the frame, each with how it is marked, the points it rests on and its
    /// words. Espalier reads them only to find what an aim says, who set it and which points hold the
    /// options kept for it.
    /// </summary>
    public List<FrameSentence> FrameSentences()
    {
        var found = new List<FrameSentence>();
        var lines = T.Read(Rel("frame.md"));
        for (int i = 0; i < lines.Count; i++)
        {
            var m = Sentence.Match(lines[i]);
            if (!m.Success) continue;
            string text = m.Groups[4].Value.Trim();
            // Its words run on until a blank line, a heading, a line under it such as its consequence, or the next sentence.
            for (int k = i + 1; k < lines.Count && lines[k].Trim() is { Length: > 0 } next && !next.StartsWith("#") && !next.StartsWith("- ") && !Sentence.IsMatch(lines[k]); k++)
                text += " " + next;
            found.Add(new FrameSentence(int.Parse(m.Groups[1].Value), m.Groups[2].Value,
                Regex.Matches(m.Groups[3].Value, @"\bP\d{4}\b").Select(x => x.Value).Distinct().ToList(), text));
        }
        return found;
    }

    /// <summary>What to do when this sentence's aim or limit cannot be met: the options kept on the points it rests on, in order.</summary>
    public List<string> OptionsFor(FrameSentence s) =>
        s.Points.Select(id => new Point(this, id)).Where(p => !p.Dropped).SelectMany(p => p.IfNotMet).Distinct().ToList();

    /// <summary>Writes a new issue, not weighed yet.</summary>
    public Issue NewIssue(string about, string foundBy, string named, IEnumerable<string> on, string seenOn, string evidence, string state = "found", string because = "")
    {
        var issue = new Issue(this, NewId("I"));
        issue.L = new List<string> { $"ISSUE: {issue.Id}", $"ABOUT: {T.OneLine(about)}", $"FOUND BY: {foundBy}" };
        if (named.Length > 0) issue.L.Add($"NAMED: {T.OneLine(named)}");
        if (on.ToList() is { Count: > 0 } pieces) issue.L.Add($"ON: {string.Join(", ", pieces)}");
        if (seenOn.Length > 0) issue.L.Add($"SEEN ON: {seenOn}");
        if (evidence.Length > 0) issue.L.Add($"EVIDENCE: {evidence}");
        issue.L.Add($"STATE: {state}");
        if (because.Length > 0) issue.L.Add($"BECAUSE: {T.OneLine(because)}");
        issue.Save();
        return issue;
    }

    public List<(string Id, string File, List<string> L)> Items(string folder, string letter) =>
        Ids(folder, letter).Select(id => (id, Rel($"{folder}/{id}.md"))).Where(x => File.Exists(x.Item2))
            .Select(x => (x.id, x.Item2, T.Read(x.Item2))).ToList();

    List<string> Ids(string folder, string letter)
    {
        var dir = Rel(folder);
        if (!Directory.Exists(dir)) return new();
        return Directory.GetFileSystemEntries(dir).Select(Path.GetFileNameWithoutExtension)
            .Where(n => n != null && Regex.IsMatch(n, $"^{letter}\\d+$")).Select(n => n!).Distinct().OrderBy(n => n).ToList();
    }

    /// <summary>Takes the next free id of a kind (P, F, R, E, I) and holds it by creating its place.</summary>
    public string NewId(string letter)
    {
        var folder = letter switch { "P" => "points", "F" => "flags", "R" => "requests", "I" => "issues", _ => "evidence" };
        var dir = Rel(folder);
        Directory.CreateDirectory(dir);
        int next = Ids(folder, letter).Select(i => int.Parse(i[1..])).DefaultIfEmpty(0).Max() + 1;
        var id = $"{letter}{next:0000}";
        if (letter is "P" or "E") Directory.CreateDirectory(Path.Combine(dir, id));
        else File.WriteAllText(Path.Combine(dir, id + ".md"), "");
        return id;
    }

    /// <summary>Every point's current rule, as the roles are shown it.</summary>
    public string RulesText(IEnumerable<string>? only = null)
    {
        var lines = new List<string>();
        foreach (var p in Points())
        {
            if (only != null && !only.Contains(p.Id)) continue;
            // A dropped point is named only where the points are listed one by one, so that it is not raised again.
            if (p.Dropped) { if (only != null) lines.Add($"{p.Id} (dropped: {T.Get(p.L, "DROPPED")}): {p.About}"); continue; }
            // What the overseer did with the questions is read back to the owner, and is not a rule to build on.
            if (p.Oversaw) continue;
            if (p.RuleNow.Length == 0) { lines.Add($"{p.Id} (open, no rule yet): {p.About}"); continue; }
            var standing = p.State == "answered" ? "answered" : p.Decided ? "decided for the owner, who may overturn it"
                : p.Last is { ByMethod: false } ? "answered, being read back" : "open; built on this until it is answered";
            lines.Add($"{p.Id} ({standing}): {p.About}");
            lines.Add($"    RULE: {p.RuleNow}");
        }
        return lines.Count == 0 ? "No points have been raised yet.\n" : string.Join("\n", lines) + "\n";
    }

    // ---------- the record of calls ----------

    public List<CallRecord> Calls()
    {
        var dir = Rel("calls");
        if (!Directory.Exists(dir)) return new();
        var since = Tries.Since(this);
        return Directory.GetDirectories(dir).OrderBy(d => d)
            .Select(d => (Folder: Path.GetFileName(d), L: T.Read(Path.Combine(d, "call.md")))).Where(x => x.L.Count > 0)
            .Select(x => new CallRecord(T.Get(x.L, "ROLE") ?? "", T.Get(x.L, "TARGET") ?? "", T.Get(x.L, "MODEL") ?? "",
                T.Get(x.L, "VARIANT") ?? "", T.Get(x.L, "RESULT") ?? "")
                {
                    Started = T.Get(x.L, "STARTED") ?? "", Seconds = int.TryParse(T.Get(x.L, "SECONDS"), out var s) ? s : 0,
                    Note = T.Get(x.L, "NOTE") ?? "", Folder = x.Folder, Refused = T.Get(x.L, "REFUSED") ?? "",
                    Before = since is { } from && Tries.Number(x.Folder) <= from.Call && DateTimeOffset.TryParse(T.Get(x.L, "STARTED"), out var began) && began <= from.At,
                }).ToList();
    }

    /// <summary>
    /// What each spec offered each time a call wrote it, from the record of calls: the call's place in
    /// the order the replies were taken, its role and target, and the OFFERS line of every spec in its
    /// reply. Only the calls that write specs, and whose reply was taken, are listed. Calls run side by
    /// side, so the order they finished in is not the order of their folders' numbers.
    /// </summary>
    public List<(int Call, string Role, string Target, Dictionary<string, string> Offers)> SpecWrites()
    {
        var found = new List<(DateTimeOffset When, int Number, string Role, string Target, Dictionary<string, string> Offers)>();
        var dir = Rel("calls");
        if (!Directory.Exists(dir)) return new();
        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x))
        {
            var call = T.Read(Path.Combine(d, "call.md"));
            string role = T.Get(call, "ROLE") ?? "";
            if (role is not ("decomposer" or "binder") || !(T.Get(call, "RESULT") ?? "").StartsWith("ok")) continue;
            if (!int.TryParse(Path.GetFileName(d).Split('-')[0], out int number)) continue;
            var offers = new Dictionary<string, string>();
            foreach (var f in T.SplitReply(T.Clean(T.ReadText(Path.Combine(d, "reply.md")))).Files)
            {
                string path = f.Path.StartsWith("./") ? f.Path[2..] : f.Path;
                path = path.TrimStart('/');
                foreach (var prefix in new[] { StateFolder + "/", "_out/" })
                    if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) path = path[prefix.Length..];
                if (path.StartsWith("tree") && path.EndsWith("/spec.md"))
                    offers[path[..^"/spec.md".Length]] = T.Get(f.Content.Replace("\r", "").Split('\n'), "OFFERS") ?? "";
            }
            DateTimeOffset when = DateTimeOffset.TryParse(T.Get(call, "WRITTEN"), out var w) ? w : DateTimeOffset.MinValue;
            found.Add((when, number, role, T.Get(call, "TARGET") ?? "", offers));
        }
        return found.OrderBy(f => f.When).ThenBy(f => f.Number).Select((f, i) => (i + 1, f.Role, f.Target, f.Offers)).ToList();
    }

    public string NewCallDir(string role, string target, string model)
    {
        var dir = Rel("calls");
        Directory.CreateDirectory(dir);
        for (int n = Directory.GetDirectories(dir).Length + 1; ; n++)
        {
            var d = Path.Combine(dir, $"{n:0000}-{role}-{T.Slug(target)}-{T.Slug(model)}");
            if (Directory.GetDirectories(dir, $"{n:0000}-*").Length > 0) continue;
            Directory.CreateDirectory(d);
            return d;
        }
    }

    public void Ledger(string who, string by, string inputs, string outputs, double seconds, string result) =>
        T.Append(Rel("ledger.md"), $"{T.Now()} | {who} | {by} | {inputs} | {outputs} | {seconds:0} | {T.OneLine(result)}");

    /// <summary>One writer at a time. The scheduler, and each thread of a Project, takes this before it changes state.</summary>
    public IDisposable Lock() => LockFile(Rel(".lock"));

    /// <summary>
    /// One scheduler at a time in an application. Two would each start the same calls. Held for
    /// as long as a run, or the answering page's own run, is going.
    /// </summary>
    public IDisposable Running()
    {
        try { return new FileStream(Rel(".running"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new EspalierError("A run is already going in this application: another 'espalier run', or the answering page, which runs the answer roles itself.\n" +
                                   "Stop that one first. With the page open, press Start building at the top of it in place of this command.");
        }
    }

    /// <summary>
    /// One writer of the pack at a time. Several applications share a pack, so this is a lock of
    /// its own. It is always taken after the application's lock and held only for the write.
    /// </summary>
    public IDisposable PackLock() => LockFile(Path.Combine(PackDir, ".lock"));

    /// <summary>
    /// The file is deleted as its holder lets go of it, and Windows says of a file that is just being deleted that access
    /// is denied, not that it is in use. Both are waited for.
    /// </summary>
    internal static IDisposable LockFile(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        for (int i = 0; ; i++)
        {
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
            catch (Exception e) when (i < 600 && e is IOException or UnauthorizedAccessException) { Thread.Sleep(100); }
        }
    }

    // ---------- the pack, and where the platform stands ----------

    public Pack Pack() => new(PackDir);

    /// <summary>
    /// The repositories that make up the platform, where it is more than one: folders inside the platform's folder,
    /// as the pack's REPOSITORIES line names them. Empty where the platform's folder is the one repository. A file of
    /// the platform is then named from the platform's folder all the same, so its path begins with its repository.
    /// </summary>
    public readonly List<string> Repositories;

    /// <summary>The folders a role is let into to read the platform: each repository, or the platform's own folder.</summary>
    public List<string> PlatformFolders() => Repositories.Count == 0 ? new() { Platform }
        : Repositories.Select(r => Path.Combine(Platform, r)).Where(Directory.Exists).ToList();

    /// <summary>The repository a path of the platform is in, or the first one. Null where the platform is one repository.</summary>
    public string? RepositoryOf(string path)
    {
        if (Repositories.Count == 0) return null;
        string first = path.Replace('\\', '/').TrimStart('/').Split('/')[0];
        return Repositories.FirstOrDefault(r => r.Equals(first, StringComparison.OrdinalIgnoreCase)) ?? Repositories[0];
    }

    /// <summary>Joins the commits of the repositories into what stands for the platform's commit, in the order they are named.</summary>
    const char CommitsJoinedBy = '+';

    /// <summary>The self-check puts its own answers here in place of git.</summary>
    public static Func<string, string>? CommitOf;
    public static Func<string, string, string, List<string>?>? ChangedFiles;
    public static Func<string, List<string>?>? TrackedFiles;

    string? _at;
    DateTime _atRead;
    readonly Dictionary<string, List<string>?> _changed = new();

    /// <summary>
    /// The commit the platform's folder is at, from git. Empty when the platform is not under git
    /// or git cannot be run: the catalog is then made once and never brought up to date by itself.
    /// Work that is not committed is not seen.
    /// </summary>
    public string PlatformAt()
    {
        if (CommitOf != null) return CommitOf(Platform);
        if (_at != null && (DateTime.UtcNow - _atRead).TotalSeconds < 5) return _at;
        if (!Directory.Exists(Platform)) _at = "";
        else if (Repositories.Count == 0) _at = (Git("rev-parse", "--short=12", "HEAD") ?? "").Trim();
        else
        {
            // One that git cannot answer for leaves the whole unknown: a part of it could change without being seen.
            var each = Repositories.Select(r => (GitIn(Path.Combine(Platform, r), "rev-parse", "--short=12", "HEAD") ?? "").Trim()).ToList();
            _at = each.All(c => c.Length > 0) ? string.Join(CommitsJoinedBy, each) : "";
        }
        _atRead = DateTime.UtcNow;
        return _at;
    }

    /// <summary>The platform's files that differ between two commits, relative to its folder. Null when that cannot be worked out.</summary>
    public List<string>? Changed(string from, string to)
    {
        if (from == to) return new();
        if (ChangedFiles != null) return ChangedFiles(Platform, from, to);
        string key = from + ".." + to;
        if (_changed.TryGetValue(key, out var known)) return known;
        static List<string>? Names(string? text) => text?.Split('\n').Select(x => x.Trim().Trim('"')).Where(x => x.Length > 0).ToList();
        List<string>? files;
        if (Repositories.Count == 0) files = Names(Git("diff", "--name-only", "--relative", from, to));
        else
        {
            // Each repository is asked about its own two commits, and its files are named from the platform's folder.
            string[] was = from.Split(CommitsJoinedBy), now = to.Split(CommitsJoinedBy);
            files = was.Length == Repositories.Count && now.Length == Repositories.Count ? new() : null;
            for (int i = 0; files != null && i < Repositories.Count; i++)
            {
                if (was[i] == now[i]) continue;
                var inOne = Names(GitIn(Path.Combine(Platform, Repositories[i]), "diff", "--name-only", "--relative", was[i], now[i]));
                if (inOne == null) files = null; else files.AddRange(inOne.Select(f => Repositories[i] + "/" + f));
            }
        }
        _changed[key] = files;
        return files;
    }

    /// <summary>Every file of the platform that git tracks, relative to its folder. Null when that cannot be worked out.</summary>
    public List<string>? Tracked()
    {
        if (TrackedFiles != null) return TrackedFiles(Platform);
        static List<string>? Names(string? text) => text?.Split('\n').Select(x => x.Trim().Trim('"')).Where(x => x.Length > 0).ToList();
        if (Repositories.Count == 0) return Names(Git("ls-files"));
        var all = new List<string>();
        foreach (string r in Repositories)
        {
            if (Names(GitIn(Path.Combine(Platform, r), "ls-files")) is not { } inOne) return null;
            all.AddRange(inOne.Select(f => r + "/" + f));
        }
        return all;
    }

    /// <summary>Asks git about the platform, and changes nothing there. Null when git is missing or says no.</summary>
    string? Git(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo(Machine.Setting("GIT", "git").Trim('`', '"'))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var x in new[] { "--no-optional-locks", "-c", "core.quotepath=off", "-C", Platform }.Concat(args)) psi.ArgumentList.Add(x);
            using var p = Process.Start(psi);
            if (p == null) return null;
            var stdout = p.StandardOutput.ReadToEndAsync();
            var stderr = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(20000)) { try { p.Kill(true); } catch (InvalidOperationException) { } return null; }
            return p.ExitCode == 0 && stdout.Wait(5000) && stderr.Wait(5000) ? stdout.Result : null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }
}

class EspalierError(string message) : Exception(message);

/// <summary>The call asked for is one another process already has running. Nothing was started.</summary>
class AlreadyRunning(string message) : EspalierError(message);

/// <summary>A call that broke off after it was put on record as running. Its record already says so.</summary>
class CallBroke(string message) : EspalierError(message);
