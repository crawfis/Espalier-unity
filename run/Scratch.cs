using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Espalier;

/// <summary>
/// What a role call makes to do its work, and what is removed when it ends: its own temporary folder, its working
/// folder beside its record, the numbered folder a comparer or an examiner tries the code in, and the programs it
/// started and left running. What a call found out is in its reply and under _out/, which are taken up first.
/// The state is read only while its lock is held, as everywhere: a file that is being read cannot be written. A folder is
/// removed without the lock, since that can take minutes. A call that has ended does not begin again.
/// </summary>
static class Scratch
{
    /// <summary>Where the calls' temporary folders are. The path is kept short: a build and a browser both make long ones under it.</summary>
    public static string TempRoot = Path.Combine(Path.GetTempPath(), "espalier");

    /// <summary>The number a call's folder begins with. No two calls of an application have the same.</summary>
    public static string Number(string callDir) => Path.GetFileName(Path.TrimEndingDirectorySeparator(callDir)).Split('-')[0];

    /// <summary>Tells the applications on this computer apart, by the folder each is in.</summary>
    static string Mark(App a)
    {
        string home = Path.TrimEndingDirectorySeparator(Path.GetFullPath(a.Home));
        if (OperatingSystem.IsWindows()) home = home.ToLowerInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(home)))[..8].ToLowerInvariant();
    }

    /// <summary>The temporary folder of one call. TMP, TEMP and TMPDIR name it for the tool and for all that the tool starts.</summary>
    public static string Temp(App a, string callDir) => Path.Combine(TempRoot, $"{Mark(a)}-{Number(callDir)}");

    /// <summary>The folder under the code that a comparer or an examiner tries it in, or null for any other role.</summary>
    static string? Trial(App a, string role, string target, string callDir) => a.Code.Length == 0 ? null
        : role == "examiner" ? Path.Combine(a.Code, "examine", Number(callDir))
        : role == "comparer" && a.FindNode(target) is { } n ? Path.Combine(Path.GetDirectoryName(n.CodeDir("v1"))!, "compare", Number(callDir))
        : null;

    /// <summary>
    /// Where a call leaves the files its role writes: _out/ in its working folder. Comparers and examiners work in a
    /// folder that others work in at the same time, so theirs is in the folder that has the call's number.
    /// </summary>
    public static string Out(App a, string role, string target, string callDir, string cwd) => Path.Combine(Trial(a, role, target, callDir) ?? cwd, "_out");

    /// <summary>
    /// Ends what a call left running and removes its folders. It never fails: what cannot be removed now, because a
    /// program still holds it, is taken by a later call's end or at the start of the next run.
    /// </summary>
    public static void Clear(App a, string callDir)
    {
        try
        {
            var folders = new List<string> { Temp(a, callDir), Path.Combine(callDir, "work") };
            // A builder works in its version's folder, which stays. A Unity Editor it left open on a project there is
            // ended with the rest, and the folder is not removed.
            var named = new List<string>(folders);
            if (UnityEditors.WorkedIn(a, callDir) is { } stays) named.Add(stays);
            using (a.Lock())
            {
                var l = T.Read(Path.Combine(callDir, "call.md"));
                if (Trial(a, T.Get(l, "ROLE") ?? "", T.Get(l, "TARGET") ?? "", callDir) is { } trial) { folders.Add(trial); named.Add(trial); }
            }
            bool ended = Leftovers.End(callDir, named);
            // A browser that is ended lets go of its files a moment later, and may have started another part of itself meanwhile.
            for (int tries = 0; folders.Count(f => !Flow.DeleteTree(f)) > 0 && ended && tries < 4; tries++)
            {
                Thread.Sleep(500);
                Leftovers.End(callDir, named);
            }
            if (folders.Count > 2) DropEmpty(Path.GetDirectoryName(folders[2])!);
            SweepTemp(a, Flow.DeleteTree);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or EspalierError) { }
    }

    /// <summary>
    /// Removes what calls that are no longer running have left, as when a run was cut off or a file was held open.
    /// Everything in examine/ and compare/ is such a leftover, also what was made there before each call had a folder of
    /// its own. Returns how many folders and files went from there and from the calls' own folders.
    /// </summary>
    /// <param name="begins">Called once, before the first of them goes. In an application from before calls cleaned up, it can take minutes.</param>
    public static int Sweep(App a, Action? begins = null)
    {
        int gone = 0;
        bool Remove(string d)
        {
            begins?.Invoke();
            begins = null;
            return Flow.DeleteTree(d);
        }
        try
        {
            List<Node> nodes;
            List<CallRecord> running;
            using (a.Lock()) (nodes, running) = (a.Nodes(), a.Calls().Where(c => c.Result == "running").ToList());
            gone += SweepTemp(a, Remove);
            var record = a.Rel("calls");
            if (Directory.Exists(record))
                foreach (string d in Directory.GetDirectories(record))
                    if (Directory.Exists(Path.Combine(d, "work")) && !Live(a, Number(d)) && Remove(Path.Combine(d, "work"))) gone++;
            if (a.Code.Length == 0 || !Directory.Exists(a.Code)) return gone;
            var homes = nodes.Where(n => !n.IsAlt).Select(n => Path.GetFullPath(Path.GetDirectoryName(n.CodeDir("v1"))!)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            void Tried(string home, string kind, bool busy)
            {
                gone += SweepTrials(a, Path.Combine(home, kind), homes, busy, Remove);
                // Before each call had a folder of its own, its results lay here until they were taken up.
                if (!busy && Directory.Exists(Path.Combine(home, "_out")) && Remove(Path.Combine(home, "_out"))) gone++;
            }
            Tried(a.Code, "examine", running.Any(c => c.Role == "examiner"));
            foreach (var n in nodes.Where(n => !n.IsAlt)) Tried(Path.GetDirectoryName(n.CodeDir("v1"))!, "compare", running.Any(c => c.Role == "comparer" && c.Target == n.Key));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return gone;
    }

    /// <summary>
    /// Whether the call with this number still runs. It is read from the call's record each time a folder would go, since
    /// another console may open a call meanwhile. One that was opened a moment ago has a folder and no record in it yet.
    /// </summary>
    static bool Live(App a, string number)
    {
        if (!Directory.Exists(a.Rel("calls"))) return false;
        using var held = a.Lock();
        foreach (string d in Directory.GetDirectories(a.Rel("calls"), number + "-*"))
            if (T.Get(T.Read(Path.Combine(d, "call.md")), "RESULT") is { } result ? result == "running" : Directory.GetCreationTimeUtc(d) > DateTime.UtcNow.AddHours(-1)) return true;
        return false;
    }

    static int SweepTemp(App a, Func<string, bool> remove)
    {
        if (!Directory.Exists(TempRoot)) return 0;
        string mark = Mark(a) + "-";
        return Directory.GetDirectories(TempRoot, mark + "*").Count(d => !Live(a, Path.GetFileName(d)[mark.Length..]) && remove(d));
    }

    /// <param name="homes">The folders of the pieces. A piece may itself be named compare or examine, and its code is nobody's scratch.</param>
    /// <param name="busy">A call is trying code here now. It may have been started before each had a numbered folder, so only numbered ones are looked at.</param>
    static int SweepTrials(App a, string dir, HashSet<string> homes, bool busy, Func<string, bool> remove)
    {
        if (!Directory.Exists(dir)) return 0;
        string full = Path.GetFullPath(dir);
        bool piece = homes.Any(h => h.Equals(full, StringComparison.OrdinalIgnoreCase) || h.StartsWith(full + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        int gone = 0;
        foreach (string d in Directory.GetDirectories(dir))
        {
            bool numbered = Regex.IsMatch(Path.GetFileName(d), @"^\d{4,}$");
            if (numbered ? !Live(a, Path.GetFileName(d)) : !busy && !piece)
                if (remove(d)) gone++;
        }
        if (!busy && !piece)
            foreach (string f in Directory.GetFiles(dir))
                try { File.Delete(f); gone++; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        DropEmpty(dir);
        return gone;
    }

    static void DropEmpty(string dir)
    {
        try { if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Removes the folders that an earlier self-check, or an earlier try of the models, left in the computer's temporary folder more than a day ago.</summary>
    public static int OldTries(string? root = null)
    {
        int gone = 0;
        foreach (string name in new[] { "espalier-selfcheck-*", "espalier-models-*" })
            foreach (string d in Directory.GetDirectories(root ?? Path.GetTempPath(), name))
                if (Directory.GetLastWriteTimeUtc(d) < DateTime.UtcNow.AddDays(-1) && Flow.DeleteTree(d)) gone++;
        return gone;
    }
}

/// <summary>The programs a role call started and did not end: a web server, a browser without a window, a shell in the background.</summary>
static class Leftovers
{
    public record Program(int Id, int Parent, DateTime Started, string Command);

    /// <summary>The self-check puts its own list here in place of asking the system, and takes note of what would be ended.</summary>
    public static Func<List<Program>>? List;
    public static Action<int>? Ender;

    const string Mark = "(process: ";

    /// <summary>Keeps which process a call's tool is, and when it began, on the end of command.txt.</summary>
    public static void Note(string commandFile, Process p)
    {
        try { File.AppendAllText(commandFile, $"{Mark}{p.Id}, started {p.StartTime.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)})\n"); }
        catch (Exception e) when (e is IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
    }

    static (int Id, DateTime Started)? Tool(string callDir)
    {
        string? line = T.Read(Path.Combine(callDir, "command.txt")).LastOrDefault(x => x.StartsWith(Mark, StringComparison.Ordinal));
        var m = Regex.Match(line ?? "", @"^\(process: (\d+), started (\S+)\)$");
        return m.Success && DateTime.TryParse(m.Groups[2].Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at) ? (int.Parse(m.Groups[1].Value), at.ToUniversalTime()) : null;
    }

    /// <summary>Ends what the call's tool left running, and the tool itself where the run that waited for it is gone. True where something was ended.</summary>
    public static bool End(string callDir, IEnumerable<string> folders)
    {
        if (Tool(callDir) is not { } tool) return false;
        var all = List?.Invoke() ?? Now();
        var mine = Of(all, tool.Id, tool.Started, folders);
        // The tool, and a shell it started, go with all that is under them, as at a time limit. Another program is ended by
        // itself: a build server that other calls use may be under it, and what else is the call's is on the list itself.
        var whole = all.Where(p => p.Id == tool.Id || p.Parent == tool.Id).Select(p => p.Id).ToHashSet();
        foreach (int id in mine)
        {
            if (Ender != null) { Ender(id); continue; }
            try { using var p = Process.GetProcessById(id); p.Kill(entireProcessTree: whole.Contains(id)); p.WaitForExit(2000); }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException) { }
        }
        return mine.Count > 0;
    }

    /// <summary>
    /// Which programs are the call's. The tool itself; what the tool started directly; and what names one of the call's
    /// own folders and was started during the call, with nothing older above it that still runs. A program the person
    /// opened on such a folder has their desktop or their console above it, which is older. A build server that a call
    /// started serves the other calls as well: it names no folder of the call, and is left to end by itself.
    /// </summary>
    public static List<int> Of(List<Program> all, int tool, DateTime started, IEnumerable<string> folders)
    {
        var slack = TimeSpan.FromSeconds(2);   // what one system says of a start, another rounds to the second
        var byId = all.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
        bool IsTool(Program p) => p.Id == tool && (p.Started - started).Duration() <= slack;
        // An id is used again once its program has ended. What is younger than its child is not its parent.
        Program? Above(Program p) => byId.TryGetValue(p.Parent, out var up) && up.Id != p.Id && up.Started <= p.Started + slack ? up : null;
        bool During(Program p) => p.Started >= started - slack;
        bool Alone(Program p)
        {
            var seen = new HashSet<int>();
            for (var up = Above(p); up != null && seen.Add(up.Id); up = Above(up)) if (!During(up)) return false;
            return true;
        }
        var tails = folders.Select(Tail).ToList();
        bool Names(Program p) { string c = p.Command.Replace('\\', '/'); return tails.Any(t => Regex.IsMatch(c, Regex.Escape(t) + @"(?![\w-])", RegexOptions.IgnoreCase)); }
        return all.Where(p => p.Id != Environment.ProcessId && (IsTool(p) || (During(p) && ((p.Parent == tool && (Above(p) is not { } up || IsTool(up))) || (Names(p) && Alone(p)))))).Select(p => p.Id).ToList();
    }

    /// <summary>The end of a folder's path. Git Bash writes C:\x as /c/x and the temporary folder as /tmp, so the start differs from one command to the next.</summary>
    static string Tail(string folder)
    {
        var parts = Path.GetFullPath(folder).Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return "/" + string.Join('/', parts.TakeLast(folder.StartsWith(Scratch.TempRoot, StringComparison.OrdinalIgnoreCase) ? 2 : Math.Min(4, parts.Length - 1)));
    }

    /// <summary>Every program that runs now, with what started it, when, and its command line. Empty where the system does not say.</summary>
    static List<Program> Now()
    {
        bool windows = OperatingSystem.IsWindows();
        var psi = new ProcessStartInfo(windows ? "powershell.exe" : "ps") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
        foreach (string arg in windows
            ? new[] { "-NoProfile", "-NonInteractive", "-Command", "[Console]::OutputEncoding = [Text.Encoding]::UTF8; Get-CimInstance Win32_Process | Where-Object CreationDate | ForEach-Object { '{0} {1} {2} {3}' -f $_.ProcessId, $_.ParentProcessId, $_.CreationDate.ToUniversalTime().Ticks, ($_.CommandLine -replace '\\s+', ' ') }" }
            : new[] { "-ww", "-eo", "pid=,ppid=,etime=,args=" }) psi.ArgumentList.Add(arg);
        try
        {
            using var p = Process.Start(psi)!;
            var read = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(20000)) { p.Kill(true); return new(); }
            return Read(read.Result, DateTime.UtcNow);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { return new(); }
    }

    /// <summary>Reads the list as either system writes it: the start as ticks, or as how long ago it was ([[days-]hours:]minutes:seconds).</summary>
    public static List<Program> Read(string text, DateTime now)
    {
        var all = new List<Program>();
        foreach (Match m in Regex.Matches(text, @"^\s*(\d+)\s+(\d+)\s+(?:(\d{15,})|(?:(?:(\d+)-)?(\d+):)?(\d+):(\d+))[ \t]*([^\r\n]*)", RegexOptions.Multiline))
        {
            int Part(int g) => m.Groups[g].Success ? int.Parse(m.Groups[g].Value) : 0;
            var at = m.Groups[3].Success ? new DateTime(long.Parse(m.Groups[3].Value), DateTimeKind.Utc) : now - new TimeSpan(Part(4), Part(5), Part(6), Part(7));
            all.Add(new Program(Part(1), Part(2), at, m.Groups[8].Value));
        }
        return all;
    }
}
