using System.Diagnostics;
using System.Text;

namespace Espalier;

/// <summary>
/// What the page is opened for: an application, or none yet. With none it is the start page, where one is set up or
/// opened, and from then on it is that application's page.
/// </summary>
sealed class Site
{
    public readonly string Root;
    public volatile App? App;
    /// <summary>The folder Espalier was started in, offered for a new application where it is not Espalier's own.</summary>
    public string From = "";
    /// <summary>The port tried first where none was asked for, so that the page has the same address each time. 0 for any.</summary>
    public int Usual;
    /// <summary>The port of the page's second address, for people who are not at this computer. 0 until the page is open, and where it has none.</summary>
    public volatile int Door;
    /// <summary>Makes the page the page of an application: the program that serves it says where it is, and starts its run.</summary>
    public Action<App> Open;

    public Site(string root) { Root = root; Open = a => App = a; }
}

static partial class Ask
{
    /// <summary>
    /// Opens another application's page: its own program, in a console window of its own, which opens the browser.
    /// False where a window cannot be opened from here. The self-check puts its own here, so that no program is started.
    /// </summary>
    public static Func<string, string, bool> OpensPage = (root, home) => OperatingSystem.IsWindows() && InAWindow(home, false, "ask", "--root", root, "--app", home) != null;

    /// <summary>
    /// The port an application's page tries first: worked out from its folder, so that it is the same each time. What
    /// the browser remembers of a page, and a bookmark to it, then hold from one opening to the next.
    /// </summary>
    public static int UsualPort(string home)
    {
        uint h = 2166136261;
        foreach (char c in Path.GetFullPath(home).ToLowerInvariant()) h = (h ^ c) * 16777619;
        return 8700 + (int)(h % 1000);
    }

    public static (string Status, string Type, string Content, string? Location) Respond(Site site, string method, string target, string body, string token, PageRuns r, Visitor? from = null)
    {
        string path = target.Split('?')[0];
        var a = site.App;
        if (a != null && path is not ("/setup" or "/open" or "/applications" or "/computer")) return Respond(a, method, target, body, token, r, from);
        Asking(a, from, token);
        // Setting an application up, opening another one, and this computer's models are for the person at this computer.
        if (from != null)
            return a == null ? ("404 Not Found", "text/plain", "There is nothing here.", null)
                : NotTheirs(a, from, r, "Other applications, and the models of the computer this page runs on, are seen and changed only at that computer.");
        if (path == "/computer") return ThisComputer(site.Root, a, method, target, body, token, r);
        if (method == "GET")
            return path switch
            {
                "/version" => ("200 OK", "text/plain", NoApplication(r), null),
                "/" or "/setup" or "/applications" => ("200 OK", "text/html", SetupView(site, a, token, r, said: target.Contains("done=") ? r.Told : null), null),
                _ => a == null ? ("303 See Other", "text/plain", "", "/") : ("404 Not Found", "text/plain", "There is nothing here.", null),
            };
        var form = Form(body);
        string One(string name) => form.Where(f => f.Name == name).Select(f => f.Value).FirstOrDefault()?.Trim() ?? "";
        if (method != "POST" || path is not ("/setup" or "/open")) return ("404 Not Found", "text/plain", "There is nothing here.", null);
        try
        {
            if (One("token") != token) throw new EspalierError("That page was out of date, so nothing was done. This one is current.");
            string home = Folder(One("folder"), "the application's folder"), told = "";
            lock (site)
            {
                string? back = Branch.GoBack(site.Root, home);
                bool there = File.Exists(Path.Combine(home, App.StateFolder, "app.md"));
                if (path == "/open" && !there) throw new EspalierError($"{home} is not set up as an application.");
                if (!there) told = SetUp(site.Root, home, One);
                else if (path == "/setup") told = $"{home} was set up already, so it was opened as it is. ";
                if (back != null) told = back + " " + told;
                if (site.App == null)
                {
                    var made = new App(site.Root, home);
                    Setup.Remember(home);
                    r.Told = told.Length > 0 ? told.Trim() : $"{made.Name} is open.";
                    site.Open(made);
                    return ("303 See Other", "text/plain", "Done.", Unstarted(made) ? "/start?done=APP.told" : "/?done=APP.told");
                }
            }
            r.Told = told + (OpensPage(site.Root, home)
                ? $"The page of {Path.GetFileName(home)} opens in the browser by itself, with a console window of its own."
                : $"To open its page, type this in another console: espalier ask --app \"{home}\"");
            return ("303 See Other", "text/plain", "Done.", "/applications?done=APP.told");
        }
        catch (Exception e) when (e is EspalierError or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            return ("200 OK", "text/html", SetupView(site, a, token, r, problem: e.Message, given: One), null);
        }
    }

    static List<(string Name, string Value)> Form(string body) =>
        body.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2))
            .Select(kv => (Uri.UnescapeDataString(kv[0].Replace('+', ' ')), kv.Length > 1 ? Uri.UnescapeDataString(kv[1].Replace('+', ' ')) : "")).ToList();

    /// <summary>A folder as a person typed or pasted it: with quotes around it, perhaps, but whole.</summary>
    static string Folder(string typed, string what)
    {
        string s = typed.Trim().Trim('"').Trim();
        if (s.Length == 0) throw new EspalierError($"Say which folder is {what}.");
        if (!Path.IsPathFullyQualified(s)) throw new EspalierError($"Give {what} with its whole path, such as {Path.Combine(Path.GetPathRoot(Environment.CurrentDirectory) ?? "/", "projects", "my-application")}. {s} is only a part of one.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(s));
    }

    /// <summary>Sets an application up from what was filled in, as "espalier init" does. Returns what to say of it.</summary>
    static string SetUp(string root, string home, Func<string, string> one)
    {
        var opt = new Dictionary<string, string>();
        foreach (string k in new[] { "name", "owner" }) if (one(k).Length > 0) opt[k] = one(k);
        string pack = one("pack");
        // A platform that was typed in stands before the one the list happened to show.
        if (pack.Length > 0 && one("platform").Length == 0) opt["pack"] = Folder(pack, "the pack");
        else
        {
            if (one("platform").Length == 0) throw new EspalierError("Choose a platform from the list, or give the folder of one that is not in it.");
            string platform = Folder(one("platform"), "the platform's folder");
            if (!Directory.Exists(platform)) throw new EspalierError($"There is no folder {platform}. The platform is what the application is built on, and it has to be on this machine to be read.");
            opt["platform"] = platform;
            opt["pack"] = Setup.PackFor(root, platform);
        }
        bool madeHere = !Directory.Exists(home);
        try
        {
            Directory.CreateDirectory(home);
            Setup.Init(root, home, opt);
        }
        catch (Exception)
        {
            // A folder made for an application that could not be set up is not left behind.
            if (madeHere && Directory.Exists(home) && !Directory.EnumerateFileSystemEntries(home).Any()) Directory.Delete(home);
            throw;
        }
        var a = new App(root, home);
        string git = one("git") == "yes" ? " " + Setup.KeepInGit(a) : "";
        return $"{a.Name} is set up in {home}.{git} Now write what you want built. ";
    }

    // ---------- the view ----------

    static string SetupView(Site site, App? a, string token, PageRuns r, string? said = null, string? problem = null, Func<string, string>? given = null)
    {
        string Was(string name, string otherwise = "") => E(given?.Invoke(name) is { } v ? v : otherwise);
        var known = Setup.Applications(site.Root).Where(h => a == null || !string.Equals(h, a.Home, StringComparison.OrdinalIgnoreCase)).ToList();
        var packs = Setup.Packs(site.Root);
        // The Unity pack leads the list, also before it is there: setting an application up on it starts it.
        string unity = UnityPack.Folder(site.Root);
        var onUnity = packs.Where(p => string.Equals(p.Folder, unity, StringComparison.OrdinalIgnoreCase)).ToList();
        packs = (onUnity.Count > 0 ? onUnity : new() { (unity, UnityPack.Called + ": started when you set this up") }).Concat(packs.Except(onUnity)).ToList();
        string beside = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(site.Root))) ?? site.Root;
        var sb = new StringBuilder(a == null
            ? "<h1>Start with Espalier</h1>\n<p>Espalier builds an application from what you say you want. It asks you the questions that are yours to answer, and builds, compares and tries the pieces itself. All of it is done from this page.</p>\n"
            : "<h1>Other applications</h1>\n<p class=\"hint\">Each application has a page and a console window of its own. This page stays with " + E(a.Name) + ".</p>\n");
        if (known.Count > 0)
            sb.Append($"<section class=\"focus\">\n<h2>{(a == null ? "Go on with one you have" : "Open one you have")}</h2>\n<ul class=\"known\">\n" + string.Join("", known.Take(20).Select(h =>
                $"<li><form method=\"post\" action=\"/open\">{Hidden(token, ("folder", h))}<button class=\"quiet\">{E(Path.GetFileName(h))}</button> <span class=\"hint\">{E(h)}</span></form></li>\n")) + "</ul>\n</section>\n");

        if (!Computer.Saved)
            sb.Append("<section class=\"focus\">\n<h2>This computer</h2>\n<p>Espalier can look at which models you have here and suggest which of them does what. It is done once, and it is kept outside Espalier's folder, for this computer only. " +
                      "Without it, a new application is given the models whose programs are found.</p>\n<p><a class=\"go\" href=\"/computer\">Look at this computer</a></p>\n</section>\n");

        string from = site.From.Length > 0 && a == null ? site.From : "";
        sb.Append($"<section class=\"focus\">\n<h2>Set up a new one</h2>\n<form method=\"post\" action=\"/setup\" class=\"setup\">{Hidden(token)}\n" +
                  $"<p><label for=\"folder\"><b>Its folder</b></label><input id=\"folder\" name=\"folder\" required value=\"{Was("folder", from)}\" placeholder=\"{E(Path.Combine(beside, "my-application"))}\">\n" +
                  "<span class=\"hint\">A new folder is made. In a folder that has a project in it already, Espalier adds to it and rewrites nothing: a folder <code>.espalier</code>, one for the code it writes, and a part at the end of <code>CLAUDE.md</code>. It does not take over code you have.</span></p>\n" +
                  $"<p><label for=\"called\"><b>What it is called</b></label><input id=\"called\" name=\"name\" value=\"{Was("name")}\" placeholder=\"as its folder\"></p>\n");
        string chosen = given?.Invoke("pack") ?? packs.FirstOrDefault().Folder ?? "";
        sb.Append("<p><label for=\"pack\"><b>What it is built on</b></label>" +
                  (packs.Count > 0
                    ? "<select id=\"pack\" name=\"pack\">" + string.Join("", packs.Select(p => $"<option value=\"{E(p.Folder)}\"{(p.Folder == chosen ? " selected" : "")}>{E(Path.GetFileName(p.Folder))}{(p.Platform.Length > 0 ? $" ({E(p.Platform)})" : "")}</option>")) +
                      $"<option value=\"\"{(chosen.Length == 0 ? " selected" : "")}>another one, given below</option></select>\n" : "\n") +
                  "<span class=\"hint\">The platform: the engine and the libraries your game uses. Here that is Unity with EventsPublisher, read from repositories on this machine. They are read, and never changed without you.</span></p>\n" +
                  $"<p><label for=\"platform\"><b>{(packs.Count > 0 ? "Another platform's folder" : "The platform's folder")}</b></label><input id=\"platform\" name=\"platform\" value=\"{Was("platform")}\">\n" +
                  "<span class=\"hint\">What is learned of a platform is kept in a <i>pack</i>: a folder of notes that every application on it shares. One is started for it, " +
                  $"beside {(packs.Count > 0 ? "the packs you have" : $"Espalier, in <code>{E(Path.Combine(beside, "packs"))}</code>")}, and the first run fills it in.</span></p>\n" +
                  $"<p><label for=\"owner\"><b>Your name</b></label><input id=\"owner\" name=\"owner\" value=\"{Was("owner", Environment.UserName)}\">\n<span class=\"hint\">The questions are put to you by it. Someone else can be named for some of them later.</span></p>\n" +
                  $"<p><label><input type=\"checkbox\" name=\"git\" value=\"yes\"{(given == null || given("git") == "yes" ? " checked" : "")}> Keep its history in git. Each build that is kept is then committed, and can be tried again later.</label></p>\n" +
                  $"<p><button>Set it up</button> <span class=\"hint\">No model is called yet.</span></p>\n</form>\n</section>\n");
        var machine = new Machine(site.Root);
        var here = Setup.Here(machine);
        sb.Append($"<p class=\"hint\">{(here.Count > 0 ? $"Models found on this machine: {E(string.Join(", ", here))}." : "<b>No model was found on this machine.</b> Install Claude Code or another tool named there and sign in to it first.")} " +
                  $"They are listed in <code>{E(machine.From)}</code>. <a href=\"/computer\">This computer</a> has how each stands, and can try them.</p>\n");
        if (a != null) return Shell(a, r, "applications", "Other applications", sb.ToString(), said, problem);
        return Bare("Start", "/", sb.ToString(), token, r, said, problem);
    }

    /// <summary>What "/version" says while no application is open.</summary>
    static string NoApplication(PageRuns r) => "no application" + r.Computer.Stamp;

    /// <summary>A page while no application is open.</summary>
    static string Bare(string title, string at, string body, string token, PageRuns r, string? said, string? problem)
    {
        return "<!doctype html>\n<html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n" +
               $"<title>{E(title)}: Espalier</title>\n<style>{Css}{ViewCss}</style></head><body data-app=\"Espalier\" data-at=\"{at}\" data-version=\"{E(NoApplication(r))}\" data-token=\"{token}\">\n" +
               "<header class=\"top\"><a class=\"app\" href=\"/\">Espalier</a>\n<span class=\"counts\">no application is open</span></header>\n" +
               (said != null ? $"<p class=\"banner done\">{E(said)}</p>\n" : "") + (problem != null ? $"<div class=\"banner problem\"><p>{E(problem)}</p></div>\n" : "") +
               $"<main class=\"view\">\n{body}</main>\n<script id=\"run\">{Script}</script></body></html>\n";
    }
}
