using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>One part of the platform, as parts.md lists it: a block of labeled lines that starts with PART.</summary>
class PackPart
{
    public List<string> L = new();
    public string Name => (T.Get(L, "PART") ?? "").Trim();
    public string For => (T.Get(L, "FOR") ?? "").Trim();
    public List<string> Files => Pack.Paths(T.Get(L, "FILES"));

    /// <summary>
    /// "library": an application calls its members, so each one is opened and listed. "examples":
    /// samples and demos, which an application reads and cannot call, so each is listed once for
    /// what it shows. A part with no KIND line is a library.
    /// </summary>
    public string Kind => (T.Get(L, "KIND") ?? "").Trim().StartsWith("ex", StringComparison.OrdinalIgnoreCase) ? "examples" : "library";
    public bool Examples => Kind == "examples";
    public string Target => "pack/" + Name;

    /// <summary>The platform commit this part was last read at. Empty when it has not been read.</summary>
    public string ReadAt
    {
        get => (T.Get(L, "READ AT") ?? "").Trim();
        set { T.Remove(L, "READ AT"); if (value.Length > 0) L.Add($"READ AT: {value}"); }
    }

    public bool Owns(string path) => Files.Any(f => Pack.Under(path, f));
}

/// <summary>
/// A pack: what one platform provides, for every application built on it. The cataloger lists the
/// platform's parts and reads each one, and every survey adds what it found. Roles never write
/// here themselves: they hand in a section or some lines, and this class puts them in place.
/// </summary>
class Pack
{
    /// <summary>Stands in for a commit when the platform is not under git.</summary>
    public const string Unversioned = "unversioned";

    public readonly string Dir;
    public List<PackPart> Parts = new();
    public string PartsAt = "";                    // the platform commit the list of parts was made at
    public List<string> LeftOut = new();           // folders and files that hold nothing an application would call
    public List<string> NotPaths = new();          // what the last list named that is not a folder or file of the platform

    public Pack(string dir)
    {
        Dir = dir;
        var (head, parts) = ReadParts(T.Read(PartsFile));
        Parts = parts;
        PartsAt = (T.Get(head, "PARTS AT") ?? "").Trim();
        LeftOut = Paths(T.Get(head, "LEFT OUT"));
    }

    public string PackFile => Path.Combine(Dir, "pack.md");
    public string PartsFile => Path.Combine(Dir, "parts.md");
    public string Name => T.Get(T.Read(PackFile), "PACK") is { Length: > 0 } n ? n.Trim() : Path.GetFileName(Dir);

    public PackPart? Find(string name) => Parts.FirstOrDefault(p => p.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>True when a path of the platform belongs to a part, or was left out on purpose.</summary>
    public bool Covers(string path) => Parts.Any(p => p.Owns(path)) || LeftOut.Any(x => Under(path, x));

    /// <summary>How many of the platform's files are in no part and were not left out.</summary>
    public int Uncovered(IEnumerable<string> files) => files.Count(f => !Covers(f));

    static (List<string> Head, List<PackPart> Parts) ReadParts(IEnumerable<string> lines)
    {
        var head = new List<string>();
        var parts = new List<PackPart>();
        PackPart? cur = null;
        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.StartsWith("PART:", StringComparison.Ordinal)) { cur = new PackPart(); parts.Add(cur); }
            if (cur == null) head.Add(line);
            else if (line.Trim().Length > 0) cur.L.Add(line.Trim());
        }
        return (head, parts);
    }

    /// <summary>A list of folders and files as a role or a person wrote it: "src/Maze, docs/maze.md".</summary>
    public static List<string> Paths(string? value) =>
        (value ?? "").Split(',').Select(x => x.Trim().Trim('`', '"').Replace('\\', '/').TrimEnd('/'))
            .Select(x => x.StartsWith("./") ? x[2..] : x)
            .Where(x => x.Length > 0 && x.ToUpperInvariant() is not ("NONE" or "NOTHING")).ToList();

    public static bool Under(string path, string root)
    {
        path = path.Replace('\\', '/');
        return path.Equals(root, StringComparison.OrdinalIgnoreCase) || path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
    }

    public void Save()
    {
        var lines = new List<string>
        {
            $"# {Name}: the parts of the platform", "",
            "One block per part, listed by the cataloger. Espalier keeps PARTS AT and each READ AT: the platform",
            "commit the list was made at, and the commit each part was last read at.", "",
            $"PARTS AT: {PartsAt}", $"LEFT OUT: {string.Join(", ", LeftOut.DefaultIfEmpty("NONE"))}",
        };
        foreach (var p in Parts) { lines.Add(""); lines.AddRange(p.L); }
        T.Write(PartsFile, lines);
    }

    /// <summary>
    /// Takes a new list of parts from the cataloger. A part that is still listed with the same kind
    /// and the same files keeps the commit it was read at. A part whose kind changed loses its
    /// section, because that was written for the other kind. Anything named that is not a folder
    /// or file of the platform is dropped and kept in NotPaths. Returns the parts that are no
    /// longer listed, or null when the text lists none.
    /// </summary>
    public List<string>? TakeParts(string text, Func<string, bool>? exists = null)
    {
        var (head, incoming) = ReadParts(text.Replace("\r\n", "\n").Split('\n'));
        NotPaths = new List<string>();
        List<string> Real(List<string> named)
        {
            if (exists == null) return named;
            NotPaths.AddRange(named.Where(n => !exists(n)));
            return named.Where(exists).ToList();
        }
        var next = new List<PackPart>();
        var rekinded = new List<string>();
        foreach (var p in incoming)
        {
            string name = Regex.Replace(p.Name, @"[\s/\\]+", "-").Trim('-', '`', '*');
            var files = Real(p.Files);
            if (name.Length == 0 || files.Count == 0 || next.Any(n => n.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
            var part = new PackPart();
            part.L.Add($"PART: {name}");
            part.L.Add($"KIND: {p.Kind}");
            part.L.Add($"FILES: {string.Join(", ", files)}");
            if (p.For.Length > 0) part.L.Add($"FOR: {p.For}");
            if (Find(name) is { } was)
            {
                if (was.Kind != p.Kind) rekinded.Add(name);
                else if (was.ReadAt.Length > 0 && was.Files.Count == files.Count && was.Files.All(f => files.Contains(f, StringComparer.OrdinalIgnoreCase)))
                    part.ReadAt = was.ReadAt;
            }
            next.Add(part);
        }
        if (next.Count == 0) return null;
        var gone = Parts.Where(o => next.All(n => !n.Name.Equals(o.Name, StringComparison.OrdinalIgnoreCase))).Select(o => o.Name).ToList();
        Parts = next;
        if (T.Get(head, "LEFT OUT") is { } left) LeftOut = Real(Paths(left));
        foreach (var name in gone.Concat(rekinded)) { DropSection("purpose-index.md", name); DropSection("vocabulary.md", name); }
        return gone;
    }

    // ---------- pack.md ----------

    const string NotesBlank = "Anything else a role should know before it touches this platform goes here.";
    static readonly string[] PackLabels = { "PACK", "PLATFORM", "REPOSITORIES", "MAINTAINER", "RULES", "BUILD OUTPUT", "BUILD", "DRAFTED BY" };

    static bool IsLabel(string line) => PackLabels.Any(k => line.StartsWith(k + ":", StringComparison.Ordinal));
    static bool IsNote(string line) => line.Trim().Length > 0 && line.Trim() != NotesBlank && !IsLabel(line);
    static bool Filled(string? value) => (value ?? "").Trim() is { Length: > 0 } v && !v.StartsWith('<');
    /// <summary>The lines of pack.md a cataloger may draft where a person has not written them.</summary>
    static readonly string[] DraftLabels = { "RULES", "BUILD", "BUILD OUTPUT" };

    /// <summary>What pack.md does not say yet: RULES, BUILD, BUILD OUTPUT, the notes. A line a person wrote is never listed.</summary>
    public List<string> Blank()
    {
        var l = T.Read(PackFile);
        var blank = DraftLabels.Where(label => !Filled(T.Get(l, label))).ToList();
        if (!l.Any(IsNote)) blank.Add("the notes");
        return blank;
    }

    /// <summary>The line that says pack.md holds a model's draft nobody has read yet, or null.</summary>
    public string? Drafted => T.Get(T.Read(PackFile), "DRAFTED BY");

    /// <summary>Fills what pack.md lacks from the cataloger's draft, and leaves every line a person wrote as it is.</summary>
    public List<string> TakeDraft(string text, string model)
    {
        var mine = T.Read(PackFile);
        while (mine.Count > 0 && mine[^1].Trim().Length == 0) mine.RemoveAt(mine.Count - 1);
        var draft = text.Replace("\r\n", "\n").Split('\n').Select(x => x.TrimEnd()).ToList();
        var blank = Blank();
        var took = new List<string>();
        void SetLine(string label, string value)
        {
            int i = mine.FindIndex(x => x.StartsWith(label + ":", StringComparison.Ordinal));
            if (i >= 0) mine[i] = $"{label}: {value}";
            else mine.Insert(mine.FindLastIndex(IsLabel) + 1, $"{label}: {value}");
        }
        foreach (var label in DraftLabels)
            if (blank.Contains(label) && Filled(T.Get(draft, label))) { SetLine(label, T.Get(draft, label)!.Trim()); took.Add(label); }
        int first = draft.FindIndex(IsNote);
        if (blank.Contains("the notes") && first >= 0)
        {
            mine.RemoveAll(x => x.Trim() == NotesBlank);
            while (mine.Count > 0 && mine[^1].Trim().Length == 0) mine.RemoveAt(mine.Count - 1);
            mine.Add("");
            mine.AddRange(draft.Skip(first).Where(x => !IsLabel(x)));
            took.Add("the notes");
        }
        if (took.Count == 0) return took;
        SetLine("DRAFTED BY", $"{model}, {DateTime.Now:yyyy-MM-dd}: {string.Join(", ", took)}. Read them, correct them, then delete this line.");
        T.Write(PackFile, mine);
        return took;
    }

    // ---------- purpose-index.md and vocabulary.md: one "## <part>" section per part ----------

    static readonly Regex SectionStart = new(@"^##\s+(\S.*)$");

    /// <summary>What a heading is matched on: its text up to the first parenthesis, whatever its case.</summary>
    static string Key(string heading) => Regex.Replace(heading, @"\s*\(.*$", "").Trim().Trim('`', '*').ToLowerInvariant();

    static string Plain(string line) => Regex.Replace(line.ToLowerInvariant(), @"[^a-z0-9]+", "");

    static (List<string> Head, List<(string Heading, List<string> Body)> Sections) ReadSections(IEnumerable<string> lines)
    {
        var head = new List<string>();
        var sections = new List<(string, List<string>)>();
        List<string> cur = head;
        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            var m = SectionStart.Match(line);
            if (m.Success) { cur = new List<string>(); sections.Add((m.Groups[1].Value.Trim(), cur)); }
            else cur.Add(line);
        }
        static void Trim(List<string> l)
        {
            while (l.Count > 0 && l[^1].Trim().Length == 0) l.RemoveAt(l.Count - 1);
            while (l.Count > 0 && l[0].Trim().Length == 0) l.RemoveAt(0);
        }
        Trim(head);
        foreach (var s in sections) Trim(s.Item2);
        return (head, sections);
    }

    void WriteSections(string file, List<string> head, List<(string Heading, List<string> Body)> sections)
    {
        if (head.Count == 0)
            head = file == "vocabulary.md"
                ? new List<string>
                {
                    $"# {Name}: vocabulary", "",
                    "The platform's word for a thing, then what it means in plain words, in one section per part. Words an",
                    "application uses for the same thing, and words that mean two things, are noted on the line.",
                }
                : new List<string>
                {
                    $"# {Name}: purpose index", "",
                    "One line for each thing the platform offers: its purpose in plain words, then the member, then where it is",
                    "documented. One section per part. The cataloger writes a part's section, and each survey adds what it found.",
                };
        // The parts' sections come in the order parts.md lists them, each under the heading Espalier
        // gives a part. Any other section follows, under the heading it has.
        int Order(string heading) => Parts.FindIndex(p => Key(p.Name) == Key(heading)) is var i && i >= 0 ? i : int.MaxValue;
        var lines = new List<string>(head);
        foreach (var (heading, body) in sections.OrderBy(s => Order(s.Heading)))
        {
            lines.Add(""); lines.Add("## " + (Find(Key(heading)) is { } part ? HeadingFor(part) : heading)); lines.Add("");
            lines.AddRange(body);
        }
        T.Write(Path.Combine(Dir, file), lines);
    }

    /// <summary>A part's heading: its name, then where it is. The full list of its files is in parts.md.</summary>
    static string HeadingFor(PackPart part)
    {
        var f = part.Files;
        string where = string.Join(", ", f.Take(3)) + (f.Count > 3 ? $", and {f.Count - 3} more" : "");
        return part.Examples ? $"{part.Name} (examples to read, not members to call: {where})" : $"{part.Name} ({where})";
    }

    /// <summary>A part's section as it stands.</summary>
    public List<string> Section(string file, string part)
    {
        var (_, sections) = ReadSections(T.Read(Path.Combine(Dir, file)));
        return sections.Where(s => Key(s.Heading) == Key(part)).SelectMany(s => s.Body).ToList();
    }

    /// <summary>
    /// Puts the cataloger's section for one part in place of the one that is there. The role's file
    /// holds that section only; any other section in it is not used. Returns how many lines it holds.
    /// </summary>
    public int PutSection(string file, PackPart part, string text)
    {
        var (loose, theirs) = ReadSections(text.Replace("\r\n", "\n").Split('\n'));
        var body = theirs.Where(s => Key(s.Heading) == Key(part.Name)).SelectMany(s => s.Body).ToList();
        if (body.Count == 0 && theirs.Count == 1) body = theirs[0].Body;
        if (body.Count == 0 && theirs.Count == 0) body = loose.Where(x => !x.StartsWith("# ")).SkipWhile(x => x.Trim().Length == 0).ToList();
        var (head, sections) = ReadSections(T.Read(Path.Combine(Dir, file)));
        int i = sections.FindIndex(s => Key(s.Heading) == Key(part.Name));
        if (i >= 0) sections[i] = (HeadingFor(part), body);
        else sections.Add((HeadingFor(part), body));
        WriteSections(file, head, sections);
        return body.Count(x => x.Trim().Length > 0);
    }

    /// <summary>
    /// Adds a survey's lines, each to the section its heading names. A line the section already has
    /// is not added again, and nothing that is there is changed. Returns how many lines were added.
    /// </summary>
    public int AddLines(string file, string text)
    {
        var (loose, theirs) = ReadSections(text.Replace("\r\n", "\n").Split('\n'));
        theirs.Insert(0, ("Other", loose.Where(x => !x.StartsWith("# ")).ToList()));
        var (head, sections) = ReadSections(T.Read(Path.Combine(Dir, file)));
        int added = 0;
        foreach (var (heading, lines) in theirs)
        {
            var fresh = lines.Where(x => x.Trim().Length > 0).ToList();
            if (fresh.Count == 0) continue;
            int i = sections.FindIndex(s => Key(s.Heading) == Key(heading));
            if (i < 0)
            {
                sections.Add((Find(Key(heading)) is { } part ? HeadingFor(part) : heading, new List<string>()));
                i = sections.Count - 1;
            }
            var have = sections[i].Body.Select(Plain).ToHashSet();
            foreach (var line in fresh)
            {
                if (!have.Add(Plain(line))) continue;
                sections[i].Body.Add(Regex.IsMatch(line, @"^\s*([-*]|\d+\.)\s") ? line : "- " + line.Trim());
                added++;
            }
        }
        if (added > 0) WriteSections(file, head, sections);
        return added;
    }

    void DropSection(string file, string part)
    {
        var path = Path.Combine(Dir, file);
        if (!File.Exists(path)) return;
        var (head, sections) = ReadSections(T.Read(path));
        if (sections.RemoveAll(s => Key(s.Heading) == Key(part)) > 0) WriteSections(file, head, sections);
    }
}
