// Tests run.cs's stray-kill on real processes: `dotnet run tools/breakage/strays.test.cs`. Exits 1 on a failure. CI runs it on Linux
// (`generated`) and Windows (`real-window`).
//
// It makes a folder standing in for a breakage run's copy, `clone.v1+x`, and on Linux and macOS a symbolic link to it, and starts a
// chain: two links with the path given (the symbolic link's) on their command lines, as a shell or a script that started a run may
// have, then a runner. The runner starts strays and bystanders, each a process with one argument, then the stray-kill itself as an
// agent starts it: `dotnet run tools/breakage/run.cs -- --kill-strays <path given>`, so that `dotnet run`, run.cs's own process, the
// runner and the links all have the path on their command lines and are its ancestors. Then it reports. Every link has to survive, and
// the runner, and the stray-kill has to finish on its own; every stray has to go; every bystander has to stay. On Windows the path is
// matched as a `-like` wildcard anywhere (#24), so the bystanders there are only the pattern's.
//
// The processes are this app's own build, started again in a mode of its own (link, runner, idle): no other runtime is needed.
#:property TargetFramework=net10.0

using System.Diagnostics;
using System.Runtime.CompilerServices;

const int Wait = 60_000;
var posix = !OperatingSystem.IsWindows();
var platform = OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : "linux";

switch (args)
{
    case ["idle", _]:
        Console.WriteLine("ready");
        Thread.Sleep(Timeout.Infinite);
        return 0;
    case ["link", var depth, var given, var real]:
        return Link(int.Parse(depth), given, real);
    case ["runner", var given, var real]:
        return Runner(given, real);
    case []:
        return Main();
    default:
        Console.Error.WriteLine("Usage: dotnet run tools/breakage/strays.test.cs");
        return 1;
}

// Each with the argument it runs with.
Dictionary<string, string> Strays(string given, string real) => new()
{
    ["the path given"] = Path.Combine(given, "testhost.dll"),
    [posix ? "the real path (through the link)" : "the path again"] = Path.Combine(real, "testhost.dll"),
    ["the path in an option, before a `;`"] = $"-p:Root={given};x",
};

Dictionary<string, string> Bystanders(string real)
{
    var named = new Dictionary<string, string>
    {
        ["a pattern would match it (`cloneXv11x`)"] = Path.Combine(Path.GetDirectoryName(real)!, "cloneXv11x", "testhost.dll"),
    };
    if (posix)
    {
        named["its path starts with the clone's (`clone.v1+x2`)"] = Path.Combine($"{real}2", "testhost.dll");
        named["its path ends with the clone's"] = Path.Combine(Path.GetDirectoryName(real)!, "outer") + Path.Combine(real, "testhost.dll");
    }
    return named;
}

// This app again, in another mode. A file-based app runs as its own executable; started as `dotnet <dll>`, it says so.
ProcessStartInfo Self(params string[] arguments)
{
    var path = Environment.ProcessPath!;
    var start = new ProcessStartInfo(path) { RedirectStandardOutput = true, RedirectStandardInput = true };
    if (Path.GetFileNameWithoutExtension(path) == "dotnet") start.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
    foreach (var argument in arguments) start.ArgumentList.Add(argument);
    return start;
}

Process Start(ProcessStartInfo start)
{
    var process = Process.Start(start)!;
    process.StandardInput.Close();
    return process;
}

// Starts the next link, or the runner, and passes on what it prints; then says it survived.
int Link(int depth, string given, string real)
{
    using var child = Start(depth > 0 ? Self("link", $"{depth - 1}", given, real) : Self("runner", given, real));
    for (string? line; (line = child.StandardOutput.ReadLine()) is not null;) Console.WriteLine(line);
    child.WaitForExit();
    Console.WriteLine($"survived\tlink {depth}");
    return child.ExitCode;
}

int Runner(string given, string real)
{
    List<(string Name, Process Process)> Idle(Dictionary<string, string> named) =>
        named.Select(pair => (pair.Key, Start(Self("idle", pair.Value)))).ToList();
    var doomed = Idle(Strays(given, real));
    var spared = Idle(Bystanders(real));
    var all = doomed.Concat(spared).Select(pair => pair.Process).ToList();
    try
    {
        foreach (var process in all)
        {
            if (process.StandardOutput.ReadLine() != "ready") throw new InvalidOperationException("it exited before it started");
        }

        // As an agent runs it. Its output goes to standard error, away from this chain's report, and is never waited for: a build
        // node `dotnet run` leaves may hold it open.
        var kill = new ProcessStartInfo("dotnet", ["run", RunCs(), "--", "--kill-strays", given])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using (var killer = Start(kill))
        {
            killer.OutputDataReceived += (_, line) => { if (line.Data is not null) Console.Error.WriteLine(line.Data); };
            killer.ErrorDataReceived += (_, line) => { if (line.Data is not null) Console.Error.WriteLine(line.Data); };
            killer.BeginOutputReadLine();
            killer.BeginErrorReadLine();
            var finished = killer.WaitForExit(Wait / 2);
            Console.WriteLine($"finished\t{(finished && killer.ExitCode == 0 ? "true" : "false")}");
        }

        var killed = doomed.Select(pair => (pair.Name, Gone(pair.Process, 5000))).ToList();
        // Long enough for a wrongly killed bystander to be seen to exit.
        var stayed = spared.Select(pair => (pair.Name, !Gone(pair.Process, 1000))).ToList();
        foreach (var (name, ok) in killed) Console.WriteLine($"killed\t{name}\t{(ok ? "true" : "false")}");
        foreach (var (name, ok) in stayed) Console.WriteLine($"spared\t{name}\t{(ok ? "true" : "false")}");
        Console.WriteLine("survived\trunner");
        return 0;
    }
    finally
    {
        foreach (var process in all)
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException)
            {
                // It has gone.
            }
        }
    }
}

static bool Gone(Process process, int within) => process.WaitForExit(within);

static string RunCs([CallerFilePath] string self = "") => Path.Combine(Path.GetDirectoryName(self)!, "run.cs");

// Whatever of the chain is still running, should a broken stray-kill have killed the runner before it stopped what it started:
// everything with the test's folder on its command line. Its name is this run's alone and holds nothing a pattern or a wildcard
// reads specially.
void StopLeftovers(string root)
{
    var name = Path.GetFileName(root);
    var start = posix
        ? new ProcessStartInfo("pgrep", ["-f", "--", name])
        : new ProcessStartInfo("powershell", ["-NoProfile", "-NonInteractive", "-Command",
            $"Get-CimInstance Win32_Process | Where-Object {{ $_.ProcessId -ne $PID -and $_.CommandLine -like '*{name}*' }} | ForEach-Object {{ $_.ProcessId }}"]);
    start.RedirectStandardOutput = true;
    start.RedirectStandardError = true;
    string listed;
    try
    {
        using var query = Process.Start(start)!;
        listed = query.StandardOutput.ReadToEnd();
        query.WaitForExit();
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return;
    }
    foreach (var word in listed.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
    {
        if (!int.TryParse(word, out var pid) || pid == Environment.ProcessId) continue;
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It has gone already.
        }
    }
}

int Main()
{
    // run.cs built first, so that the stray-kill's `dotnet run` only checks it, inside the time the chain has.
    var build = new ProcessStartInfo("dotnet", ["build", RunCs(), "--nologo", "-v", "q"]) { RedirectStandardOutput = true };
    using (var building = Process.Start(build)!)
    {
        var text = building.StandardOutput.ReadToEnd();
        building.WaitForExit();
        if (building.ExitCode != 0)
        {
            Console.WriteLine(text);
            Console.WriteLine("FAILED  run.cs builds");
            return 1;
        }
    }

    var root = Directory.CreateTempSubdirectory("metered-strays-").FullName;
    var made = Path.Combine(root, "clone.v1+x");
    Directory.CreateDirectory(made);
    var real = posix ? Real(made) : made;
    var given = posix ? Path.Combine(root, "linked") : made;
    if (posix) Directory.CreateSymbolicLink(given, made);
    const int depth = 2;

    var lines = new List<string>();
    int? code;
    using (var child = Start(Self("link", $"{depth - 1}", given, real)))
    {
        var reading = Task.Run(() =>
        {
            for (string? line; (line = child.StandardOutput.ReadLine()) is not null;) lock (lines) lines.Add(line);
        });
        var exited = child.WaitForExit(Wait);
        if (!exited)
        {
            StopLeftovers(root);
            child.Kill();
        }
        // All it printed, read; a leftover that holds the pipe is stopped below.
        if (!reading.Wait(5000)) StopLeftovers(root);
        reading.Wait(5000);
        code = exited ? child.ExitCode : null;
    }
    StopLeftovers(root);
    Directory.Delete(root, recursive: true);

    // A link killed mid-write leaves half a line.
    string[][] rows;
    lock (lines) rows = lines.Select(line => line.Split('\t')).ToArray();
    var survived = rows.Where(row => row is ["survived", _]).Select(row => row[1]).ToHashSet();
    bool Reported(string kind, string name) => rows.Any(row => row.Length == 3 && row[0] == kind && row[1] == name && row[2] == "true");
    var checks = new List<(string Name, bool Ok)>
    {
        ("the runner survived", survived.Contains("runner")),
        ("the stray-kill finished on its own (`dotnet run` and run.cs survived)", rows.Any(row => row is ["finished", "true"])),
    };
    for (var at = 0; at < depth; at++) checks.Add(($"link {at} survived (an ancestor with the path)", survived.Contains($"link {at}")));
    checks.Add(("the chain exited cleanly", code == 0));
    checks.AddRange(Strays(given, real).Keys.Select(name => ($"a stray was killed: {name}", Reported("killed", name))));
    checks.AddRange(Bystanders(real).Keys.Select(name => ($"a bystander was spared: {name}", Reported("spared", name))));
    foreach (var (name, ok) in checks) Console.WriteLine($"{(ok ? "ok    " : "FAILED")}  {name}");
    var failed = checks.Count(check => !check.Ok);
    Console.WriteLine(failed == 0 ? $"{checks.Count} of {checks.Count} passed on {platform}" : $"{failed} of {checks.Count} failed on {platform}");
    return failed == 0 ? 0 : 1;
}

// The folder's real path (a temp folder can itself be under a symbolic link, as macOS's is): each part followed in turn.
static string Real(string path)
{
    var parts = Path.GetFullPath(path).Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
    var at = Path.GetPathRoot(Path.GetFullPath(path))!;
    foreach (var part in parts)
    {
        at = Path.Combine(at, part);
        var target = new DirectoryInfo(at).ResolveLinkTarget(true);
        if (target is not null) at = target.FullName;
    }
    return at;
}
