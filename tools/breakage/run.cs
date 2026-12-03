// Breaks each behaviour on its own, in a copy of the repo, and checks that a test notices. A test that can't fail proves nothing.
//
//   dotnet run tools/breakage/run.cs -- <copy> <list.json> <results.txt> <test filter> [test project]
//   dotnet run tools/breakage/run.cs -- --kill-strays <copy>
//
// <copy> is a fresh `git clone` in a temp folder, never this repo: killing a run can leave a break in the source. A clone, not a
// robocopy, which keeps old timestamps, so that a build can skip the compile and test stale binaries. If a test needs something the
// clone lacks, it skips, so the baseline fails rather than call those breakages missed.
//
// [test project] is the copy's test project, relative to it. Left out, it's the one `*.Tests.csproj` under `tests/`, so the tool
// carries to another library unchanged.
//
// <list.json> is the breakages, each [name, file, text to find, text to put there], the text with its line breaks as `\n`:
//   [["the tap band is ignored", "src/Metered.Controls/Controls/Button/Button.cs", "text to find", "text to put there"]]
//
// The unbroken copy has to pass first, having run some tests and skipped none. MISSED is a weak test or a rule that does nothing, so
// work out which. NO BUILD didn't test anything, as warnings are errors: rewrite it. NO RESULT and TIMED OUT mean the run itself failed,
// so nothing was shown, and a test that hangs takes this long to notice. Report the true numbers. It exits 1 unless all were caught.
//
// A step that times out (10 minutes, or BREAKAGE_TIMEOUT_MS) has its `dotnet` stopped, and then whatever it left running from the
// copy (a test host would keep the copy's binaries locked, and make every later break NO BUILD): see Strays below. `--kill-strays
// <copy>` does only that, for a run that was stopped by hand.
//
// A file-based app (.NET 10): no project, nothing else to install. The repository's Directory.Build.props sets the libraries' net8.0,
// which a file-based app would otherwise take, so the directive below sets its own.
#:property TargetFramework=net10.0

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args is ["--kill-strays", var where])
{
    return Strays.Kill(where) ? 0 : 1;
}

if (args.Length is < 4 or > 5)
{
    Console.Error.WriteLine("Usage: dotnet run tools/breakage/run.cs -- <copy> <list.json> <results.txt> <test filter> [test project]");
    Console.Error.WriteLine("       dotnet run tools/breakage/run.cs -- --kill-strays <copy>");
    return 1;
}

var (clone, list, output, filter) = (args[0], args[1], args[2], args[3]);
var project = args.Length == 5 ? args[4] : FindProject(clone);
if (project is null) return 1;

var breakages = ReadList(list);
if (breakages is null) return 1;

// Any number, as Node's Number() read it (`1.2e6`); none, or not one, is 10 minutes.
var timeout = double.TryParse(Environment.GetEnvironmentVariable("BREAKAGE_TIMEOUT_MS"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ms) && ms >= 1
    ? (int)Math.Min(ms, int.MaxValue)
    : 10 * 60 * 1000;

File.WriteAllText(output, "");
var baseline = Test();
var counts = Regex.Match(baseline.Text, @"Passed:\s+(\d+),\s+Skipped:\s+(\d+)");
var ran = counts.Success ? int.Parse(counts.Groups[1].Value) : 0;
var skipped = counts.Success ? int.Parse(counts.Groups[2].Value) : 0;
if (!baseline.Built || !baseline.Passed || ran == 0 || skipped > 0)
{
    Log($"baseline RED: {ran} passed and {skipped} skipped. It has to run some, and skip none, so check the filter.");
    Log(baseline.Text.Length > 3000 ? baseline.Text[^3000..] : baseline.Text);
    return 1;
}

Log($"baseline green: {ran} tests in {project}");

var caught = 0;
foreach (var (name, file, from, to) in breakages)
{
    // Joined, never combined: a rooted name stays in the copy, as Node's path.join kept it.
    var full = Path.Join(clone, file);
    var original = File.ReadAllBytes(full);
    // Written back broken in the encoding it was read in, its byte-order mark kept.
    using var reader = new StreamReader(new MemoryStream(original), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
    var text = reader.ReadToEnd().Replace("\r\n", "\n");
    var encoding = reader.CurrentEncoding is UTF8Encoding && !original.AsSpan().StartsWith((byte[])[0xEF, 0xBB, 0xBF]) ? new UTF8Encoding(false) : reader.CurrentEncoding;
    var at = text.IndexOf(from, StringComparison.Ordinal);
    if (at < 0)
    {
        Log($"NOT APPLIED  {name}");
        continue;
    }

    // The first occurrence only, and the text put there as it is.
    File.WriteAllText(full, string.Concat(text.AsSpan(0, at), to, text.AsSpan(at + from.Length)), encoding);
    (bool Built, bool Passed, bool TimedOut, string Text) result;
    try
    {
        result = Test();
    }
    finally
    {
        // Its own bytes back, a byte-order mark and all, whatever happened.
        File.WriteAllBytes(full, original);
    }
    if (result.TimedOut)
    {
        Log($"TIMED OUT    {name}{(result.Built ? "" : " (the build)")}");
    }
    else if (!result.Built)
    {
        var error = Regex.Match(result.Text, "error [^\n]*").Value;
        Log($"NO BUILD     {name}: {(error.Length > 140 ? error[..140] : error)}");
    }
    else if (result.Passed)
    {
        Log($"MISSED       {name}");
    }
    else
    {
        // Greedy to the last bracket, as a theory's arguments can hold their own.
        var failed = Regex.Matches(result.Text, @"\.([A-Za-z0-9_]+)(\(.*\))? \[FAIL\]").Select(match => match.Groups[1].Value).ToList();
        if (failed.Count == 0)
        {
            Log($"NO RESULT    {name}: the run failed with no failing test");
        }
        else
        {
            caught += 1;
            Log($"caught       {name}: {string.Join(", ", failed.Distinct().Take(2))}");
        }
    }
}

Log($"{caught} of {breakages.Count} caught");
return caught < breakages.Count ? 1 : 0;

// The build, then the tests with no build, as the run measures them.
(bool Built, bool Passed, bool TimedOut, string Text) Test()
{
    var build = Run("build", project, "--nologo", "-v", "q", "-m:8");
    if (!build.Ok) return (false, false, build.TimedOut, build.Text);
    var result = Run("test", project, "--nologo", "--no-build", "--filter", filter);
    return (true, result.Ok, result.TimedOut, result.Text);
}

// `dotnet` in the copy, its output read whole: its standard output when it succeeds, and its standard error after it when not.
(bool Ok, bool TimedOut, string Text) Run(params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = clone,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8,
        StandardErrorEncoding = Encoding.UTF8,
    };
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start)!;
    process.StandardInput.Close();
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    if (!process.WaitForExit(timeout))
    {
        // As Node's timeout did: SIGTERM to `dotnet` alone, not its tree, whose MSBuild nodes other builds may share.
        Strays.Terminate(process);
        // As Node's did, it is waited for, and then killed if it won't go, so that nothing of it overlaps the next step.
        if (!process.WaitForExit(10_000)) process.Kill();
        process.WaitForExit(10_000);
        // What it left running from the copy would lock its binaries for the next build.
        Strays.Kill(clone);
        // A process it left may hold its output open: take what has come.
        Task.WaitAll([stdout, stderr], TimeSpan.FromSeconds(10));
        return (false, true, Read(stdout) + Read(stderr));
    }
    // A process it left may hold its output open after it exits: take what has come, and stop what it left in the copy.
    if (!Task.WaitAll([stdout, stderr], TimeSpan.FromSeconds(10)))
    {
        Strays.Kill(clone);
        Task.WaitAll([stdout, stderr], TimeSpan.FromSeconds(10));
    }
    process.WaitForExit();
    return process.ExitCode == 0 ? (true, false, Read(stdout)) : (false, false, Read(stdout) + Read(stderr));
}

static string Read(Task<string> text) => text.IsCompletedSuccessfully ? text.Result : "";

void Log(string line)
{
    File.AppendAllText(output, line + "\n");
    Console.WriteLine(line);
}

static string? FindProject(string clone)
{
    var tests = Path.Combine(clone, "tests");
    var found = Directory.Exists(tests)
        ? Directory.GetDirectories(tests)
            .SelectMany(folder => Directory.GetFiles(folder, "*.Tests.csproj").Select(file => $"tests/{Path.GetFileName(folder)}/{Path.GetFileName(file)}"))
            .ToList()
        : [];
    if (found.Count == 1) return found[0];
    Console.Error.WriteLine($"Found {found.Count} *.Tests.csproj under tests/ ({string.Join(", ", found)}): name the test project.");
    return null;
}

static List<(string Name, string File, string From, string To)>? ReadList(string list)
{
    try
    {
        using var json = JsonDocument.Parse(File.ReadAllText(list), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        return json.RootElement.EnumerateArray()
            .Select(entry => entry.EnumerateArray().Select(part => part.GetString() ?? throw new FormatException("a null")).ToArray())
            .Select(parts => parts.Length == 4 ? (parts[0], parts[1], parts[2], parts[3]) : throw new FormatException($"[{string.Join(", ", parts)}] has {parts.Length} parts, not 4"))
            .ToList();
    }
    catch (Exception error) when (error is IOException or JsonException or InvalidOperationException or FormatException or UnauthorizedAccessException)
    {
        Console.Error.WriteLine($"{list}: not a list of [name, file, text to find, text to put there] ({error.Message})");
        return null;
    }
}

// What a breakage run leaves running from its copy, and stopping it. A timeout stops only `dotnet`, not the test host it started,
// which would keep the copy's binaries locked and make every later break NO BUILD.
//
// A process is a stray when its command line (on Windows, or its executable) holds the copy's path. Never this process or one of its
// ancestors: this app has the copy's path on its command line, and so has the `dotnet run` that built and started it, and so may
// whatever started that (a shell, a script).
//
// On Linux and macOS the candidates come from `pgrep -f`, which matches the full command line and leaves itself out; the ancestors from
// one `ps` snapshot. Neither runs in a shell, which would hold the path in its own command line. The path is matched literally, as
// itself or its real path, and only whole: `/tmp/clone` isn't `/tmp/clone2` or `/var/tmp/clone`. They get SIGTERM, as `pkill` sends.
//
// On Windows the candidates come from one `Get-CimInstance Win32_Process` snapshot, run with no `cmd.exe`, its path matched as before
// (a `-like` wildcard: an executable under it, or a command line holding it anywhere, #24), and stopped from here, so the query can't
// stop itself. This process and its ancestors are spared, from the same snapshot: `dotnet run` has the path on its command line.
// `dotnet run tools/breakage/strays.test.cs` tests it on real processes.
static partial class Strays
{
    // What can stand either side of a whole path on a command line: an argument's edge, a quote, or a separator in an option's value
    // (`--x=<path>`, `-p:X=<path>;...`). A path inside a longer one (`/var/tmp/clone`, `/tmp/clone2`) has a name's character there.
    const string Before = "(^|[ =:;,\"'])";
    const string After = "([/ :;,\"']|$)";

    // False if it couldn't look: the process table, or a query, failed.
    public static bool Kill(string clone)
    {
        var where = Path.GetFullPath(clone);
        return OperatingSystem.IsWindows() ? KillWindows(where) : KillPosix(where);
    }

    // SIGTERM on Linux and macOS, as Node's timeout and `pkill` send; on Windows there is only the one way.
    public static void Terminate(Process process)
    {
        try
        {
            if (OperatingSystem.IsWindows()) process.Kill();
            else Signal(process.Id);
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It has gone already.
        }
    }

    static bool KillPosix(string where)
    {
        var paths = new[] { where, Real(where) }.Distinct().Select(Literal);
        var (listed, status, _) = Read("pgrep", "-f", "--", $"{Before}({string.Join("|", paths)}){After}");
        if (status != 0)
        {
            // pgrep exits 1 when nothing matches.
            if (status == 1) return true;
            Console.Error.WriteLine($"Strays left running: pgrep failed ({(status < 0 ? "not started" : $"exit {status}")}).");
            return false;
        }
        var spared = AncestryPosix();
        if (spared is null)
        {
            Console.Error.WriteLine("Strays left running: ps failed, so run.cs could not tell its own ancestors from them.");
            return false;
        }
        foreach (var pid in Numbers(listed).Where(pid => pid > 0 && !spared.Contains(pid))) Signal(pid);
        return true;
    }

    // This process and every process above it, or null if the process table can't be read.
    static HashSet<int>? AncestryPosix()
    {
        var (table, status, _) = Read("ps", "-A", "-o", "pid=", "-o", "ppid=");
        if (status != 0) return null;
        var parents = new Dictionary<int, int>();
        foreach (var line in table.Split('\n'))
        {
            var pair = Numbers(line).ToArray();
            if (pair.Length == 2 && pair[0] > 0) parents[pair[0]] = pair[1];
        }
        return Ancestry(parents, null);
    }

    static bool KillWindows(string where)
    {
        // The snapshot only: every process's id, parent, whether it matches, and when it started, a line each. The path is quoted
        // as before.
        var quoted = where.Replace("'", "''");
        var command = "Get-CimInstance Win32_Process | ForEach-Object { '{0} {1} {2} {3}' -f $_.ProcessId, $_.ParentProcessId, "
            + $"[int]($_.ExecutablePath -like '{quoted}*' -or $_.CommandLine -like '*{quoted}*'), $(if ($_.CreationDate) {{ $_.CreationDate.ToFileTimeUtc() }} else {{ 0 }}) }}";
        var (table, status, query) = Read("powershell", "-NoProfile", "-NonInteractive", "-Command", command);
        if (status != 0)
        {
            Console.Error.WriteLine($"Strays left running: the process query failed ({(status < 0 ? "not started" : $"exit {status}")}).");
            return false;
        }
        var parents = new Dictionary<int, int>();
        var started = new Dictionary<int, long>();
        var matched = new List<int>();
        foreach (var line in table.Split('\n'))
        {
            var row = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (row.Length != 4 || !int.TryParse(row[0], out var pid) || !int.TryParse(row[1], out var parent)) continue;
            parents[pid] = parent;
            started[pid] = long.TryParse(row[3], out var time) ? time : 0;
            if (row[2] == "1") matched.Add(pid);
        }
        var spared = Ancestry(parents, started);
        // The query has the path on its command line too, and has exited.
        foreach (var pid in matched.Where(pid => pid > 0 && pid != query && !spared.Contains(pid)))
        {
            try
            {
                using var process = Process.GetProcessById(pid);
                process.Kill();
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // It has gone already, or it isn't ours to stop.
            }
        }
        return true;
    }

    // This process and its parent, its parent's parent, and so on. Windows keeps a parent's id after the parent exits and gives it
    // to a new process, so there a parent started after its child isn't one, and the chain ends.
    static HashSet<int> Ancestry(Dictionary<int, int> parents, Dictionary<int, long>? started)
    {
        var pids = new HashSet<int>();
        for (var pid = Environment.ProcessId; pid > 0 && pids.Add(pid);)
        {
            var parent = parents.GetValueOrDefault(pid);
            if (started is not null && started.GetValueOrDefault(parent) > started.GetValueOrDefault(pid)) break;
            pid = parent;
        }
        return pids;
    }

    static IEnumerable<int> Numbers(string text) =>
        text.Split((char[])[' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(word => int.TryParse(word, out var number) ? number : -1);

    // `pgrep` reads its pattern as an extended regular expression, and a path can hold `.`, `+` or brackets.
    static string Literal(string text) => LiteralPattern().Replace(text, @"\$0");

    [GeneratedRegex(@"[\\^$.|?*+()[\]{}]")]
    private static partial Regex LiteralPattern();

    // A program's standard output, exit status and id, with no shell; a status of -1 if it couldn't start.
    static (string Text, int Status, int Pid) Read(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        try
        {
            using var process = Process.Start(start)!;
            process.StandardInput.Close();
            var error = process.StandardError.ReadToEndAsync();
            var text = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            error.Wait();
            return (text, process.ExitCode, process.Id);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return ("", -1, 0);
        }
    }

    // The path with every symbolic link in it followed, as realpath(3) gives it; the path itself if it can't.
    static string Real(string where)
    {
        var resolved = RealPath(where, IntPtr.Zero);
        if (resolved == IntPtr.Zero) return where;
        try
        {
            return Marshal.PtrToStringUTF8(resolved) ?? where;
        }
        finally
        {
            Free(resolved);
        }
    }

    static void Signal(int pid)
    {
        // An error is a process that has gone already.
        _ = SendSignal(pid, 15);
    }

    [DllImport("libc", EntryPoint = "realpath", CharSet = CharSet.Ansi, BestFitMapping = false)]
    static extern IntPtr RealPath(string path, IntPtr resolved);

    [DllImport("libc", EntryPoint = "free")]
    static extern void Free(IntPtr pointer);

    [DllImport("libc", EntryPoint = "kill")]
    static extern int SendSignal(int pid, int signal);
}
