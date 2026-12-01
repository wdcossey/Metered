# Opens the real desktop sample window and uses it with real mouse and keyboard input, and touch through Windows'
# touch injection. Checks what it can, saves a frame of every page, and exits 1 if a check fails. See README.md here.
#
# It takes over the cursor and focus for a few seconds a page, so ask before running it on someone's PC (PROCESS §2),
# and run it through the desktop lease. Windows only, by nature: Win32 input, UI Automation and the screen. PowerShell 7
# or Windows PowerShell 5.1:
#   pwsh -NoProfile -File tools/real-window/drive.ps1
#   powershell -ExecutionPolicy Bypass -File tools\real-window\drive.ps1
#
# Ported from Cornflower's tools/real-window/drive.ps1 (wdcossey/CornflowerUI), which came from Avonic's: the window,
# the input, touch, the pixel reads, the frames, the every-page loop and -Only. The sections after the loop are
# Metered's. The pure helpers are in helpers.ps1, which selftest.ps1 checks.
param(
    # The build to run, as tools/android/run.ps1 takes it. A Debug build also has the cost line to check.
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    # Run the build as it is, without building it first. A stale build runs the old code, and its failures
    # look like the new code's.
    [switch]$NoBuild,
    # A sample built elsewhere and copied here (remote.ps1 publishes one on Linux and copies it to a Windows machine): the
    # path to its Metered.Sample.Desktop.exe, run as it is, with no build. -Configuration says which build it is.
    [string]$Exe = '',
    # Where the frames go. By default a new folder for each run, so that an old frame can't pass for a new one.
    [string]$Out = (Join-Path ([IO.Path]::GetTempPath()) ('metered-real-window\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))),
    # Runs only the sections whose title is like one of these, comma-separated, such as 'switch*,radio*', to
    # work on them. The whole run is the gate.
    [string[]]$Only = '*'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'helpers.ps1')
# From a PowerShell prompt, -Only a*,b* comes as an array; through -File, as one string. Either way, one comma list.
$Only = $Only -join ','
function Step([string]$text) { Write-Host "-- $text" }

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$project = Join-Path $repo 'samples\Metered.Sample.Desktop'
$debugBuild = $Configuration -eq 'Debug'

$builtElsewhere = [bool]$Exe
if ($builtElsewhere) {
    if (-not (Test-Path $Exe)) { throw "No sample at $Exe." }
    $Exe = (Resolve-Path $Exe).Path
} else {
    $Exe = Join-Path $project "bin\$Configuration\net10.0\Metered.Sample.Desktop.exe"
}

if (-not $builtElsewhere -and -not $NoBuild) {
    # A sample left open locks its files, and the build would fail with only MSBuild's copy errors to say why.
    $open = @(Get-Process -Name 'Metered.Sample.Desktop' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -and ($_.Path -ieq $Exe) })
    if ($open.Count) {
        throw "The $Configuration sample is open (process $($open[0].Id)), which locks its files. Close it, or pass -NoBuild."
    }
    Step "Building the $Configuration desktop sample"
    # From the repo, so that its global.json picks the SDK. 'Continue', as Windows PowerShell 5.1 turns a line
    # dotnet writes to a redirected stderr into a stopping error; the exit code is what counts.
    Push-Location $repo
    $ErrorActionPreference = 'Continue'
    try {
        & dotnet build $project -c $Configuration -nologo -v q
        $built = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = 'Stop'
        Pop-Location
    }
    if ($built -ne 0) { throw "dotnet build failed ($built)." }
    if (-not (Test-Path $Exe)) {
        throw "Built, but there's no sample at $Exe. Has the sample's target framework or output path changed?"
    }
} elseif (-not (Test-Path $Exe)) {
    throw "No sample at $Exe. Build it, or leave out -NoBuild."
}
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$stdout = Join-Path $Out 'stdout.txt'
# The run's own report, every line it prints from the sample's start, so a failure can be read after the run however much
# of its output a terminal or a tool kept (#136). Started just before the try whose finally closes it.
$report = Join-Path $Out 'report.txt'

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class RealInput {
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
  public static int[] Cursor() { PT p; GetCursorPos(out p); return new[] { p.x, p.y }; }
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, uint x, uint y, uint d, IntPtr e);
  [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
  public static void Down() { mouse_event(2, 0, 0, 0, IntPtr.Zero); }
  public static void Up() { mouse_event(4, 0, 0, 0, IntPtr.Zero); }
  // The wheel (MOUSEEVENTF_WHEEL), in WHEEL_DELTA's 120 a notch: positive away from the user, which scrolls up.
  public static void Wheel(int delta) { mouse_event(0x0800, 0, 0, unchecked((uint)delta), IntPtr.Zero); }
  [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
  [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
  [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
  // Windows refuses SetForegroundWindow to a process that didn't receive the last input, as when the terminal that
  // started this is minimised and Explorer holds the focus. Sharing the front window's input state for the call lets
  // it through without sending any input to that window.
  public static bool Front(IntPtr h) {
    uint pid; uint them = GetWindowThreadProcessId(GetForegroundWindow(), out pid), me = GetCurrentThreadId();
    bool joined = them != 0 && them != me && AttachThreadInput(me, them, true);
    try { BringWindowToTop(h); return SetForegroundWindow(h); }
    finally { if (joined) AttachThreadInput(me, them, false); }
  }

  // Touch, through InjectTouchInput: one contact, with no feedback drawn (TOUCH_FEEDBACK_NONE), so frames show only the app.
  [StructLayout(LayoutKind.Sequential)] public struct PT { public int x, y; }
  [StructLayout(LayoutKind.Sequential)] struct RC { public int l, t, r, b; }
  [StructLayout(LayoutKind.Sequential)] struct PI {
    public uint type, id, frame, flags; public IntPtr device, hwnd;
    public PT px, him, pxRaw, himRaw; public uint time, history; public int data; public uint keys;
    public ulong perf; public int change; }
  [StructLayout(LayoutKind.Sequential)] struct TI { public PI p; public uint tf, mask; public RC c, cr; public uint orient, press; }
  [DllImport("user32.dll", SetLastError = true)] static extern bool InitializeTouchInjection(uint n, uint mode);
  [DllImport("user32.dll", SetLastError = true)] static extern bool InjectTouchInput(uint n, ref TI t);
  public static bool TouchInit() { return InitializeTouchInjection(1, 3); }
  // The pointer id has to be below the count given to InitializeTouchInjection.
  static void Send(int x, int y, uint flags) {
    var t = new TI();
    t.p.type = 2; t.p.id = 0; t.p.flags = flags; t.p.px.x = x; t.p.px.y = y;
    t.mask = 7; t.orient = 90; t.press = 32000;
    t.c.l = x - 2; t.c.r = x + 2; t.c.t = y - 2; t.c.b = y + 2;
    if (!InjectTouchInput(1, ref t)) throw new InvalidOperationException("Touch injection failed: " + Marshal.GetLastWin32Error());
  }
  public static void TouchDown(int x, int y) { Send(x, y, 0x10000 | 2 | 4); }
  public static void TouchMove(int x, int y) { Send(x, y, 0x20000 | 2 | 4); }
  public static void TouchUp(int x, int y) { Send(x, y, 0x40000); }

  // Enter held and let go on its own, so that the focus can move between its press and its release (#49): SendKeys
  // can only send a whole key.
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static void EnterDown() { keybd_event(0x0D, 0, 0, UIntPtr.Zero); }
  public static void EnterUp() { keybd_event(0x0D, 0, 2, UIntPtr.Zero); }
  // Any key by its virtual-key code, held and let go on its own: Escape, whose release is what closes a popover.
  public static void KeyDown(byte vk) { keybd_event(vk, 0, 0, UIntPtr.Zero); }
  public static void KeyUp(byte vk) { keybd_event(vk, 0, 2, UIntPtr.Zero); }
}
'@
# Under PowerShell 7, System.Drawing is a facade that forwards Bitmap to System.Drawing.Common.
$drawing = if ($PSVersionTable.PSEdition -eq 'Core') { 'System.Drawing.Common', 'System.Drawing.Primitives' } else { 'System.Drawing' }
Add-Type -ReferencedAssemblies $drawing @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Pixels {
  // How many of every other pixel differ between two regions of one size.
  public static int Differ(Bitmap a, Bitmap b) {
    if (a.Width != b.Width || a.Height != b.Height) throw new ArgumentException("The regions differ in size");
    var r = new Rectangle(0, 0, a.Width, a.Height);
    var da = a.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    var db = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    try {
      int n = 0;
      for (int y = 0; y < a.Height; y += 2)
        for (int x = 0; x < a.Width; x += 2)
          if (Marshal.ReadInt32(da.Scan0, y * da.Stride + x * 4) != Marshal.ReadInt32(db.Scan0, y * db.Stride + x * 4)) n++;
      return n;
    } finally { a.UnlockBits(da); b.UnlockBits(db); }
  }
}
'@
# Per-monitor aware (-4, PER_MONITOR_AWARE_V2), so that UI Automation's rectangles, the cursor and a touch are the screen's
# own pixels on any monitor, as the ready line's scaling is: system aware, a window on a monitor at another scale would be
# scaled by Windows and every Px would miss. A host that has set it already keeps its own; then system aware, as before.
if (-not [RealInput]::SetProcessDpiAwarenessContext([IntPtr]::new(-4))) { [void][RealInput]::SetProcessDPIAware() }
$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]
$SendKeys = [System.Windows.Forms.SendKeys]
$cursor = [System.Windows.Forms.Cursor]::Position
$script:failures = 0
$script:checks = 0
$script:sections = 0
# The page's render scaling, from its ready line: set by Open, read by Px.
$script:scale = 0

# From the screen, not PrintWindow, which offsets a window with no frame of its own by its invisible border.
# A region of the screen, which the caller disposes of, or hands to Changed as the region taken now.
function Region($x, $y, $wd, $ht) {
    $bmp = New-Object Drawing.Bitmap ([int]$wd), ([int]$ht)
    $g = [Drawing.Graphics]::FromImage($bmp)
    try { $g.CopyFromScreen([int]$x, [int]$y, 0, 0, $bmp.Size) } finally { $g.Dispose() }
    $bmp
}
# The region a control covers on the screen, as UI Automation reports it.
# Each read of the screen first makes sure the sample is in front, as a picture of another app's window would compare as
# well as one of the sample's: a baseline of the wrong window passes or fails checks falsely.
function Look($el) { Guard; $b = $el.Current.BoundingRectangle; Region $b.X $b.Y $b.Width $b.Height }
# The left half of it: an input's text, away from its trailing icon and the icon's focus ring.
function LeftHalf($el) { Guard; $b = $el.Current.BoundingRectangle; Region $b.X $b.Y ($b.Width / 2) $b.Height }
function Shot($name) {
    Guard
    $r = $win.Current.BoundingRectangle
    $bmp = Region $r.X $r.Y $r.Width $r.Height
    try { $bmp.Save((Join-Path $Out "$name.png")) } finally { $bmp.Dispose() }
}
# One pixel of the screen, as ARGB.
function Pixel($x, $y) {
    Guard
    $bmp = Region $x $y 1 1
    try { $bmp.GetPixel(0, 0).ToArgb() } finally { $bmp.Dispose() }
}
# How many of every other pixel differ between a region taken earlier, which the caller keeps, and one taken now, which this
# disposes of. A disposed bitmap's size reads as nothing in PowerShell, so a reused one would compare nothing and pass.
function Changed($before, $now) {
    try { [Pixels]::Differ($before, $now) } finally { $now.Dispose() }
}
function All($type) {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type
    $win.FindAll($TS::Descendants, $cond) | ForEach-Object { $_ }
}
# The first of $els whose name is $name, case and all, or nothing. $els is already found; what stops at the match is the
# reading of the names after it, each a call to UI Automation. A foreach that returns, not Select-Object -First, which
# stops the pipeline and so writes an error line in the report for each search (helpers.ps1's FirstOf, #182).
function FirstNamed($els, $name) { foreach ($el in $els) { if ($el.Current.Name -ceq $name) { return $el } } }
# By the exact name, case and all: a page's title is a name, not a pattern.
function Named($type, $name) { FirstNamed (All $type) $name }
# A control on the page by its x:Name, which Avalonia gives UI Automation as its AutomationId.
function ById($id) {
    $el = $win.FindFirst($TS::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id))
    if (-not $el) { throw "Nothing on the page has the AutomationId $id" }
    $el
}
# A container by its x:Name that isn't in UI Automation's control view, as a slider's root isn't (its thumbs are the
# controls, as Base Web's are): searched in the raw view. Only for a container whose bounds a section aims along; a
# control is found by ById, which would miss one left out of the control view, as it caught #56.
function RawById($id) {
    $el = RawFind $win (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id)
    if (-not $el) { throw "Nothing on the page, in the raw view either, has the AutomationId $id" }
    $el
}
# The first element under $root that meets a condition, in UI Automation's raw view, or nothing.
function RawFind($root, $cond) {
    $request = New-Object Windows.Automation.CacheRequest
    $request.TreeFilter = [Windows.Automation.Automation]::RawViewCondition
    $request.Push()
    try { $root.FindFirst($TS::Descendants, $cond) }
    finally { $request.Pop() }
}
# A part of a control's template by its Name, which Avalonia gives UI Automation as its AutomationId, inside the control,
# in the raw view: a textarea's Root, whose box is the one that resizes. selftest.ps1 finds the name in the themes.
function PartOf($el, $id) {
    $found = RawFind $el (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id)
    if (-not $found) { throw "$($el.Current.AutomationId) has no part $id inside it" }
    $found
}
# The shell's Debug footer, laid over the page's foot, is hidden by a press on it, which reaches nothing it covers
# (SampleShell's OnFooterTapped); so a control at the page's foot can be pressed. Nothing to do in Release, or once hidden.
function NoFooter {
    $footer = RawFind $win (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, 'Footer')
    if (-not $footer -or $footer.Current.IsOffscreen) { return }
    $f = $footer.Current.BoundingRectangle
    if ([double]::IsInfinity($f.Height) -or $f.Width -le 0 -or $f.Height -le 0) { return }
    ClickAt ([int]($f.X + $f.Width / 2)) ([int]($f.Y + $f.Height / 2))
    Away
    $f = $footer.Current.BoundingRectangle
    if (-not $footer.Current.IsOffscreen -and $f.Height -gt 0 -and -not [double]::IsInfinity($f.Height)) { throw 'The footer is still over the page after a press on it' }
}
# The page's scroll viewer: the first that UI Automation can scroll, as it holds every control on the page.
function PageScroller {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::IsScrollPatternAvailableProperty, $true
    $viewer = $win.FindFirst($TS::Descendants, $cond)
    if (-not $viewer) { throw 'The page has no scroll viewer UI Automation can scroll' }
    $viewer
}
# Scrolls the page's scroll viewer to its end through UI Automation's scroll pattern, which sends no input, so that a
# control below the fold can be pressed inside the window.
function ScrollToEnd {
    (PageScroller).GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern).SetScrollPercent(-1, 100)
    Start-Sleep -Milliseconds 400
}
# Scrolls the page through UI Automation's scroll pattern, as ScrollToEnd does, just far enough to show a control wholly in
# its view, $margin view px from its edge (helpers.ps1's ScrollBy and ScrollPercentFor); fails if it still doesn't show.
# A control's bounds are its whole box, scrolled out of view or not, so its top and bottom say how far.
function Reveal($el, $margin = 4) {
    NoFooter
    $viewer = PageScroller
    $scroll = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
    $v = $viewer.Current.BoundingRectangle
    $b = $el.Current.BoundingRectangle
    $by = ScrollBy $b.Y $b.Bottom $v.Y $v.Bottom (Px $margin)
    if ($by) {
        $scroll.SetScrollPercent(-1, (ScrollPercentFor $scroll.Current.VerticalScrollPercent $scroll.Current.VerticalViewSize $v.Height $by))
        Start-Sleep -Milliseconds 400
        $b = $el.Current.BoundingRectangle
    }
    if (-not (Wholly $b.Y $b.Bottom $v.Y $v.Bottom)) { throw "$($el.Current.AutomationId) doesn't show wholly in the page's view ($b in $v), so it can't be pressed" }
}
# The scroll viewer inside a control, as a textarea's text scroller, by UI Automation's scroll pattern: searched in the raw
# view, as RawById does, since a template's part may be left out of the control view. Its pattern, read live by .Current.
function ScrollerIn($el) {
    $found = RawFind $el (New-Object Windows.Automation.PropertyCondition $AE::IsScrollPatternAvailableProperty, $true)
    if (-not $found) { throw "$($el.Current.AutomationId) has no scroller inside it that UI Automation can read" }
    $found.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
}
# A TextBlock on the page that a section reads, by its x:Name: UI Automation's name for it is its text, read live from
# .Current.Name. ById by another name, so that selftest.ps1 can tell the two apart; a section finds it once, as a search
# of the whole tree takes long enough to shift a timed read.
function ReadOut($id) { ById $id }
# A part of a control's template, inside it, by its type and its name to UI Automation: an input's clear icon and its mask
# toggle, named by BaseInput's labels (Base Web's aria-labels), which selftest.ps1 finds in Metered.Controls. Find it again
# once it has been hidden: a part shown again may be a new element.
function Inner($el, $type, $name) {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type
    $found = FirstNamed ($el.FindAll($TS::Descendants, $cond)) $name
    if (-not $found) { throw "$($el.Current.AutomationId) has no $name inside it" }
    $found
}
# An input's or a textarea's text, through UI Automation's value pattern (Avalonia's text box is an edit with its value).
# Whether a control's name to UI Automation is a label, case and all: as Inner's, one of Metered.Controls' (selftest.ps1).
function Labelled($el, $name) { $el.Current.Name -ceq $name }
function TextOf($el) { "$($el.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value)" }
function Texts { (All $CT::Text | ForEach-Object { $_.Current.Name } | Where-Object { $_ }) }
function FirstText($like) { FirstOf @(Texts | Where-Object { $_ -like $like }) }
# A scroll bar's own buttons, which have no size at its ends and aren't the app's.
$scrollParts = 'Line up', 'Page up', 'Page down', 'Line down', 'Line left', 'Page left', 'Page right', 'Line right'
function AppButtons { All $CT::Button | Where-Object { $_.Current.Name -and $_.Current.Name -notin $scrollParts } }
# The list's buttons: the bar's Light/Dark switch is a button too, and is no page.
function PageLinks { AppButtons | Where-Object { $_.Current.AutomationId -cne 'Variant' } }
# A checkbox's or a switch's state through UI Automation's toggle pattern: On, Off, or Indeterminate.
function Toggled($el) { "$($el.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState)" }
# Throws rather than aim at the corner of the screen, where a click could land in someone's app.
function Centre($el) {
    if (-not $el) { throw 'Nothing to aim at: the element was not found' }
    $b = $el.Current.BoundingRectangle
    if ([double]::IsInfinity($b.Width) -or [double]::IsInfinity($b.Height) -or [double]::IsNaN($b.Width) -or $b.Width -le 0 -or $b.Height -le 0) { throw "Nothing to aim at: $($el.Current.Name) has no size" }
    [int]($b.X + $b.Width / 2), [int]($b.Y + $b.Height / 2)
}
# On a labelled control's mark (a checkbox's box, a radio's ring, a switch's track), which is at its start, on the first
# line: $in view px in from its left, and half a line down or its middle, whichever is higher. The root is a flex row
# whose empty end takes no input, so its middle can miss.
function Mark($el, $in = 14) {
    $null = Centre $el
    $b = $el.Current.BoundingRectangle
    [int]($b.X + (Px $in)), [int]($b.Y + [math]::Min($b.Height / 2, (Px 14)))
}
# View pixels to the screen's, at the open page's scaling.
function Px($dip) {
    if (-not $script:scale) { throw 'No scaling yet: open a page first' }
    [int][math]::Round($dip * $script:scale)
}
# Windows lets a process that isn't in front only ask, so it also asks through UI Automation, which the app itself acts on.
function Fore {
    # Front shares the front window's input state for the call, so it works with the terminal minimised (RealInput).
    [void][RealInput]::Front($p.MainWindowHandle)
    if ($win -and [RealInput]::GetForegroundWindow() -ne $p.MainWindowHandle) { try { $win.SetFocus() } catch { } }
    Start-Sleep -Milliseconds 150
}
# Called before any input, so that nothing lands in another app if something else takes the focus.
function Guard {
    # A few tries: just after it starts, Windows can be slow to bring the sample forward.
    for ($try = 0; $try -lt 5 -and [RealInput]::GetForegroundWindow() -ne $p.MainWindowHandle; $try++) { Fore }
    $front = [RealInput]::GetForegroundWindow()
    if ($front -ne $p.MainWindowHandle) {
        $owner = 0; [void][RealInput]::GetWindowThreadProcessId($front, [ref]$owner)
        $name = try { (Get-Process -Id $owner).ProcessName } catch { "process $owner" }
        throw "The sample is not in front ($name is), so no input was sent"
    }
}
# Refuses a point outside the window, such as a button below the fold of a long list, which would land in whatever is under it.
function InWindow($x, $y) { $w = $win.Current.BoundingRectangle; Inside $w.X $w.Y $w.Right $w.Bottom $x $y }
# Throws rather than send input to a point outside the sample's window, where it would land in another app.
function Within($x, $y) { if (-not (InWindow $x $y)) { throw "$x, $y is outside the window, so no input was sent" } }
# Where a press may go once the sample holds it, and Windows still takes a touch: anywhere on the screens.
function OnScreen($x, $y) {
    if (-not [System.Windows.Forms.SystemInformation]::VirtualScreen.Contains([int]$x, [int]$y)) { throw "$x, $y is off the screen, so no input was sent" }
}
# The cursor to the window's top left corner, in the bar, off every control the sections use.
function Away { Guard; $r = $win.Current.BoundingRectangle; [void][RealInput]::SetCursorPos(([int]$r.X + 4), ([int]$r.Y + 4)); Start-Sleep -Milliseconds 250 }
function Key($text, $ms = 400) { Guard; $SendKeys::SendWait($text); Start-Sleep -Milliseconds $ms }
function Press { Guard; $script:held = $true; [RealInput]::Down() }
function Release { [RealInput]::Up(); $script:held = $false }
# Lets go of whatever an exception left held, on the user's desktop as well as in the sample: a touch is lifted where it
# last was, as Windows refuses a lift anywhere else.
function LetGo {
    if ($script:held) { Release }
    if ($script:enterHeld) { $script:enterHeld = $false; try { [RealInput]::EnterUp() } catch { } }
    if ($script:keyHeld) { $vk = $script:keyHeld; $script:keyHeld = 0; try { [RealInput]::KeyUp($vk) } catch { } }
    if ($script:touching) {
        $script:touching = $false
        try { [RealInput]::TouchUp($script:touchX, $script:touchY) } catch { }
    }
}
function TouchDown($x, $y) {
    if (-not $script:touch) { throw 'Touch injection did not start on this PC (InitializeTouchInjection failed), so no touch was sent' }
    Guard; Within $x $y; $script:touching = $true; $script:touchX = $x; $script:touchY = $y; [RealInput]::TouchDown($x, $y)
}
function TouchMove($x, $y) { OnScreen $x $y; [RealInput]::TouchMove($x, $y); $script:touchX = $x; $script:touchY = $y }
function TouchUp { [RealInput]::TouchUp($script:touchX, $script:touchY); $script:touching = $false }
# A touch held still for a while, reported every 50 ms as a digitiser does, so the app sees pointer events all along.
function Hold($ms) {
    $until = (Get-Date).AddMilliseconds($ms)
    while ((Get-Date) -lt $until) { Start-Sleep -Milliseconds 50; TouchMove $script:touchX $script:touchY }
}
function Tap($x, $y) {
    TouchDown $x $y; Start-Sleep -Milliseconds 40
    TouchMove $x $y; Start-Sleep -Milliseconds 40
    TouchUp; Start-Sleep -Milliseconds 400
}
# A touch slid to a point in steps, reported every $ms, as a finger moves. From Cornflower's.
function Slide($x, $y, $steps = 10, $ms = 16) {
    foreach ($at in DragPath $script:touchX $script:touchY ($x - $script:touchX) ($y - $script:touchY) $steps) {
        Start-Sleep -Milliseconds $ms; TouchMove $at.X $at.Y
    }
}
# A drag in any direction, in screen pixels, by touch and by the mouse. From Cornflower's. A touch drag may be held still
# for $still ms at its end before the lift, so that it ends with no speed for a scroller's inertia to carry on.
function TouchDrag($x, $y, $dx, $dy, $steps = 15, $ms = 16, $still = 0) {
    # Windows refuses a touch off the screen (87) partway through.
    OnScreen ($x + $dx) ($y + $dy)
    TouchDown $x $y
    Slide ($x + $dx) ($y + $dy) $steps $ms
    if ($still) { Hold $still }
    TouchUp
}
function MouseDrag($x, $y, $dx, $dy, $steps = 15, $ms = 16) {
    Guard
    Within $x $y; OnScreen ($x + $dx) ($y + $dy)
    [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    Press
    foreach ($at in DragPath $x $y $dx $dy $steps) { Start-Sleep -Milliseconds $ms; [void][RealInput]::SetCursorPos($at.X, $at.Y) }
    Start-Sleep -Milliseconds 60
    Release
}
function ClickAt($x, $y) {
    Within $x $y
    Guard
    [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    Press; Start-Sleep -Milliseconds 50; Release; Start-Sleep -Milliseconds 600
}
function Click($el) { $x, $y = Centre $el; ClickAt $x $y }
# The wheel turned $notches over a point: positive towards the user, which scrolls down, as a page's end is below.
function Wheel($x, $y, $notches) {
    Within $x $y
    Guard
    [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120
    [RealInput]::Wheel(-120 * $notches); Start-Sleep -Milliseconds 500
}
# A tap and a click on a labelled control's mark (Mark).
function TapMark($el, $in = 14) { $x, $y = Mark $el $in; Tap $x $y }
function ClickMark($el, $in = 14) { $x, $y = Mark $el $in; ClickAt $x $y }
function IsFocused($el) { $f = $AE::FocusedElement; [bool]($f -and $el -and [Windows.Automation.Automation]::Compare($f, $el)) }
function Invoke-Element($el) { $el.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 600 }
# What a page reports comes after layout, so it can take a moment.
function WaitForText($like, $seconds = 5) {
    $until = (Get-Date).AddSeconds($seconds)
    do {
        $found = FirstText $like
        if ($found) { return $found }
        Start-Sleep -Milliseconds 100
    } while ((Get-Date) -lt $until)
}

# The cursor put on a point, with no wait after, for a check timed from it: a hover's delay.
function MoveTo($x, $y) { Within $x $y; Guard; [void][RealInput]::SetCursorPos($x, $y) }
# The cursor to the window's top left corner, as Away, with no wait after: a mouse leaving, timed from it.
function Off { Guard; $r = $win.Current.BoundingRectangle; [void][RealInput]::SetCursorPos(([int]$r.X + 4), ([int]$r.Y + 4)) }
# A click with no wait after it, for a check that samples what follows it: a highlight's slide.
function ClickNow($x, $y) { Within $x $y; Guard; [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 120; Press; Start-Sleep -Milliseconds 50; Release }
# A key pressed and held, by its virtual-key code, until LetKeyGo: what its press does can be read before its release. Escape
# closes a popover on its release (layers-manager.js's onKeyUp). LetGo lets go of it after an error.
$VkEscape = 0x1B
function HoldKey([byte]$vk) { Guard; $script:keyHeld = $vk; [RealInput]::KeyDown($vk); Start-Sleep -Milliseconds 300 }
function LetKeyGo { $vk = $script:keyHeld; $script:keyHeld = 0; [RealInput]::KeyUp($vk); Start-Sleep -Milliseconds 400 }
# A rectangle of the screen as it was read earlier from UI Automation, read again now: the same place, whatever is there.
function RegionAt($r) { Guard; Region $r.X $r.Y $r.Width $r.Height }
# The shell's bar, all its width, and what is drawn over it: a popover that followed its anchor under the bar would be drawn
# there (Popover's known difference 3). Read with the cursor where Away and Off leave it, in the corner, on no button.
function Bar { Guard; $r = $win.Current.BoundingRectangle; Region $r.X $r.Y $r.Width (Px $BarHeight) }
# An element's help text, which a tooltip popover gives its anchor while it is open (popover.js's aria-describedby).
function HelpOf($el) { "$($el.Current.HelpText)" }
# Whether an element is on the screen to UI Automation: there still, not off the screen, with a size. One that has gone
# (a closed popover's content) reads as not.
function Seen($el) {
    if (-not $el) { return $false }
    try { $b = $el.Current.BoundingRectangle; (-not $el.Current.IsOffscreen) -and $b.Width -gt 0 -and $b.Height -gt 0 -and -not [double]::IsInfinity($b.Width) }
    catch { $false }
}
# Every element of a type inside a control, in UI Automation's control view, in order: a menu's options, a tab list's tabs.
function ItemsIn($el, $type) {
    $cond = New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type
    $el.FindAll($TS::Descendants, $cond) | ForEach-Object { $_ }
}
# The first element of a type with a name, case and all, inside a control: searched under it in the raw view, else among
# the window's (a whole-tree search) for one whose middle is inside the control's box. Under a control that holds a popup
# (a Popover, a Tooltip, a Select), a control-view search from it came back empty or partial on a real window (the first
# run of #193), though the window's own searches found the same elements; a popup's host has two parents
# (docs/avalonia-issues.md, 4). Nothing, if neither finds it.
function InsideOf($el, $type, $name) {
    $cond = New-Object Windows.Automation.AndCondition (New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $type), (New-Object Windows.Automation.PropertyCondition $AE::NameProperty, $name)
    $found = FirstOf @(RawAll $el $cond | Where-Object { $_.Current.Name -ceq $name })
    if ($found) { return $found }
    FirstOf @(InBox $el $type | Where-Object { $_.Current.Name -ceq $name })
}
# The window's elements of a type whose middle is inside a control's box, in the control view, in order: a select's tags.
function InBox($el, $type) {
    $b = $el.Current.BoundingRectangle
    All $type | Where-Object { $c = $_.Current.BoundingRectangle; Inside ($b.X - 1) ($b.Y - 1) ($b.Right + 1) ($b.Bottom + 1) ($c.X + $c.Width / 2) ($c.Y + $c.Height / 2) }
}
# One by its name inside the control a section found, where its page has others of the name: a menu's option, a tab, a
# popover's anchor. selftest.ps1 finds the name on the section's page.
function Among($el, $type, $name) {
    $found = InsideOf $el $type $name
    if (-not $found) { throw "$($el.Current.AutomationId) has no $name inside it" }
    $found
}
# Once each, as a popup's content can be listed twice (docs/avalonia-issues.md, 4): by UI Automation's runtime id.
function Unique {
    $had = @{}
    foreach ($el in $input) { $id = ($el.GetRuntimeId() -join '.'); if (-not $had.ContainsKey($id)) { $had[$id] = $true; $el } }
}
# Every element under $root that meets a condition, in UI Automation's raw view.
function RawAll($root, $cond) {
    $request = New-Object Windows.Automation.CacheRequest
    $request.TreeFilter = [Windows.Automation.Automation]::RawViewCondition
    $request.Push()
    try { $root.FindAll($TS::Descendants, $cond) | ForEach-Object { $_ } }
    finally { $request.Pop() }
}
# Of the elements on the screen, the one closest to $to, by their middles; or nothing.
function Closest($els, $to) {
    $tx, $ty = Centre $to
    FirstOf @($els | Where-Object { Seen $_ } | Sort-Object { $b = $_.Current.BoundingRectangle; Apart ($b.X + $b.Width / 2) ($b.Y + $b.Height / 2) $tx $ty })
}
# Of the window's elements of a type with a name, the one closest to $to: a popover's text, among others' of the same text.
# selftest.ps1 finds the name on the section's page.
function Nearest($type, $name, $to) { Closest @(All $type | Where-Object { $_.Current.Name -ceq $name }) $to }
# Of the window's template parts with a name, in the raw view, the one closest to $to: a popover's Body, beside its anchor.
# selftest.ps1 finds the name in a control's template.
function PartNear($id, $to) {
    $found = Closest @(RawAll $win (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, $id)) $to
    if (-not $found) { throw "No $id is on the screen near $($to.Current.Name)" }
    $found
}
# Whether an option or a tab is selected to UI Automation: a menu's option while it is highlighted and the menu focused
# (aria-selected), a tab while it is the active one. Nothing there reads as not.
function Picked($el) {
    try { [bool]$el.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected } catch { $false }
}
# A select's combo box's state: Expanded while its dropdown is open, Collapsed while it isn't.
function Expanded($el) { "$($el.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern).Current.ExpandCollapseState)" }
# A point on the page with nothing on it, for a press outside: in its 16 view px left margin (every sample page's StackPanel
# has it), 40 view px from the view's top or its foot, whichever $avoid (an open popover's body) doesn't reach. NoFooter
# first, as the footer covers the foot.
function Blank($avoid) {
    $v = (PageScroller).Current.BoundingRectangle
    $x = [int]($v.X + (Px 6))
    $a = if ($avoid) { $avoid.Current.BoundingRectangle } else { $null }
    foreach ($y in @([int]($v.Bottom - (Px 40)), [int]($v.Y + (Px 40)))) {
        if (-not $a -or $y -lt $a.Y - (Px 4) -or $y -gt $a.Bottom + (Px 4)) { return $x, $y }
    }
    throw "No blank place in the page's margin: $($avoid.Current.Name) reaches from its top to its foot"
}
# The sample's standard output, which the app is still writing to.
function ReadyLines {
    try {
        $stream = [IO.File]::Open($stdout, 'Open', 'Read', 'ReadWrite')
        # Only whole lines: the last, without its line break yet, may still be being written.
        try { $reader = New-Object IO.StreamReader $stream; @(WholeLines $reader.ReadToEnd() | Where-Object { $_ -like 'METERED ready*' }) }
        finally { $stream.Dispose() }
    }
    catch { @() }
}
# The next ready line after the $seen-th: the shell writes one for each page it opens, once the page has drawn. Its
# fields are read by helpers.ps1's PageOf, ScalingOf and TitleOf.
function WaitForReady($seen, $seconds = 5) {
    $until = (Get-Date).AddSeconds($seconds)
    do {
        $lines = @(ReadyLines)
        if ($lines.Count -gt $seen) { return $lines[$seen] }
        Start-Sleep -Milliseconds 100
    } while ((Get-Date) -lt $until)
}
# The list: the bar's title is the shell's own (SampleShell.IndexTitle), and Back is hidden.
function OnIndex { [bool](Named $CT::Text 'Metered') -and -not (Named $CT::Button 'Back') }
function Index { $back = Named $CT::Button 'Back'; if ($back) { Invoke-Element $back } }
# Opens a page afresh, from the list, and takes its scaling from its ready line, which it keeps in $script:ready.
function Open($title) {
    Index
    $link = Named $CT::Button $title
    if (-not $link) { throw "$title isn't on the list" }
    $seen = @(ReadyLines).Count
    Invoke-Element $link
    $line = WaitForReady $seen
    if (-not $line) { throw "$title wrote no ready line" }
    if ($line -notmatch 'scaling=[\d.]+ ') { throw "$title's ready line has no scaling, so nothing can be aimed: $line" }
    $script:ready = $line
    $script:scale = ScalingOf $line
    Away
}
function Section($title, [scriptblock]$body) {
    if (-not (Selected $title $Only)) { return }
    $script:sections++
    $script:section = $title
    "== $title"
    try { & $body }
    # Counted as a check, so the summary's count of checks includes it and lists it again.
    catch { LetGo; Check "the section stopped: $($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false }
    finally { $script:section = $null }
    if ($p.HasExited) { throw "The app exited during $title, with code $($p.ExitCode)" }
}

Start-Transcript -Path $report -Force | Out-Null
$p = Start-Process $Exe -PassThru -RedirectStandardOutput $stdout
# A process from Start-Process -PassThru reports no ExitCode unless its handle was opened while it ran.
$null = $p.Handle
try {
    $win = $null
    for ($i = 0; $i -lt 40 -and -not $win; $i++) {
        Start-Sleep -Milliseconds 500
        $p.Refresh()
        if ($p.MainWindowHandle -ne 0) { $win = $AE::FromHandle($p.MainWindowHandle) }
    }
    if (-not $win) { throw 'The window never appeared' }
    Fore
    Start-Sleep -Milliseconds 500
    $r = $win.Current.BoundingRectangle
    $area = [System.Windows.Forms.Screen]::FromHandle($p.MainWindowHandle).WorkingArea
    if ($r.Bottom -gt $area.Bottom -or $r.Right -gt $area.Right -or $r.Y -lt $area.Y -or $r.X -lt $area.X) {
        throw "The window ($r) doesn't fit on the screen ($area), so clicks would miss and frames would be cut off. Move it, or if it's taller than the screen, lower the display scale."
    }
    # Before starting injection, which adds a contact of its own.
    $contacts = [RealInput]::GetSystemMetrics(95)
    $script:touch = [RealInput]::TouchInit()
    "$Exe"
    "window $($r.Width) x $($r.Height) on the screen, frames in $Out"
    "touch hardware contacts $contacts, touch injection $($script:touch)"
    $titles = @(PageLinks | ForEach-Object { $_.Current.Name })
    Shot 'index'
    Check 'the list has a page' ($titles.Count -gt 0)

    Section 'Every page on the list: a click opens it and Back leaves it' {
        foreach ($title in $titles) {
          # Each page on its own, so that one that throws is a failure of its own and the pages after it still run.
          try {
            Index
            $link = Named $CT::Button $title
            $x, $y = Centre $link
            $seen = @(ReadyLines).Count
            # A list longer than the window: what's below the fold is opened through UI Automation instead.
            if (InWindow $x $y) { Click $link } else { "        $title is below the fold: opened through UI Automation"; Invoke-Element $link }
            Check "a click on '$title' opens it" ([bool](Named $CT::Button 'Back'))
            # The shell times every page and writes its ready line, with no code in the page.
            $ready = WaitForReady $seen
            Check "$title reports ready, under its title" ((TitleOf $ready) -ceq $title) "$ready"
            if ($ready) { $script:scale = ScalingOf $ready }
            Away
            Shot $title
            # A control with no size is invisible, as Avonic's fixed slot's button once was.
            # Buttons, and the ButtonGroup's pills, which a group gives the check box or radio button type.
            $empty = @(@(AppButtons) + @(All $CT::CheckBox) + @(All $CT::RadioButton) | Where-Object {
                $b = $_.Current.BoundingRectangle
                [double]::IsInfinity($b.Width) -or [double]::IsInfinity($b.Height) -or $b.Width -eq 0 -or $b.Height -eq 0
            } | ForEach-Object { $_.Current.Name })
            Check "$title has no button, check box or radio without a size" ($empty.Count -eq 0) ($empty -join ', ')
            if ($debugBuild) {
                # The shell's Debug line, in its footer over the page's foot (PerformanceMonitor): '<title>: <ms> ms, <elements> elements, ...'.
                $line = WaitForText "$(Literal $title): * ms, *"
                Check "$title shows its cost in the footer" ([bool]$line) ''
                if ($line) { "        $line" }
            }
            Click (Named $CT::Button 'Back')
            Check "Back from '$title' shows the list" (OnIndex)
          }
          catch { LetGo; Check "'$title' could be opened and left" $false "$($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" }
        }
    }

    Section "The page opens at the phone's view, under the bar, to the pixel" {
        Open 'Theme'
        $line = $script:ready
        "        $line"
        $w, $h = PageOf $line
        $scaling = ScalingOf $line
        Check 'the ready line is the Theme page''s' ((TitleOf $line) -ceq 'Theme') "$line"
        Check "the page is $WindowWidth x $($WindowHeight - $BarHeight): the window's $WindowWidth x $WindowHeight less the bar's $BarHeight" (
            (WithinAPixel $w $WindowWidth $scaling) -and (WithinAPixel $h ($WindowHeight - $BarHeight) $scaling)) "$line"
    }

    Section 'Alt+Left goes back' {
        Open 'Theme'
        Key '%{LEFT}'
        Check 'Alt+Left on a page shows the list' (OnIndex)
    }

    # The bar's switch sets the window's theme variant: its label names the other, and the page's background follows.
    Section 'Light and Dark: the bar''s switch' {
        Open 'Theme'
        Index
        $variant = ById 'Variant'
        $wr = $win.Current.BoundingRectangle
        # Low in the list's left margin, below its last page: the background, and nothing drawn on it.
        $bx = [int]$wr.X + (Px 6); $by = [int]$wr.Bottom - (Px 12)
        $light = Pixel $bx $by
        Check 'the switch offers Dark while the window is light' ($variant.Current.Name -ceq 'Dark') $variant.Current.Name
        Click $variant
        Away
        Start-Sleep -Milliseconds 300
        $dark = Pixel $bx $by
        Shot 'index-dark'
        Check 'a click turns it to Light' ($variant.Current.Name -ceq 'Light') $variant.Current.Name
        Check 'and the background changes' ($dark -ne $light) ('{0:X8} against {1:X8}' -f $dark, $light)
        Click $variant
        Away
        Start-Sleep -Milliseconds 300
        $back = Pixel $bx $by
        Check 'a second click turns it back to Dark' ($variant.Current.Name -ceq 'Dark') $variant.Current.Name
        Check 'and the background is as it was' ($back -eq $light) ('{0:X8} against {1:X8}' -f $back, $light)
    }

    # Base Web's Button: :hover from the mouse, :active from any press. Avalonia's Win32 backend gives an injected touch
    # as a touch pointer; whether a tap leaves :pointerover behind (a hover stuck on a phone) is what the last check reads.
    Section 'button: the mouse hovers it, a held touch presses it, a tap leaves nothing drawn' {
        Open 'Button'
        $primary = Named $CT::Button 'Primary'
        $x, $y = Centre $primary
        $rest = Look $primary
        try {
            Guard
            Within $x $y; [void][RealInput]::SetCursorPos($x, $y); Start-Sleep -Milliseconds 400
            $hovered = Changed $rest (Look $primary)
            Shot 'button-hovered'
            Check 'the mouse over Primary draws its hover' ($hovered -gt $Moved) "$hovered sampled pixels differ"
            Away
            # The Button's 200 ms background transition (Button.Parts.g.axaml, from Base Web's), with room to spare.
            Start-Sleep -Milliseconds 300
            $left = Changed $rest (Look $primary)
            Check 'and it goes when the mouse leaves' ($left -lt $Same) "$left sampled pixels differ"

            TouchDown $x $y
            Hold 300
            $pressed = Changed $rest (Look $primary)
            Shot 'button-touch-held'
            TouchUp
            Start-Sleep -Milliseconds 600
            Check 'a held touch draws it pressed' ($pressed -gt $Moved) "$pressed sampled pixels differ"
            $afterTap = Changed $rest (Look $primary)
            $at = [RealInput]::Cursor()
            $pb = $primary.Current.BoundingRectangle
            $verdict = TapVerdict $hovered $afterTap (Inside $pb.X $pb.Y $pb.Right $pb.Bottom $at[0] $at[1])
            "        after the touch is lifted, Primary is $verdict ($afterTap sampled pixels differ from its rest; the cursor at $($at[0]), $($at[1]))"
            # Windows moves the cursor to a touch it injects, which hovers the button as a mouse would; then the frames can't
            # tell a hover stuck by the touch from the mouse's, and only a phone can (tools/android). Counted only when it
            # settles, so a run never reads as having shown what it couldn't.
            if ($verdict -in 'at rest', 'left drawn') { Check 'a touch, once lifted, leaves no hover or press drawn' ($verdict -eq 'at rest') $verdict }
            else { "        not counted: whether a lifted touch leaves a hover can't be told on this PC" }
        }
        finally { $rest.Dispose() }
    }

    Section 'button: Click to load shows the spinner, then ends' {
        Open 'Button'
        $loading = ById 'Loading'
        $rest = Look $loading
        try {
            Click $loading
            $first = Look $loading
            try {
                Start-Sleep -Milliseconds 250
                $turned = Changed $first (Look $loading)
            }
            finally { $first.Dispose() }
            Shot 'button-loading'
            Check 'a click shows the spinner, turning' ($turned -gt $Moved) "$turned sampled pixels differ in 250 ms"
            Away
            # ButtonPage.LoadingFor is 2 s, from the click.
            Start-Sleep -Milliseconds 2200
            $ended = Changed $rest (Look $loading)
            Check 'and after 2 s the button is drawn as it was' ($ended -lt $Same) "$ended sampled pixels differ"
        }
        finally { $rest.Dispose() }
    }

    # The checkbox group of pills: the page's line says the last click's index and the selection. A group in checkbox mode
    # gives each of its buttons UI Automation's check box type (ButtonGroup's ControlTypeOverride).
    Section 'buttongroup: taps and clicks on the checkbox group' {
        Open 'ButtonGroup'
        $clicked = ReadOut 'Clicked'
        function Said { $clicked.Current.Name }
        Check 'nothing is clicked yet' ((Said) -ceq 'Clicked: none') (Said)
        $tx, $ty = Centre (Named $CT::CheckBox 'Parking')
        Tap $tx $ty
        Check 'a tap on Parking selects it' (((After (Said) 'Clicked') -eq '1') -and ((After (Said) 'selected') -eq '1')) (Said)
        Click (Named $CT::CheckBox 'Pool')
        Check 'a click on Pool adds it' (((After (Said) 'Clicked') -eq '2') -and ((After (Said) 'selected') -eq '1, 2')) (Said)
        Tap $tx $ty
        Check 'a second tap on Parking takes it off' (((After (Said) 'Clicked') -eq '1') -and ((After (Said) 'selected') -eq '2')) (Said)
        Away
    }

    # checkbox-v2: the page's parent box follows its two children, and UI Automation reads indeterminate as mixed
    # (CheckboxAutomationPeer). Space, and an Enter pressed on it (#49), toggle the focused box; a held touch draws the
    # backplate's pressed tint (#49: kept, where Base Web shows none).
    Section 'checkbox: taps, the indeterminate parent, Space, Enter and the pressed tint' {
        Open 'Checkbox'
        $all = ById 'AllToppings'; $cheese = ById 'Cheese'; $olives = ById 'Olives'
        function States { "$(Toggled $all) / $(Toggled $cheese) / $(Toggled $olives)" }
        Check 'the parent starts indeterminate, as one child is checked' ((States) -ceq 'Indeterminate / On / Off') (States)
        TapMark $olives
        Check 'a tap on Olives checks it, and both children checked check the parent' ((States) -ceq 'On / On / On') (States)
        TapMark $all
        Check 'a tap on the parent clears both' ((States) -ceq 'Off / Off / Off') (States)
        ClickMark $cheese
        Check 'a click on Cheese checks it, and the parent is indeterminate again' ((States) -ceq 'Indeterminate / On / Off') (States)
        Check 'and focuses it' (IsFocused $cheese) "$($AE::FocusedElement.Current.Name)"
        Away
        Key ' '
        Check 'Space on it clears it' ((Toggled $cheese) -ceq 'Off') (States)
        Key '{ENTER}'
        Check 'an Enter on it checks it' ((Toggled $cheese) -ceq 'On') (States)

        $box = Named $CT::CheckBox 'Checkbox'
        $rest = Look $box
        try {
            $bx, $by = Mark $box
            TouchDown $bx $by
            Hold 300
            $tinted = Changed $rest (Look $box)
            Shot 'checkbox-touch-held'
            TouchUp
            Start-Sleep -Milliseconds 400
            Check 'a held touch draws the pressed tint' ($tinted -gt $Moved) "$tinted sampled pixels differ"
            Check 'and lifted, checks it' ((Toggled $box) -ceq 'On') (Toggled $box)
            TapMark $box
            Check 'a second tap clears it' ((Toggled $box) -ceq 'Off') (Toggled $box)
        }
        finally { $rest.Dispose() }
    }

    # radio-v2 in a RadioGroup: the page's line says the group's value. The mouse hovers a radio, and a held touch draws
    # the backplate's pressed tint (#49: kept); a tap selects, and the arrow keys move the selection, wrapping.
    Section 'radio: hover, the pressed tint, taps and the arrow keys' {
        Open 'Radio'
        $selected = ReadOut 'Selected'
        function Value { After $selected.Current.Name 'Selected' }
        Check 'the group starts on its second' ((Value) -eq '2') $selected.Current.Name
        $second = Named $CT::RadioButton 'Second'
        $rest = Look $second
        try {
            Guard
            $sx, $sy = Mark $second
            Within $sx $sy; [void][RealInput]::SetCursorPos($sx, $sy); Start-Sleep -Milliseconds 400
            $hovered = Changed $rest (Look $second)
            Check 'the mouse over a radio draws its hover' ($hovered -gt $Moved) "$hovered sampled pixels differ"
            Away
            TouchDown $sx $sy
            Hold 300
            $tinted = Changed $rest (Look $second)
            Shot 'radio-touch-held'
            TouchUp
            Start-Sleep -Milliseconds 400
            Check 'a held touch draws the pressed tint' ($tinted -gt $Moved) "$tinted sampled pixels differ"
            Check 'and the checked radio stays checked' ((Value) -eq '2') $selected.Current.Name
        }
        finally { $rest.Dispose() }

        TapMark (Named $CT::RadioButton 'Third')
        Check 'a tap on Third selects it' ((Value) -eq '3') $selected.Current.Name
        $first = Named $CT::RadioButton 'First'
        ClickMark $first
        Check 'a click on First selects it' ((Value) -eq '1') $selected.Current.Name
        Check 'and focuses it' (IsFocused $first) "$($AE::FocusedElement.Current.Name)"
        Away
        Key '{DOWN}'
        Check 'Down moves the selection to Second' ((Value) -eq '2') $selected.Current.Name
        Key '{UP}'
        Key '{UP}'
        Check 'Up from First wraps to Third' ((Value) -eq '3') $selected.Current.Name
    }

    # Base Web's switch: the page's line under the first says whether it is on. Touch, the mouse, Space and an Enter
    # pressed on it each toggle it, and a held touch draws the pressed tint (#68: Metered's, as the checkbox's and the radio's).
    Section 'switch: a tap, a click, Space, Enter and the pressed tint' {
        Open 'Switch'
        $basic = ById 'Basic'
        $state = ReadOut 'State'
        function State { $state.Current.Name }
        Check 'the first switch starts off' ((State) -ceq 'Off') (State)
        TapMark $basic 20
        Check 'a tap on its track turns it on' ((State) -ceq 'On') (State)
        Check 'and UI Automation reads it on' ((Toggled $basic) -ceq 'On') (Toggled $basic)
        ClickMark $basic 20
        Check 'a click turns it off' ((State) -ceq 'Off') (State)
        Check 'and focuses it' (IsFocused $basic) "$($AE::FocusedElement.Current.Name)"
        Away
        Key ' '
        Check 'Space on it turns it on' ((State) -ceq 'On') (State)
        Key '{ENTER}'
        Check 'an Enter on it turns it off' ((State) -ceq 'Off') (State)

        # #49: an Enter pressed on the next switch and let go once Basic has the focus is neither's: Basic stays off,
        # and the switch it was pressed on is as it was.
        $multiline = ById 'Multiline'
        $before = Toggled $multiline
        Key '{TAB}'
        Check 'Tab moves the focus to the next switch' (IsFocused $multiline) "$($AE::FocusedElement.Current.Name)"
        Guard; $script:enterHeld = $true; [RealInput]::EnterDown(); Start-Sleep -Milliseconds 200
        Key '+{TAB}'
        [RealInput]::EnterUp(); $script:enterHeld = $false; Start-Sleep -Milliseconds 400
        Check 'Shift+Tab with Enter held brings the focus back' (IsFocused $basic) "$($AE::FocusedElement.Current.Name)"
        Check 'an Enter pressed elsewhere and let go on it leaves it off' ((State) -ceq 'Off') (State)
        Check 'and leaves the switch it was pressed on as it was' ((Toggled $multiline) -ceq $before) (Toggled $multiline)

        # #68: a held touch draws the pressed tint, as on the checkbox and the radio (Metered's: Base Web's switch has none).
        # Tab takes the focus to the next switch, and two clicks bring it back to Basic by the pointer, off and with no
        # keyboard focus ring (set only as it gains focus), so that the picture at rest has none a touch could take away.
        Key '{TAB}'
        ClickMark $basic 20
        ClickMark $basic 20
        Check 'Tab away and two clicks leave it off, focused by the pointer' (((State) -ceq 'Off') -and (IsFocused $basic)) "$(State), $($AE::FocusedElement.Current.Name)"
        Away
        $rest = Look $basic
        try {
            $sx, $sy = Mark $basic 20
            TouchDown $sx $sy
            Hold 300
            $tinted = Changed $rest (Look $basic)
            Shot 'switch-touch-held'
            TouchUp
            Start-Sleep -Milliseconds 400
            Check 'a held touch draws the pressed tint' ($tinted -gt $Moved) "$tinted sampled pixels differ"
            Check 'and lifted, turns it on' ((State) -ceq 'On') (State)
            TapMark $basic 20
            Check 'a second tap turns it off' ((State) -ceq 'Off') (State)
        }
        finally { $rest.Dispose() }
    }

    # Base Web's stepped bar (steps.tsx): Next and Previous move it a step; UI Automation reads its range, read only,
    # and the name Base Web gives it (#53).
    Section 'progress bar: the steps buttons and its name' {
        Open 'ProgressBar'
        $steps = ById 'Steps'
        $range = $steps.GetCurrentPattern([Windows.Automation.RangeValuePattern]::Pattern)
        Check 'the stepped bar starts at 40' ($range.Current.Value -eq 40) $range.Current.Value
        Check 'and is named as Base Web names it' ($steps.Current.Name -ceq 'Step 2 of 5') $steps.Current.Name
        Check 'and its range is read only' ($range.Current.IsReadOnly)
        # At the foot of the page, below the fold of a phone's window.
        ScrollToEnd
        Click (ById 'Next')
        Check 'a click on Next moves it a step' ($range.Current.Value -eq 60) $range.Current.Value
        Away
        $px, $py = Centre (ById 'Previous')
        Tap $px $py
        Check 'a tap on Previous moves it back' ($range.Current.Value -eq 40) $range.Current.Value
        Away
    }

    # Base Web's touchmove handler prevents the page's scrolling: a touch that starts on the slider's track is the slider's
    # (PreventGestureRecognition, docs/controls/Slider). The page's first slider, its value said under it.
    Section 'slider: a drag in the page''s ScrollViewer moves the thumb, not the page' {
        Open 'Slider'
        # The slider's root, to aim along its track: its thumbs are what UI Automation lists as controls.
        $basic = RawById 'Basic'
        $b = $basic.Current.BoundingRectangle
        $state = ReadOut 'State'
        function Value { $v = After $state.Current.Name 'Value'; if ("$v" -match '^-?\d+$') { [int]$v } }
        function Top { $basic.Current.BoundingRectangle.Y }
        function Near($want) { $v = Value; ($null -ne $v) -and [math]::Abs($v - $want) -le 2 }
        function At($value) { SliderAt $b.X $b.Y $b.Width $script:scale $value }
        $top = Top
        Away
        Check 'the first slider starts at 60' (Near 60) ($state.Current.Name)

        $x60, $y = At 60
        $x80, $null = At 80
        TouchDrag $x60 $y ($x80 - $x60) 0
        Start-Sleep -Milliseconds 400
        Shot 'slider-touch-drag'
        Check 'a touch drag across moves the thumb with the finger, from 60 to 80' (Near 80) ($state.Current.Name)
        Check 'and leaves the page where it was' ((Top) -eq $top) "$(Top) against $top"

        # A touch on the line moves the closest thumb there (react-range's onTouchStartTrack).
        $x30, $null = At 30
        $x50, $null = At 50
        Tap $x30 $y
        Check 'a tap on the line moves the thumb there, to 30' (Near 30) ($state.Current.Name)
        TouchDrag $x30 $y ($x50 - $x30) (-(Px 150)) 20
        Start-Sleep -Milliseconds 1200
        Shot 'slider-touch-drag-up'
        Check 'a drag mostly up the page still moves the thumb across, from 30 to 50' (Near 50) ($state.Current.Name)
        Check 'and still leaves the page where it was' ((Top) -eq $top) "$(Top) against $top"

        $x20, $null = At 20
        MouseDrag $x50 $y ($x20 - $x50) 0
        Start-Sleep -Milliseconds 400
        Check 'a mouse drag moves it back, to 20' (Near 20) ($state.Current.Name)
        Away

        # Off the slider, on the heading above it, the same drag up pans the page, so the two above prove something.
        $hx, $hy = Centre (Named $CT::Text 'Basic usage')
        TouchDrag $hx $hy 0 (-(Px 150)) 20
        Start-Sleep -Milliseconds 1500
        Shot 'slider-page-panned'
        Check 'a touch drag up off the slider scrolls the page' ((Top) -lt ($top - (Px 60))) "$(Top) against $top"
        Check 'and leaves the value' (Near 20) ($state.Current.Name)
    }

    # Base Web's input (docs/controls/Input): a click and the keyboard focus it, and its tab order is the input, its clear
    # icon, its mask toggle, as in Base Web's markup. An input's text is read through UI Automation's value pattern, and the
    # first input's from the page's line under it as well.
    Section 'input: a click and Tab focus it, and typing goes in' {
        Open 'Input'
        $basic = ById 'Basic'
        $state = ReadOut 'State'
        function Said { After $state.Current.Name 'Value' }
        Check 'the first input starts with its value' ((Said) -ceq 'Hello') $state.Current.Name
        Click $basic
        Check 'a click focuses it' (IsFocused $basic) "$($AE::FocusedElement.Current.Name)"
        Key '{END}'
        Key ' there'
        Shot 'input-typed'
        Check 'and what is typed goes in, at the caret' ((Said) -ceq 'Hello there') $state.Current.Name
        Check 'as UI Automation reads it too' ((TextOf $basic) -ceq 'Hello there') (TextOf $basic)
        Away

        # At the foot of the page, below the fold of a phone's window.
        $clearable = ById 'Clearable'
        $password = ById 'Password'
        Reveal $password
        Reveal $clearable
        Click $clearable
        Check 'a click focuses the clearable input' (IsFocused $clearable) "$($AE::FocusedElement.Current.Name)"
        $clear = Inner $clearable $CT::Button 'Clear value'
        Key '{TAB}'
        Check 'Tab moves the focus to its clear icon' (IsFocused $clear) "$($AE::FocusedElement.Current.Name)"
        Key '{TAB}'
        Check 'then to the next input, the password' (IsFocused $password) "$($AE::FocusedElement.Current.Name)"
        $toggle = Inner $password $CT::Button 'Show password text'
        Key '{TAB}'
        Shot 'input-tab-toggle'
        Check 'then to its mask toggle' (IsFocused $toggle) "$($AE::FocusedElement.Current.Name)"
        Key '+{TAB}'
        Check 'and Shift+Tab takes it back to the password' (IsFocused $password) "$($AE::FocusedElement.Current.Name)"
    }

    # base-input.js: the clear icon shows for a clearable input with a value; a click, a tap, or Space on it clears the
    # value and focuses the input, and so does Escape in the input. A Space that clears types no space (preventDefault).
    Section 'input: the clear icon by a click, a tap, Space and Escape' {
        Open 'Input'
        $field = ById 'Clearable'
        Reveal $field
        function Value { TextOf $field }
        Check 'the clearable input starts with its value' ((Value) -ceq 'Clear me!') (Value)
        Click (Inner $field $CT::Button 'Clear value')
        Shot 'input-cleared'
        Check 'a click on its clear icon clears it' ((Value) -ceq '') (Value)
        Check 'and focuses the input' (IsFocused $field) "$($AE::FocusedElement.Current.Name)"
        Away
        Key 'abc'
        Check 'typing fills it again' ((Value) -ceq 'abc') (Value)
        Key '{ESC}'
        Check 'Escape in it clears it' ((Value) -ceq '') (Value)
        Key 'tap'
        $cx, $cy = Centre (Inner $field $CT::Button 'Clear value')
        Tap $cx $cy
        Check 'a tap on the clear icon clears it' ((Value) -ceq '') (Value)
        Check 'and leaves the input focused' (IsFocused $field) "$($AE::FocusedElement.Current.Name)"
        Key 'key'
        Key '{TAB}'
        Check 'Tab from the input focuses its clear icon' (IsFocused (Inner $field $CT::Button 'Clear value')) "$($AE::FocusedElement.Current.Name)"
        Shot 'input-clear-focused'
        Key ' '
        Check 'and Space on it clears the input, with no space typed' ((Value) -ceq '') "'$(Value)'"
        Check 'and gives the input the focus' (IsFocused $field) "$($AE::FocusedElement.Current.Name)"
    }

    # base-input.js: a password is masked until its toggle is pressed, which relabels it; Enter on the toggle presses it,
    # and Enter in the input doesn't. The text is compared in the input's left half, away from the toggle, with the text box
    # unfocused each time, so that only the mask differs.
    Section 'input: the password''s mask toggle by Enter and a click' {
        Open 'Input'
        $password = ById 'Password'
        Reveal $password
        $toggle = Inner $password $CT::Button 'Show password text'
        function Label { $toggle.Current.Name }
        Click $password
        Key '{ENTER}'
        Check 'Enter in the password leaves it masked' (Labelled $toggle 'Show password text') (Label)
        Key '{TAB}'
        Check 'Tab focuses its toggle' (IsFocused $toggle) "$($AE::FocusedElement.Current.Name)"
        $masked = LeftHalf $password
        try {
            Key '{ENTER}'
            Shot 'input-password-shown'
            Check 'Enter on the toggle shows the text, and relabels it' (Labelled $toggle 'Hide password text') (Label)
            $shown = Changed $masked (LeftHalf $password)
            Check 'and the text is drawn unmasked' ($shown -gt $Moved) "$shown sampled pixels differ"
            Key '{ENTER}'
            Check 'a second Enter masks it again' (Labelled $toggle 'Show password text') (Label)
            $again = Changed $masked (LeftHalf $password)
            Check 'and it is drawn as it was' ($again -lt $Same) "$again sampled pixels differ"
            Click $toggle
            Check 'a click on the toggle shows the text' (Labelled $toggle 'Hide password text') (Label)
            $clicked = Changed $masked (LeftHalf $password)
            Check 'drawn unmasked' ($clicked -gt $Moved) "$clicked sampled pixels differ"
            Click $toggle
            Check 'and a second click masks it' (Labelled $toggle 'Show password text') (Label)
        }
        finally { $masked.Dispose() }
        Away
    }

    # Metered's (docs/controls/Input, known difference 1): an enhancer is inside the text box's template, so a press on it
    # focuses the input, where Base Web's enhancer is a div outside its <input>. On the start enhancer's text.
    Section 'input: a press on an enhancer focuses its input' {
        Open 'Input'
        $start = ById 'Start'
        Reveal $start
        $b = $start.Current.BoundingRectangle
        $ex, $ey = EnhancerAt $b.X $b.Y $b.Height $script:scale
        ClickAt $ex $ey
        Shot 'input-enhancer-clicked'
        Check 'a click on the @ enhancer focuses its input' (IsFocused $start) "$($AE::FocusedElement.Current.Name)"
        Key 'x'
        Check 'and what is typed goes into it' ((TextOf $start) -ceq 'x') (TextOf $start)
        Away
        $both = ById 'Both'
        Reveal $both
        $b = $both.Current.BoundingRectangle
        $ex, $ey = EnhancerAt $b.X $b.Y $b.Height $script:scale
        Tap $ex $ey
        Check 'a tap on the $ enhancer focuses its input' (IsFocused $both) "$($AE::FocusedElement.Current.Name)"
    }

    # #94: a finger's drag that starts on an input scrolls the page round it, focused or not, and leaves the caret where it
    # was; only a tap places it (docs/controls/Input). Where the page is, read from where the input is on the screen; where
    # the caret is, from where a typed letter goes. Each drag is held still before the lift, so the page has no inertia.
    Section 'input: a finger''s drag on an input scrolls the page, and only a tap places the caret' {
        Open 'Input'
        $unfocused = ById 'Error'
        Reveal $unfocused
        function TopOf($el) { $el.Current.BoundingRectangle.Y }
        $top = TopOf $unfocused
        $b = $unfocused.Current.BoundingRectangle
        $x, $y = TextAt $b.X $b.Y $b.Height $script:scale
        TouchDrag $x $y 0 (-(Px 150)) 20 16 300
        Start-Sleep -Milliseconds 600
        Shot 'input-touch-drag'
        Check 'a finger''s drag up on an input that isn''t focused scrolls the page' ((TopOf $unfocused) -lt ($top - (Px 60))) "$(TopOf $unfocused) against $top"

        $field = ById 'Clearable'
        Reveal $field
        Click $field
        Key '{END}'
        Check 'a click focuses the clearable input' (IsFocused $field) "$($AE::FocusedElement.Current.Name)"
        Away
        $top = TopOf $field
        $b = $field.Current.BoundingRectangle
        # On its first letter, so that a caret put where the finger lifts would be at the start, not the end.
        $x, $y = TextAt $b.X $b.Y $b.Height $script:scale
        TouchDrag $x $y 0 (-(Px 150)) 20 16 300
        Start-Sleep -Milliseconds 600
        Shot 'input-touch-drag-focused'
        Check 'a finger''s drag up on the focused input scrolls the page too' ((TopOf $field) -lt ($top - (Px 60))) "$(TopOf $field) against $top"
        Check 'and leaves its text' ((TextOf $field) -ceq 'Clear me!') (TextOf $field)
        Key 'Z'
        Check 'and its caret where it was, at the end' ((TextOf $field) -ceq 'Clear me!Z') (TextOf $field)
        $b = $field.Current.BoundingRectangle
        $x, $y = TextAt $b.X $b.Y $b.Height $script:scale
        Tap $x $y
        Key 'Y'
        $at = InsertedAt 'Clear me!Z' (TextOf $field) 'Y'
        Shot 'input-tapped'
        Check 'a tap on its first letter puts the caret there' (($at -ge 0) -and ($at -le 1)) (TextOf $field)
    }

    # Base Web's textarea (docs/controls/Textarea): Enter starts a line, as a browser's <textarea>; its clear icon and
    # Escape are BaseInput's, as the input's. Its text through UI Automation's value pattern, and the page's line under it.
    Section 'textarea: typing with Enter, and the clear icon by a click and Escape' {
        Open 'Textarea'
        $basic = ById 'Basic'
        $state = ReadOut 'State'
        function TwoLines($text) { $l = @(LinesOf $text); ($l.Count -eq 2) -and ($l[0] -ceq 'one') -and ($l[1] -ceq 'two') }
        Click $basic
        Check 'a click focuses it' (IsFocused $basic) "$($AE::FocusedElement.Current.Name)"
        Key 'one{ENTER}two'
        Shot 'textarea-typed'
        Check 'Enter in it starts a new line' (TwoLines (TextOf $basic)) (TextOf $basic)
        Check 'and leaves it focused' (IsFocused $basic) "$($AE::FocusedElement.Current.Name)"
        Check 'and the page''s line says it' (TwoLines (After $state.Current.Name 'Value')) $state.Current.Name
        Away

        $clearable = ById 'Clearable'
        Reveal $clearable
        function Value { TextOf $clearable }
        Check 'the clearable textarea starts with its value' ((Value) -ceq 'initial value') (Value)
        Click (Inner $clearable $CT::Button 'Clear value')
        Shot 'textarea-cleared'
        Check 'a click on its clear icon clears it' ((Value) -ceq '') (Value)
        Check 'and focuses the textarea' (IsFocused $clearable) "$($AE::FocusedElement.Current.Name)"
        Away
        Key 'again'
        Check 'typing fills it again' ((Value) -ceq 'again') (Value)
        Key '{ESC}'
        Check 'Escape in it clears it' ((Value) -ceq '') (Value)
    }

    # A browser's textarea: a long text scrolls inside it by the wheel and a finger; a finger's drag is the textarea's
    # unless it is at its end that way when the drag starts, and one that has moved it stays its own past its end, until
    # the finger lifts (docs/controls/Textarea). The page is scrolled just far enough to show the textarea, so it can still
    # scroll further down; where the textarea's text is, from its own scroller's scroll pattern; where the page is, from
    # where the textarea is on the screen. Each drag is held still before the lift, so neither has inertia.
    Section 'textarea: a long text scrolls by the wheel and a finger, latched at its end' {
        Open 'Textarea'
        $long = ById 'Long'
        Reveal $long
        $viewer = PageScroller
        $page = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
        # The page's last control: what is left is its StackPanel's 32 view px margin below it, less Reveal's 4.
        $room = RoomLeft $page.Current.VerticalScrollPercent $page.Current.VerticalViewSize $viewer.Current.BoundingRectangle.Height
        Check 'the page can still scroll 16 view px further, so a drag that leaves it proves something' ($room -ge (Px 16)) "$room px at $($page.Current.VerticalScrollPercent) %"
        $text = ScrollerIn $long
        function Scrolled { $text.Current.VerticalScrollPercent }
        function Top { $long.Current.BoundingRectangle.Y }
        $top = Top
        Check 'its text starts at its top' (((Scrolled) -ge 0) -and ((Scrolled) -le 0.5)) "$(Scrolled) %"
        $x, $y = Centre $long
        Wheel $x $y 1
        Shot 'textarea-wheel'
        Check 'a notch of the wheel over it scrolls its text' ((Scrolled) -gt 0.5) "$(Scrolled) %"
        Check 'and not the page' ((Top) -eq $top) "$(Top) against $top"
        Wheel $x $y -1
        Check 'and a notch back scrolls it back to its top' (((Scrolled) -ge 0) -and ((Scrolled) -le 0.5)) "$(Scrolled) %"
        Check 'still not the page' ((Top) -eq $top) "$(Top) against $top"
        Away

        TouchDrag $x $y 0 (-(Px 60)) 15 16 300
        Start-Sleep -Milliseconds 400
        Shot 'textarea-touch-drag'
        $partway = Scrolled
        Check 'a finger''s short drag up on it scrolls its text, partway' (($partway -gt 0.5) -and ($partway -lt 99.5)) "$partway %"
        Check 'and not the page' ((Top) -eq $top) "$(Top) against $top"
        # How far its text has left to go depends on how its lines wrap at the window's width, so it is dragged in long
        # strokes until a stroke has taken it to its end, and past it: that last stroke is the latched one.
        $strokes = 0
        do {
            TouchDrag $x $y 0 (-(Px 200)) 20 16 300
            Start-Sleep -Milliseconds 400
            $strokes++
        } while (((Scrolled) -lt 99.5) -and ($strokes -lt 8))
        Shot 'textarea-touch-drag-latched'
        Check 'long drags up take its text to its end' ((Scrolled) -ge 99.5) "$(Scrolled) % after $strokes strokes"
        Check 'and, latched to it past its end, leaves the page where it was' ((Top) -eq $top) "$(Top) against $top"
        TouchDrag $x $y 0 (-(Px 150)) 20 16 300
        Start-Sleep -Milliseconds 600
        Shot 'textarea-page-scrolled'
        Check 'a drag that starts with it at its end scrolls the page' ((Top) -lt ($top - (Px 8))) "$(Top) against $top"
        Check 'and leaves its text at its end' ((Scrolled) -ge 99.5) "$(Scrolled) %"
    }

    # CSS's resize, a browser's grip in the textarea's end corner: a drag on it by any pointer sets the textarea's width and
    # height (resize="both"), the size following the pointer, and a finger's is the grip's alone, which pans nothing
    # (docs/controls/Textarea). Shown with room below it, so the drag's end is in the window.
    Section 'textarea: the resize grip by the mouse and a finger' {
        Open 'Textarea'
        $resizable = ById 'Resizable'
        Reveal $resizable 60
        # The root's box, not the control's: a textarea that resizes has a fit-content root to the left
        # (Textarea.StyledRoot's :resize-both), and the control stretches across the page.
        $box = PartOf $resizable 'Root'
        $before = $box.Current.BoundingRectangle
        $gx, $gy = GripAt $before.Right $before.Bottom $script:scale
        MouseDrag $gx $gy (Px 40) (Px 30)
        Start-Sleep -Milliseconds 400
        Away
        Shot 'textarea-grip-mouse'
        $after = $box.Current.BoundingRectangle
        Check 'a mouse drag on its grip makes it 40 wider' (Grew $before.Width $after.Width (Px 40) (Px 2)) "$($before.Width) to $($after.Width)"
        Check 'and 30 taller' (Grew $before.Height $after.Height (Px 30) (Px 2)) "$($before.Height) to $($after.Height)"
        Check 'and leaves the page' ($after.Y -eq $before.Y) "$($after.Y) against $($before.Y)"
        $gx, $gy = GripAt $after.Right $after.Bottom $script:scale
        TouchDrag $gx $gy (-(Px 30)) (-(Px 20)) 15 16 200
        Start-Sleep -Milliseconds 600
        Shot 'textarea-grip-touch'
        $touched = $box.Current.BoundingRectangle
        Check 'a finger''s drag on its grip makes it 30 narrower' (Grew $after.Width $touched.Width (-(Px 30)) (Px 2)) "$($after.Width) to $($touched.Width)"
        Check 'and 20 shorter' (Grew $after.Height $touched.Height (-(Px 20)) (Px 2)) "$($after.Height) to $($touched.Height)"
        Check 'and pans nothing' ($touched.Y -eq $after.Y) "$($touched.Y) against $($after.Y)"
    }

    # Base Web's popover (docs/controls/Popover): stateful-container.js's onClick toggles a click popover; a press outside
    # closes it (layer.js's onDocumentClick, onClickOutside); Escape closes it on its release, not its press
    # (layers-manager.js's onKeyUp). The click example is a tooltip to UI Automation, whose text is its anchor's help text
    # while it is open (popover.js's aria-describedby), so the help text says whether it is open. Avalonia's back request
    # (Alt+Left) closes the top popover Escape would close before the shell goes back (#123: Metered's, known difference 12).
    Section 'popover: a click opens it, a click, a press outside, Escape''s release and Alt+Left close it' {
        Open 'Popover'
        NoFooter
        $open = Named $CT::Button 'Open'
        $message = 'hello world'
        function Said { HelpOf $open }
        Check 'the click example starts closed' ((Said) -ceq '') "'$(Said)'"
        Click $open
        Shot 'popover-open'
        Check 'a click on its anchor opens it, its text describing the anchor' ((Said) -ceq $message) "'$(Said)'"
        Click $open
        Check 'a second click closes it' ((Said) -ceq '') "'$(Said)'"
        Click $open
        $bx, $by = Blank (PartNear 'Body' $open)
        ClickAt $bx $by
        Check 'a press outside it closes it' ((Said) -ceq '') "'$(Said)'"
        Click $open
        Away
        HoldKey $VkEscape
        Check 'Escape held leaves it open' ((Said) -ceq $message) "'$(Said)'"
        LetKeyGo
        Check 'and its release closes it' ((Said) -ceq '') "'$(Said)'"
        Click $open
        Away
        Key '%{LEFT}'
        Check 'Alt+Left closes it' ((Said) -ceq '') "'$(Said)'"
        Check 'and the page stays' (-not (OnIndex))
    }

    # stateful-container.js and popover.js: a mouse resting on a hover popover's anchor opens it after onMouseEnterDelay,
    # and leaving closes it after onMouseLeaveDelay, unless the mouse reaches the body first; both 200 ms (popover's
    # default-props.js). The hover example is a tooltip to UI Automation, its text its anchor's help text while open.
    Section 'popover: a mouse resting on the hover example opens it after 200 ms, and its body keeps it open' {
        Open 'Popover'
        $anchor = Named $CT::Text 'Hover'
        Reveal $anchor
        $message = 'hello world'
        function Said { HelpOf $anchor }
        Away
        $x, $y = Centre $anchor
        MoveTo $x $y
        Start-Sleep -Milliseconds 60
        $early = Said
        Start-Sleep -Milliseconds 400
        Check 'a mouse resting on its anchor opens nothing before 200 ms' ($early -ceq '') "'$early'"
        Check 'and opens it after them' ((Said) -ceq $message) "'$(Said)'"
        Shot 'popover-hover'
        $bx, $by = Centre (Nearest $CT::Text 'hello world' $anchor)
        MoveTo $bx $by
        Start-Sleep -Milliseconds 500
        Check 'the mouse moved on to its body keeps it open' ((Said) -ceq $message) "'$(Said)'"
        Off
        Start-Sleep -Milliseconds 60
        $late = Said
        Start-Sleep -Milliseconds 400
        Check 'the mouse leaving its body closes it, not at once' ($late -ceq $message) "'$late'"
        Check 'but after 200 ms' ((Said) -ceq '') "'$(Said)'"
    }

    # popover.js and its styled-components.js: placed, the body is drawn at opacity 0 at its start (getStartPosition), and
    # ANIMATE_IN_TIME (20 ms) later it moves to its place and opacity 1 over timing100 (0.1 s, easeOutCurve): frames between
    # the closed look and the open one. Its shadow, shadow600 (0 4px 16px), is drawn beyond the body's box, as the window's
    # overlay layer doesn't clip it. Opened and closed by Enter on its focused anchor, so the pointer changes nothing drawn.
    Section 'popover: its entrance moves it in, and its shadow is drawn outside its body' {
        Open 'Popover'
        NoFooter
        $open = Named $CT::Button 'Open'
        Click $open
        $b = (PartNear 'Body' $open).Current.BoundingRectangle
        Click $open
        Away
        Start-Sleep -Milliseconds 300
        Check 'two clicks leave it closed, its anchor focused' (((HelpOf $open) -ceq '') -and (IsFocused $open)) "'$(HelpOf $open)', $($AE::FocusedElement.Current.Name)"
        # The body and as far round it as its start (16 view px) and its shadow reach.
        $ax = [int]$b.X - (Px 24); $ay = [int]$b.Y - (Px 24); $aw = [int]$b.Width + (Px 48); $ah = [int]$b.Height + (Px 48)
        Guard
        $closed = Region $ax $ay $aw $ah
        $frames = New-Object Collections.Generic.List[object]
        $final = $null
        try {
            Guard
            $script:enterHeld = $true; [RealInput]::EnterDown()
            $clock = [Diagnostics.Stopwatch]::StartNew()
            [RealInput]::EnterUp(); $script:enterHeld = $false
            while ($clock.ElapsedMilliseconds -lt 350) { $frames.Add([pscustomobject]@{ At = $clock.ElapsedMilliseconds; Bitmap = (Region $ax $ay $aw $ah) }) }
            # Read with no Guard between frames, so as not to slow them: the sample has to have stayed in front all along.
            if ([RealInput]::GetForegroundWindow() -ne $p.MainWindowHandle) { throw 'The sample lost the front while its entrance was read, so the frames may be another window''s' }
            Start-Sleep -Milliseconds 300
            Guard
            $final = Region $ax $ay $aw $ah
            $fromClosed = [int[]]@($frames | ForEach-Object { [Pixels]::Differ($closed, $_.Bitmap) })
            $fromOpen = [int[]]@($frames | ForEach-Object { [Pixels]::Differ($final, $_.Bitmap) })
            $early = @($frames | Where-Object { $_.At -le 150 }).Count
            $between = MidFrames $fromClosed $fromOpen
            "        $($frames.Count) frames in 350 ms, $early in the first 150; $between between closed and open"
            Check 'Enter on its anchor opens it' ((HelpOf $open) -ceq 'hello world') "'$(HelpOf $open)'"
            Check 'and it is drawn open' ([Pixels]::Differ($closed, $final) -gt $Moved)
            if ($early -ge 3) { Check 'its entrance has frames between closed and open: it moves in, not appears' ($between -gt 0) "$between of $($frames.Count)" }
            else { "        not counted: too few frames were taken in its first 150 ms to see its 0.1 s entrance on this PC" }
            $last = $frames[$frames.Count - 1]
            Check 'and it is still 0.35 s on' ($fromOpen[$fromOpen.Count - 1] -lt $Same) "$($fromOpen[$fromOpen.Count - 1]) sampled pixels differ at $($last.At) ms"
        }
        finally { $closed.Dispose(); $frames | ForEach-Object { $_.Bitmap.Dispose() }; if ($final) { $final.Dispose() } }

        # The strip just below the body, inside its shadow and outside its box: open, then closed by Enter again.
        $strip = { Guard; Region ([int]$b.X + (Px 8)) ([int]$b.Bottom + (Px 1)) ([int]$b.Width - (Px 16)) (Px 5) }
        $shaded = & $strip
        try {
            Key '{ENTER}'
            Check 'a second Enter closes it' ((HelpOf $open) -ceq '') "'$(HelpOf $open)'"
            $shadow = Changed $shaded (& $strip)
            Check 'and below its body, what its shadow drew is gone: the overlay drew it outside the body' ($shadow -gt $Moved) "$shadow sampled pixels differ"
        }
        finally { $shaded.Dispose() }
    }

    # dismiss.tsx: dismissOnEsc and dismissOnClickOutside false, so neither Escape nor a press outside closes it; the close
    # function its content is given does, by its button.
    Section 'popover: the dismiss example is closed by its own button alone' {
        Open 'Popover'
        $anchor = Among (RawById 'Dismiss') $CT::Button 'Click Me'
        Reveal $anchor
        function Shown { Seen (Named $CT::Button 'Dismiss') }
        Check 'it starts closed' (-not (Shown))
        Click $anchor
        Shot 'popover-dismiss'
        Check 'a click on its anchor opens it' (Shown)
        Away
        Key '{ESC}'
        Check 'Escape leaves it open' (Shown)
        $bx, $by = Blank (PartNear 'Body' $anchor)
        ClickAt $bx $by
        Check 'a press outside leaves it open' (Shown)
        Click (Named $CT::Button 'Dismiss')
        Check 'its Dismiss button closes it' (-not (Shown))
    }

    # #166 (AnchorOutOfViewMode, Hide by default): an open popover whose anchor is scrolled wholly out of the page's view
    # is hidden, not drawn over the shell's bar as one that followed its anchor would be, and is shown again where it was
    # when its anchor comes back; popper.js's hide modifier is the test (docs/controls/Popover, known difference 3).
    # Avalonia's back request passes over a hidden popover, to the shell. The page scrolls only some 150 view px, so the
    # one popover it can scroll away is "Always open", at its top: by UI Automation, which sends no input, just past its
    # anchor. The overrides example, open from the start at the page's foot, is hidden until the page's end shows it.
    # Nothing is pressed here, the footer left as it is: any press in the window is a press outside the overrides example,
    # the top layer, and closes it (Base Web's click outside; a hidden popover keeps its layer), as NoFooter's did (#195).
    # The footer lies over the page's foot, below the overrides example's body.
    Section 'popover: hidden while its anchor is scrolled under the bar, shown again as it comes back, passed over by Back' {
        Open 'Popover'
        $always = RawById 'AlwaysOpen'
        $overrides = RawById 'Overridden'
        $body = (PartNear 'Body' $always).Current.BoundingRectangle
        $shown = RegionAt $body
        $bar = Bar
        try {
            $viewer = PageScroller
            $scroll = $viewer.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)
            $v = $viewer.Current.BoundingRectangle
            # Far enough that its anchor is wholly out of view and its body, had it followed, would straddle the bar's foot:
            # its middle at the view's top (its body sits some 12 view px below its anchor, so just past the anchor leaves
            # the body below the bar, as the second run showed).
            $before = $always.Current.BoundingRectangle
            $want = [math]::Max(($body.Y + $body.Height / 2) - $v.Y, $before.Bottom - $v.Y + (Px 8))
            $scroll.SetScrollPercent(-1, (ScrollPercentFor $scroll.Current.VerticalScrollPercent $scroll.Current.VerticalViewSize $v.Height $want))
            Start-Sleep -Milliseconds 400
            $after = $always.Current.BoundingRectangle
            $by = $before.Y - $after.Y
            Shot 'popover-hidden'
            Check 'the page scrolls the anchor of "Always open" wholly out of view' ($after.Bottom -lt $v.Y) "$($after.Bottom) against the view's top $($v.Y)"
            # Where its body would be had it followed its anchor: as far up as the page went, partly in the bar.
            Check 'where its body would be drawn over the bar, had it followed' ((($body.Y - $by) -lt ($v.Y - (Px 2))) -and (($body.Bottom - $by) -gt ($v.Y - (Px $BarHeight)))) "$($body.Y - $by) to $($body.Bottom - $by), the bar $($v.Y - (Px $BarHeight)) to $($v.Y)"
            $over = Changed $bar (Bar)
            Check 'nothing is drawn over the bar: hidden, not following' ($over -lt $Same) "$over sampled pixels differ"
            $scroll.SetScrollPercent(-1, 0)
            Start-Sleep -Milliseconds 400
            $back = Changed $shown (RegionAt $body)
            Check 'scrolled back, it is drawn again where it was' ($back -lt $Same) "$back sampled pixels differ"

            # The overrides example: shown once the page's end brings its anchor into view, so it is open; at the top, its
            # anchor below the view, hidden. Back passes over it there, and over "Always open", which Escape doesn't close
            # (DismissOnEsc false), to the shell.
            # Headless, in the sample's shell at the page's end, it is placed above its anchor (Top) and drawn.
            ScrollToEnd
            Shot 'popover-overrides-end'
            $o = $overrides.Current.BoundingRectangle
            Check 'the page''s end brings the overrides example''s anchor into view' (Wholly $o.Y $o.Bottom $v.Y $v.Bottom) "$o in $v"
            # Every Body part UI Automation lists, shown or not, for the report.
            RawAll $win (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, 'Body') | Unique | ForEach-Object {
                "        a Body at $($_.Current.BoundingRectangle), offscreen $($_.Current.IsOffscreen)"
            }
            $ob = try { (PartNear 'Body' $overrides).Current.BoundingRectangle } catch { $null }
            Check 'and its body is shown beside it' ($ob -and [math]::Abs(($ob.Y + $ob.Height / 2) - ($o.Y + $o.Height / 2)) -le (Px 120)) "the nearest Body shown: '$ob', the anchor's row $o"
            # Drawn there: its fill (colors.warning) inside its top edge, clear of its rounded corner and its text, isn't the
            # page's, read in the page's left margin at the same height, above the footer (left over the page's foot here).
            if ($ob) {
                $fy = [int]($ob.Y + (Px 2))
                $footer = RawFind $win (New-Object Windows.Automation.PropertyCondition $AE::AutomationIdProperty, 'Footer')
                $foot = if ($footer -and -not $footer.Current.IsOffscreen) { $footer.Current.BoundingRectangle.Y } else { $v.Bottom }
                if ($fy -lt $foot) {
                    $fill = Pixel ([int]($ob.X + (Px 8))) $fy
                    $margin = Pixel ([int]($v.X + (Px 4))) $fy
                    Check 'and drawn there' ($fill -ne $margin) ('its fill {0:X8}, the page''s margin {1:X8}' -f $fill, $margin)
                }
                else { "        not counted: the footer, at $foot, covers the body's top edge at $fy" }
            }
            $scroll.SetScrollPercent(-1, 0)
            Start-Sleep -Milliseconds 400
            $o = $overrides.Current.BoundingRectangle
            if ($o.Y -ge $v.Bottom) {
                Key '%{LEFT}'
                Check 'back at the top, Alt+Left passes over it, hidden, and goes back to the list' (OnIndex)
            }
            else { "        not counted: the overrides example's anchor is in view at the page's top here ($($o.Y) against $($v.Bottom)), so Back would close it" }
        }
        finally { $shown.Dispose(); $bar.Dispose() }
    }

    # Base Web's tooltip (docs/controls/Tooltip): its defaults (tooltip's default-props.js) are a hover trigger with
    # onMouseEnterDelay and onMouseLeaveDelay of 200 ms, the accessibility type tooltip, no autoFocus; the rest the
    # popover's. Its text is its anchor's help text while it is open (aria-describedby). The inline example's anchor.
    Section 'tooltip: a mouse resting on an anchor opens it after 200 ms, and leaving closes it 200 ms later unless it reaches the body' {
        Open 'Tooltip'
        $anchor = Among (RawById 'Stateful') $CT::Text 'such as this'
        Reveal $anchor
        $message = 'Tooltips display short messages.'
        function Said { HelpOf $anchor }
        Away
        $x, $y = Centre $anchor
        MoveTo $x $y
        Start-Sleep -Milliseconds 60
        $early = Said
        Start-Sleep -Milliseconds 400
        Check 'a mouse resting on its anchor opens nothing before 200 ms' ($early -ceq '') "'$early'"
        Check 'and opens it after them' ((Said) -ceq $message) "'$(Said)'"
        Shot 'tooltip-hover'
        Off
        Start-Sleep -Milliseconds 60
        $late = Said
        Start-Sleep -Milliseconds 400
        Check 'the mouse leaving its anchor closes it, not at once' ($late -ceq $message) "'$late'"
        Check 'but after 200 ms' ((Said) -ceq '') "'$(Said)'"

        MoveTo $x $y
        Start-Sleep -Milliseconds 450
        Check 'resting on it again opens it again' ((Said) -ceq $message) "'$(Said)'"
        $bx, $by = Centre (Nearest $CT::Text 'Tooltips display short messages.' $anchor)
        MoveTo $bx $by
        Start-Sleep -Milliseconds 500
        Check 'the mouse moved on to its body keeps it open' ((Said) -ceq $message) "'$(Said)'"
        Off
        Start-Sleep -Milliseconds 500
        Check 'and leaving the body closes it' ((Said) -ceq '') "'$(Said)'"
    }

    # stateful-container.js: keyboard focus on a hover popover's anchor opens it (onFocus, focus-visible), and focus leaving
    # closes it (onBlur) unless autoFocus or focusLock, as the complex content example's autoFocus keeps it open. Escape
    # goes to the top layer alone, the last opened (layers-manager.js). The example open from the start is the first tab
    # stop: focused by UI Automation, then Tab goes on.
    Section 'tooltip: Tab onto an anchor opens it and Tab away closes it, the complex content''s stays, Escape closes the top one' {
        Open 'Tooltip'
        $message = 'Tooltips display short messages.'
        $first = Among (RawById 'Open') $CT::Text 'anchor'
        $stateful = Among (RawById 'Stateful') $CT::Text 'such as this'
        $complex = Among (RawById 'Complex') $CT::Text 'such as this'
        Reveal $complex
        Away
        function ComplexShown { Seen (Named $CT::Hyperlink 'Click Me!') }
        Check 'the first example starts open' ((HelpOf $first) -ceq $message) "'$(HelpOf $first)'"
        $first.SetFocus()
        Start-Sleep -Milliseconds 300
        Check 'UI Automation focuses its anchor' (IsFocused $first) "$($AE::FocusedElement.Current.Name)"
        Key '{TAB}'
        Check 'Tab moves the focus to the inline anchor' (IsFocused $stateful) "$($AE::FocusedElement.Current.Name)"
        Check 'which opens its tooltip' ((HelpOf $stateful) -ceq $message) "'$(HelpOf $stateful)'"
        Check 'and the focus leaving the first anchor closes its tooltip' ((HelpOf $first) -ceq '') "'$(HelpOf $first)'"
        Key '{TAB}'
        Shot 'tooltip-complex'
        Check 'Tab moves it on to the complex content''s anchor' (IsFocused $complex) "$($AE::FocusedElement.Current.Name)"
        Check 'which opens its tooltip, its link in it' (ComplexShown)
        Check 'and the inline one closes' ((HelpOf $stateful) -ceq '') "'$(HelpOf $stateful)'"
        Key '+{TAB}'
        Check 'Shift+Tab takes the focus back to the inline anchor, opening it again' (((HelpOf $stateful) -ceq $message) -and (IsFocused $stateful)) "'$(HelpOf $stateful)', $($AE::FocusedElement.Current.Name)"
        Check 'and the complex content''s stays open: autoFocus keeps it' (ComplexShown)
        Key '{ESC}'
        Check 'Escape closes the top one, the inline tooltip' ((HelpOf $stateful) -ceq '') "'$(HelpOf $stateful)'"
        Check 'and leaves the complex content''s' (ComplexShown)
        Key '{ESC}'
        Check 'a second Escape closes that one' (-not (ComplexShown))
    }

    # stateful-container.js's onClick toggles only a click trigger: a click on a tooltip's button anchor leaves it as it
    # was (tooltip-interactive-element.scenario.tsx).
    Section 'tooltip: a click on a button anchor doesn''t toggle it' {
        Open 'Tooltip'
        $button = Named $CT::Button 'Button'
        Reveal $button
        $message = 'Tooltips display short messages.'
        Away
        $x, $y = Centre $button
        MoveTo $x $y
        Start-Sleep -Milliseconds 450
        Check 'a mouse resting on the button opens its tooltip' ((HelpOf $button) -ceq $message) "'$(HelpOf $button)'"
        ClickAt $x $y
        Check 'a click on it leaves it open' ((HelpOf $button) -ceq $message) "'$(HelpOf $button)'"
        Off
        Start-Sleep -Milliseconds 450
        Check 'and the mouse leaving closes it' ((HelpOf $button) -ceq '') "'$(HelpOf $button)'"
    }

    # Base Web's menu (docs/controls/Menu), stateful-container.js: a mouse over the list focuses the menu (focusMenu, on
    # mouseover), and over an option highlights it (handleMouseEnter), not a disabled one, which gets no onMouseEnter
    # (getRequiredItemProps); a click highlights the option it chooses (handleItemClick). UI Automation reads an option as
    # selected while it is highlighted and the menu focused (aria-selected). The basic example, its third and fourth disabled.
    Section 'menu: a mouse over an option focuses the menu and highlights it, not a disabled one, and a click highlights it' {
        Open 'Menu'
        $basic = RawById 'Basic'
        $list = PartOf $basic 'List'
        $one = Among $basic $CT::ListItem 'Item One'
        $two = Among $basic $CT::ListItem 'Item Two'
        $three = Among $basic $CT::ListItem 'Item Three'
        Away
        Check 'nothing is highlighted at first, nor the list focused' (-not (Picked $one) -and -not (Picked $two) -and -not (IsFocused $list))
        $x, $y = Centre $two
        MoveTo $x $y
        Start-Sleep -Milliseconds 300
        Shot 'menu-hover'
        Check 'the mouse over Item Two focuses the list' (IsFocused $list) "$($AE::FocusedElement.Current.Name)"
        Check 'and highlights it' (Picked $two)
        $x, $y = Centre $three
        MoveTo $x $y
        Start-Sleep -Milliseconds 300
        Check 'the mouse over Item Three, disabled, leaves the highlight on Item Two' ((Picked $two) -and -not (Picked $three))
        Click $one
        Check 'a click on Item One highlights it' ((Picked $one) -and -not (Picked $two))
        Away
    }

    # stateful-container.js's keys on the focused list (handleArrowKey): ArrowDown and ArrowUp move the highlight by one, onto
    # a disabled option too (its index is the items'), Home and End to the ends, each scrolled into the list's view
    # (utils.js's scrollItemIntoView). Every other key is type-ahead's, by the DOM's name for it (handleAlphaDown): the first
    # label that starts with the letters typed within 500 ms of each other, else the first with them inside, case ignored;
    # a capital typed with Shift adds "Shift" to the letters, which then match nothing. The basic example's labels: "x" is
    # in Item Six alone, "v" first in Item Five, "ele" in Item Eleven alone.
    Section 'menu: the arrows, Home and End move the highlight, and type-ahead reads the keys'' names' {
        Open 'Menu'
        $basic = RawById 'Basic'
        $list = PartOf $basic 'List'
        $items = @(ItemsIn $basic $CT::ListItem)
        Check 'the basic example has its twelve options' ($items.Count -eq 12) "$($items.Count)"
        function Now { $i = 0; foreach ($item in $items) { if (Picked $item) { return "$i, $($item.Current.Name)" }; $i++ }; 'none' }
        function At($i) { (Now) -like "$i, *" }
        function InList($el) { $l = $list.Current.BoundingRectangle; $b = $el.Current.BoundingRectangle; Wholly $b.Y $b.Bottom $l.Y $l.Bottom }
        Click $items[0]
        Away
        Check 'a click highlights the first' (At 0) (Now)
        Key '{DOWN}'
        Check 'ArrowDown highlights the next' (At 1) (Now)
        Key '{DOWN}'
        Check 'and the next, a disabled one' (At 2) (Now)
        Key '{UP}'
        Check 'ArrowUp the one before' (At 1) (Now)
        Key '{END}'
        Shot 'menu-end'
        Check 'End the last' (At 11) (Now)
        Check 'scrolled into the list''s view' (InList $items[11])
        Key '{HOME}'
        Check 'Home the first' (At 0) (Now)
        Check 'scrolled back into view' (InList $items[0])
        Key 'x'
        Check 'type-ahead: "x" highlights Item Six' (At 5) (Now)
        Start-Sleep -Milliseconds 600
        Key 'V'
        Check 'a capital, typed with Shift, matches nothing: the highlight stays' (At 5) (Now)
        Start-Sleep -Milliseconds 600
        Key 'v'
        Check '"v" highlights Item Five' (At 4) (Now)
        Start-Sleep -Milliseconds 600
        Key 'ele'
        Check '"ele", typed at once, highlights Item Eleven' (At 10) (Now)
    }

    # menu's styled-components.js: the list's :focus outline, 3 px of borderAccent, while its focus is the keyboard's
    # ($isFocusVisible); the list focused highlights its first option (focusMenu). Tab from the basic example's list,
    # focused by a click, goes to the compact example's. Read about the list's left edge, below its first option.
    Section 'menu: Tab into a list highlights its first option and draws its outline' {
        Open 'Menu'
        $basic = RawById 'Basic'
        $compact = RawById 'Compact'
        $clist = PartOf $compact 'List'
        $cfirst = Among $compact $CT::ListItem 'Item One'
        $six = Among $basic $CT::ListItem 'Item Six'
        Reveal $six
        Reveal $clist
        Click $six
        Away
        $edge = { Guard; $r = $clist.Current.BoundingRectangle; Region ([int]$r.X - (Px 3)) ([int]($r.Y + $r.Height / 2)) (Px 6) ([int]($r.Height / 4)) }
        $rest = & $edge
        try {
            Key '{TAB}'
            Shot 'menu-tab'
            Check 'Tab moves the focus to the next menu''s list' (IsFocused $clist) "$($AE::FocusedElement.Current.Name)"
            Check 'which highlights its first option' (Picked $cfirst)
            $ring = Changed $rest (& $edge)
            Check 'and draws its outline' ($ring -gt $Moved) "$ring sampled pixels differ"
        }
        finally { $rest.Dispose() }
    }

    # A browser scrolls a focused box by Page Down, Page Up and Space, which Base Web lets through; each is a letter of
    # type-ahead's too ("PageDown", "PageDown "), which matches nothing, keeps the highlight and scrolls it into view
    # (handleAlphaDown) before the browser's page: so Space after Page Down leaves the list a page down, and Page Up takes
    # it back to its top (MenuTests' Page_Down_and_Space). A page is Chromium's ScrollableArea::PageStep (APage). The long
    # list; how far it has scrolled, from where its first option is in it.
    Section 'menu: Page Down and Space scroll the focused list a page, and Page Up back' {
        Open 'Menu'
        $long = RawById 'Long'
        $list = PartOf $long 'List'
        Reveal $list
        $first = $long.FindFirst($TS::Descendants, (New-Object Windows.Automation.PropertyCondition $AE::ControlTypeProperty, $CT::ListItem))
        function Scrolled { $list.Current.BoundingRectangle.Y - $first.Current.BoundingRectangle.Y }
        $view = $list.Current.BoundingRectangle.Height
        $top = $list.Current.BoundingRectangle.Y
        Click $first
        Away
        Check 'a click on its first option highlights it' (Picked $first)
        $start = Scrolled
        Key '{PGDN}'
        $page = (Scrolled) - $start
        Shot 'menu-page-down'
        Check 'Page Down scrolls it a page' (APage $page $view (Px 2)) "$page px, of a view $view high"
        Check 'and moves no highlight' (Picked $first)
        Check 'nor the page' ($list.Current.BoundingRectangle.Y -eq $top) "$($list.Current.BoundingRectangle.Y) against $top"
        Key ' '
        $now = (Scrolled) - $start
        Check 'Space then leaves it a page down' ([math]::Abs($now - $page) -le 1) "$now px against $page"
        Key '{PGUP}'
        $now = (Scrolled) - $start
        Check 'and Page Up takes it back to its top' ([math]::Abs($now) -le 1) "$now px"
    }

    # child.tsx's file menu: an option with a child menu shows it at its right (maybe-child-menu.js: rightTop) while it is
    # highlighted. stateful-container.js: ArrowRight focuses the child menu shown, ArrowLeft the parent (handleArrowKey);
    # Escape in the child resets its parent (onEsc: resetParentMenu), which closes it. The list is focused by UI Automation,
    # not the mouse, as nested-menus.js lets every highlight go 200 ms after a mouse leaves the menus. An option with a child
    # menu is named by Base Web's parentMenuItemAriaLabel, so the options are taken by their place: Open Recent is the fifth.
    Section 'menu: a child menu by ArrowRight, ArrowLeft and Escape' {
        Open 'Menu'
        $child = RawById 'Child'
        $list = PartOf $child 'List'
        Reveal $list
        $options = @(ItemsIn $child $CT::ListItem)
        Check 'the file menu has its twelve options' ($options.Count -eq 12) "$($options.Count)"
        $recent = $options[4]
        Away
        $list.SetFocus()
        Start-Sleep -Milliseconds 300
        Check 'focused, it highlights its first option' (Picked $options[0])
        Key '{DOWN 4}'
        Check 'ArrowDown four times highlights Open Recent' (Picked $recent)
        $reopen = Nearest $CT::ListItem 'Reopen Closed Editor' $recent
        Shot 'menu-child'
        Check 'which shows its child menu' (Seen $reopen)
        if (Seen $reopen) {
            Check 'at its right' ($reopen.Current.BoundingRectangle.X -ge $recent.Current.BoundingRectangle.Right - (Px 1)) "$($reopen.Current.BoundingRectangle.X) against $($recent.Current.BoundingRectangle.Right)"
        }
        $baseui = Nearest $CT::ListItem '~/workspace/baseui' $recent
        Key '{RIGHT}'
        Check 'ArrowRight focuses the child menu, its first option highlighted' (Picked $reopen)
        Check 'and the parent''s isn''t, as the parent isn''t focused' (-not (Picked $recent))
        Key '{DOWN}'
        Check 'ArrowDown moves in the child menu' (Picked $baseui)
        Key '{LEFT}'
        Check 'ArrowLeft focuses the parent again, Open Recent highlighted' (Picked $recent)
        Check 'its child menu still shown' (Seen $reopen)
        Key '{RIGHT}'
        Check 'ArrowRight back into the child finds its highlight kept' (Picked $baseui)
        Key '{ESC}'
        Check 'Escape in the child closes it' (-not (Seen $reopen))
        Check 'and resets the parent: nothing highlighted' (@($options | Where-Object { Picked $_ }).Count -eq 0)
    }

    # nested-menus.js and stateful-container.js: the mouse over an option with a child menu highlights it, which shows the
    # child; over the child's options, the child's; back over the parent, the parent's option, which closes the child; and
    # 200 ms after the mouse has left every menu, each one's highlight is let go (handleMenuMouseLeave).
    Section 'menu: a child menu by the mouse, and the nested hover' {
        Open 'Menu'
        $child = RawById 'Child'
        Reveal (PartOf $child 'List')
        $options = @(ItemsIn $child $CT::ListItem)
        $recent = $options[4]
        Away
        $x, $y = Centre $recent
        MoveTo $x $y
        Start-Sleep -Milliseconds 400
        $reopen = Nearest $CT::ListItem 'Reopen Closed Editor' $recent
        Check 'the mouse over Open Recent highlights it' (Picked $recent)
        Check 'and shows its child menu' (Seen $reopen)
        $x, $y = Centre (Nearest $CT::ListItem '~/workspace/styletron' $recent)
        MoveTo $x $y
        Start-Sleep -Milliseconds 400
        Shot 'menu-child-hover'
        Check 'the mouse over an option of the child highlights it there' (Picked (Nearest $CT::ListItem '~/workspace/styletron' $recent))
        Check 'and the child stays shown' (Seen $reopen)
        $x, $y = Centre $options[0]
        MoveTo $x $y
        Start-Sleep -Milliseconds 400
        Check 'the mouse back over the parent''s first option highlights it' (Picked $options[0])
        Check 'and closes the child menu' (-not (Seen $reopen))
        Off
        Start-Sleep -Milliseconds 500
        Check '200 ms after the mouse has left the menus, its highlight is let go' (-not (Picked $options[0]))
    }

    # Base Web's select (docs/controls/Select), select-component.js: a click on the control focuses it and opens it
    # (openOnClick), and clicked again while focused toggles it (handleClick); a click on an option chooses it and closes it
    # (selectValue, closeOnSelect); the clear icon clears the value; a click outside closes it and lets the focus go
    # (handleClickOutside, handleBlur). The input is a combo box to UI Automation, expanded while open, named
    # "Selected <labels>. " (its aria-label); the dropdown's options are list items named by their labels.
    Section 'select: a click opens and closes it, a click on an option chooses it, the clear icon clears it, a click outside closes it' {
        Open 'Select'
        NoFooter
        $basic = RawById 'Basic'
        $combo = PartOf $basic 'Input'
        function Said { "$($combo.Current.Name)".Trim() }
        Check 'it starts closed, with no value' (((Expanded $combo) -ceq 'Collapsed') -and ((Said) -ceq '')) "$(Expanded $combo), '$(Said)'"
        Click $basic
        Shot 'select-open'
        Check 'a click opens it' ((Expanded $combo) -ceq 'Expanded') (Expanded $combo)
        Check 'and focuses its input' (IsFocused $combo) "$($AE::FocusedElement.Current.Name)"
        Check 'its dropdown lists the options' (Seen (Named $CT::ListItem 'Aqua'))
        Click $basic
        Check 'a second click closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        Click $basic
        Click (Named $CT::ListItem 'Aqua')
        Check 'a click on Aqua chooses it' ((Said) -ceq 'Selected Aqua.') "'$(Said)'"
        Check 'and closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        # Its ClearIcon part: shown once it has a value; not focusable in a select, so an image to UI Automation, not a button.
        $clear = PartOf $basic 'ClearIcon'
        Check 'its clear icon, shown with a value, is named Clear value' (Labelled $clear 'Clear value') "'$($clear.Current.Name)'"
        Click $clear
        Check 'a click on its clear icon clears it' ((Said) -ceq '') "'$(Said)'"
        Check 'and leaves it closed, focused' (((Expanded $combo) -ceq 'Collapsed') -and (IsFocused $combo)) "$(Expanded $combo), $($AE::FocusedElement.Current.Name)"
        Click $basic
        Check 'the next click opens it' ((Expanded $combo) -ceq 'Expanded') (Expanded $combo)
        $bx, $by = Blank $null
        ClickAt $bx $by
        Check 'a click outside closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        Check 'and lets the focus go' (-not (IsFocused $combo)) "$($AE::FocusedElement.Current.Name)"
    }

    # select-component.js's handleKeyDown: the arrows, Page Up and Down, Home and End open it while it is closed; Escape
    # closes it on its release (the dropdown popover's onEsc: closeMenu), leaving it focused, and while it is closed clears
    # its value (escapeClearsValue); Tab closes it and moves on. While open the dropdown's menu takes the keys
    # (keyboardControlNode): it highlights the value's option or the first, the arrows move it, Enter chooses. The next
    # tab stop is the search example's input: Base Web's select arrow and search icon take no focus.
    Section 'select: the keys open it, the arrows and Enter choose, Escape closes it and then clears it, Tab leaves it' {
        Open 'Select'
        $basic = RawById 'Basic'
        $combo = PartOf $basic 'Input'
        function Said { "$($combo.Current.Name)".Trim() }
        Click $basic
        Away
        Key '{ESC}'
        Check 'Escape closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        Check 'and leaves it focused' (IsFocused $combo) "$($AE::FocusedElement.Current.Name)"
        foreach ($k in '{UP}', '{PGDN}', '{PGUP}', '{HOME}', '{END}') {
            Key $k
            $state = Expanded $combo
            Key '{ESC}'
            Check "$k opens it" ($state -ceq 'Expanded') $state
        }
        Key '{DOWN}'
        Check 'ArrowDown opens it' ((Expanded $combo) -ceq 'Expanded') (Expanded $combo)
        Check 'its first option highlighted' (Picked (Named $CT::ListItem 'AliceBlue'))
        Key '{DOWN}'
        Check 'ArrowDown highlights the next' (Picked (Named $CT::ListItem 'AntiqueWhite'))
        Key '{ENTER}'
        Check 'Enter chooses it' ((Said) -ceq 'Selected AntiqueWhite.') "'$(Said)'"
        Check 'and closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        Key '{ESC}'
        Check 'Escape with it closed clears its value' ((Said) -ceq '') "'$(Said)'"
        Click $basic
        Key '{TAB}'
        $search = PartOf (RawById 'Search') 'Input'
        Check 'Tab closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
        Check 'and moves the focus to the next select''s input' (IsFocused $search) "$($AE::FocusedElement.Current.Name)"
        Check 'which a focus doesn''t open: openOnClick is a click''s' ((Expanded $search) -ceq 'Collapsed') (Expanded $search)
    }

    # select-component.js: typing filters the options (defaultFilterOptions: the text, trimmed, anywhere in a label, case
    # ignored) and Enter chooses the first; a creatable select offers what was typed as an option when nothing has that label
    # (getOptionLabel: "Create" and the text in quotes), and Enter chooses it.
    Section 'select: typing filters the options, and a creatable select offers what was typed' {
        Open 'Select'
        $basic = RawById 'Basic'
        $combo = PartOf $basic 'Input'
        function Shown { @(All $CT::ListItem | Unique | Where-Object { Seen $_ } | ForEach-Object { $_.Current.Name }) }
        Click $basic
        Away
        Key 'aq'
        Shot 'select-filtered'
        Check 'typing "aq" leaves Aqua and Aquamarine' (((Shown) -join ', ') -ceq 'Aqua, Aquamarine') ((Shown) -join ', ')
        Key '{ENTER}'
        Check 'and Enter chooses Aqua' ("$($combo.Current.Name)".Trim() -ceq 'Selected Aqua.') "'$($combo.Current.Name)'"
        $creatable = RawById 'Creatable'
        $made = PartOf $creatable 'Input'
        Click $creatable
        Away
        Key 'Teal'
        Check 'typing "Teal" in the creatable select offers one option, to create it' (@(Shown).Count -eq 1) ((Shown) -join ', ')
        Key '{ENTER}'
        Check 'and Enter chooses Teal' ("$($made.Current.Name)".Trim() -ceq 'Selected Teal.') "'$($made.Current.Name)'"
    }

    # The multi select's tags (multi-value.js, tag.js): each a button named "Remove <label>", focusable; Backspace on a focused
    # tag removes it (tag.js; known difference 4: the tag's alone, the same here as it is the last), and so does a click on
    # its action, which stops the click: the dropdown stays closed.
    Section 'select: Shift+Tab to a tag and Backspace remove it, and so does a click on its action' {
        Open 'Select'
        $multi = RawById 'SearchMulti'
        $combo = PartOf $multi 'Input'
        # The window's buttons in the select's box, as a search from the select came back partial (InsideOf), left to right.
        function Tags { @(InBox $multi $CT::Button | Where-Object { $_.Current.Name -clike 'Remove *' } | Unique | Sort-Object { $_.Current.BoundingRectangle.X }) }
        function Names { (Tags | ForEach-Object { $_.Current.Name }) -join ', ' }
        Check 'it starts with two tags' ((Names) -ceq 'Remove Aqua, Remove Azure') (Names)
        # At the empty end of its row of values, past the tags and the input, which is as wide as its text and 2 px.
        $row = (PartOf $multi 'ValueContainer').Current.BoundingRectangle
        ClickAt ([int]($row.Right - (Px 8))) ([int]($row.Y + $row.Height / 2))
        Away
        Key '{ESC}'
        Check 'a click on it focuses its input, and Escape closes the dropdown' (((Expanded $combo) -ceq 'Collapsed') -and (IsFocused $combo)) "$(Expanded $combo), $($AE::FocusedElement.Current.Name)"
        Key '+{TAB}'
        $azure = FirstNamed (Tags) 'Remove Azure'
        Shot 'select-tag-focused'
        Check 'Shift+Tab focuses the last tag' (IsFocused $azure) "$($AE::FocusedElement.Current.Name)"
        Key '{BACKSPACE}'
        Check 'Backspace on it removes it' ((Names) -ceq 'Remove Aqua') (Names)
        $aqua = FirstOf @(Tags)
        Click (PartOf $aqua 'Action')
        Check 'a click on the other''s action removes it' ((Names) -ceq '') (Names)
        Check 'and opens nothing' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
    }

    # select-component.js, a select that isn't searchable (native.tsx): a click toggles it (handleClick), and Space opens it
    # (handleKeyDown's 32, for a select that isn't searchable); its dropdown highlights its value's option; the arrows and
    # Enter choose. Its input's box is the combo box (known difference 8).
    Section 'select: a select that isn''t searchable opens by a click and by Space' {
        Open 'Select'
        $native = RawById 'Native'
        $box = PartOf $native 'InputContainer'
        Reveal $native
        function Said { "$($box.Current.Name)".Trim() }
        Check 'it starts with Aqua' ((Said) -ceq 'Selected Aqua.') "'$(Said)'"
        Click $native
        Check 'a click opens it' ((Expanded $box) -ceq 'Expanded') (Expanded $box)
        Click $native
        Check 'a second click closes it' ((Expanded $box) -ceq 'Collapsed') (Expanded $box)
        Away
        $box.SetFocus()
        Start-Sleep -Milliseconds 300
        Check 'focused, it stays closed' (((Expanded $box) -ceq 'Collapsed') -and (IsFocused $box)) "$(Expanded $box), $($AE::FocusedElement.Current.Name)"
        Key ' '
        Shot 'select-native-space'
        Check 'Space opens it' ((Expanded $box) -ceq 'Expanded') (Expanded $box)
        Check 'its value''s option highlighted' (Picked (Named $CT::ListItem 'Aqua'))
        Key '{DOWN}'
        Key '{ENTER}'
        Check 'ArrowDown and Enter choose the next' ((Said) -ceq 'Selected Aquamarine.') "'$(Said)'"
        Check 'and close it' ((Expanded $box) -ceq 'Collapsed') (Expanded $box)
    }

    # #166 (AnchorOutOfViewMode, Hide by default): an open dropdown whose select the wheel scrolls wholly out of the page's
    # view is hidden, and stays open, its layer still Escape's; scrolled back, it is drawn again where it was. Hidden, it draws
    # nothing: closing it changes nothing on the screen. The wheel is turned over the page below the dropdown.
    Section 'select: the dropdown hides as the wheel scrolls the select away, and shows again' {
        Open 'Select'
        NoFooter
        $basic = RawById 'Basic'
        $combo = PartOf $basic 'Input'
        Click $basic
        Away
        Check 'a click opens it' ((Expanded $combo) -ceq 'Expanded') (Expanded $combo)
        $dropdown = (PartNear 'Body' $basic).Current.BoundingRectangle
        $v = (PageScroller).Current.BoundingRectangle
        $wx = [int]($v.X + $v.Width / 2); $wy = [int]($v.Bottom - (Px 40))
        if ($wy -le $dropdown.Bottom) { throw "The dropdown reaches the view's foot ($($dropdown.Bottom)), so the wheel has nowhere to turn but over it" }
        $shown = RegionAt $dropdown
        $hidden = $null
        try {
            $notches = 0
            while ($basic.Current.BoundingRectangle.Bottom -ge $v.Y -and $notches -lt 10) { Wheel $wx $wy 1; $notches++ }
            Shot 'select-dropdown-hidden'
            Check 'the wheel scrolls the select wholly out of view' ($basic.Current.BoundingRectangle.Bottom -lt $v.Y) "after $notches notches"
            Check 'and its dropdown stays open' ((Expanded $combo) -ceq 'Expanded') (Expanded $combo)
            $hidden = RegionAt $dropdown
            Wheel $wx $wy (-$notches)
            $back = Changed $shown (RegionAt $dropdown)
            Check 'the wheel back draws the dropdown again where it was' ($back -lt $Same) "$back sampled pixels differ"
            Wheel $wx $wy $notches
            Key '{ESC}'
            Check 'scrolled away again, Escape closes it' ((Expanded $combo) -ceq 'Collapsed') (Expanded $combo)
            $closing = Changed $hidden (RegionAt $dropdown)
            Check 'and changes nothing drawn: hidden, it drew nothing' ($closing -lt $Same) "$closing sampled pixels differ"
        }
        finally { $shown.Dispose(); if ($hidden) { $hidden.Dispose() } }
    }

    # Base Web's tabs-motion (docs/controls/Tabs): a click on a tab chooses it; the highlight, absolutely placed at the active
    # tab (getLayoutParams), moves to it over timing400 on easeInOutQuinticCurve (StyledTabHighlight's $animate); a
    # disabled tab is a disabled button, which a click never chooses. UI Automation reads a tab as selected while it is the
    # active one (aria-selected). Where the highlight is, read from its own box, sampled as it moves.
    Section 'tabs: a click and a tap choose a tab, the highlight slides to it, and a disabled tab is never chosen' {
        Open 'Tabs'
        $basic = RawById 'Basic'
        $first = Among $basic $CT::TabItem 'First'
        $second = Among $basic $CT::TabItem 'Second'
        $third = Among $basic $CT::TabItem 'Third'
        $highlight = PartOf $basic 'TabHighlight'
        function Under { $highlight.Current.BoundingRectangle.X }
        Away
        $from = Under
        Check 'the first tab starts chosen, the highlight under it' ((Picked $first) -and [math]::Abs($from - $first.Current.BoundingRectangle.X) -le (Px 1)) "$from against $($first.Current.BoundingRectangle.X)"
        $to = $second.Current.BoundingRectangle.X
        $x, $y = Centre $second
        ClickNow $x $y
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $times = New-Object Collections.Generic.List[double]
        $samples = New-Object Collections.Generic.List[double]
        while ($clock.ElapsedMilliseconds -lt 900) { $samples.Add((Under)); $times.Add($clock.ElapsedMilliseconds); Start-Sleep -Milliseconds 10 }
        $reached = ReachedAt $times.ToArray() $samples.ToArray() $to (Px 1)
        "        the highlight from $from to $to, $($samples.Count) samples; there at $reached ms"
        Check 'a click on the second tab chooses it' (Picked $second)
        Check 'and the highlight ends under it' ([math]::Abs($samples[$samples.Count - 1] - $to) -le (Px 1)) "$($samples[$samples.Count - 1]) against $to"
        Check 'sliding there, not jumping' (Slid $samples.ToArray() $from $to (Px 2)) ((FirstOf $samples 12) -join ' ')
        Check 'over about 400 ms' ($reached -ge 200 -and $reached -le 700) "there at $reached ms"
        Away
        $tx, $ty = Centre $third
        Tap $tx $ty
        Check 'a tap chooses the third' (Picked $third)
        $disabled = RawById 'Disabled'
        $dfirst = Among $disabled $CT::TabItem 'First'
        $dsecond = Among $disabled $CT::TabItem 'Second'
        Reveal $dsecond
        Click $dsecond
        Check 'a click on a disabled tab chooses nothing' ((Picked $dfirst) -and -not (Picked $dsecond))
    }

    # tabs-motion's styled-components.js: a tab's :hover fill, backgroundSecondary, over timing200 (a mouse's; a finger never
    # hovers). Its keys (tabs.js's handleKeyDown): the arrows move the focus along the tabs, looping at the ends, and choose
    # the tab focused when activateOnFocus is on, as by default; with it off (keyboard-activation.tsx) Enter or Space
    # chooses, as a button's click. Only the active tab is a tab stop (tabIndex 0): Tab goes on to the next tabs'. A focused
    # tab's ring ($focusVisible): 3 px of borderAccent inside it.
    Section 'tabs: the mouse hovers a tab, the arrows move along them, Enter and Space choose, Tab leaves them, and the focus ring shows' {
        Open 'Tabs'
        $basic = RawById 'Basic'
        $first = Among $basic $CT::TabItem 'First'
        $second = Among $basic $CT::TabItem 'Second'
        $third = Among $basic $CT::TabItem 'Third'
        Away
        $rest = Look $second
        try {
            $x, $y = Centre $second
            MoveTo $x $y
            Start-Sleep -Milliseconds 400
            $hovered = Changed $rest (Look $second)
            Shot 'tabs-hover'
            Check 'the mouse over a tab tints it' ($hovered -gt $Moved) "$hovered sampled pixels differ"
            Away
            Start-Sleep -Milliseconds 300
            $left = Changed $rest (Look $second)
            Check 'and the tint goes when it leaves' ($left -lt $Same) "$left sampled pixels differ"
        }
        finally { $rest.Dispose() }

        Click $first
        Away
        Key '{RIGHT}'
        Check 'ArrowRight moves the focus to the next tab and chooses it' ((IsFocused $second) -and (Picked $second)) "$($AE::FocusedElement.Current.Name)"
        Key '{RIGHT}'
        Key '{RIGHT}'
        Check 'and from the last loops to the first' ((IsFocused $first) -and (Picked $first)) "$($AE::FocusedElement.Current.Name)"
        Key '{LEFT}'
        Check 'ArrowLeft from the first loops to the last' ((IsFocused $third) -and (Picked $third)) "$($AE::FocusedElement.Current.Name)"

        $manual = RawById 'Manual'
        $mfirst = Among $manual $CT::TabItem 'First'
        $msecond = Among $manual $CT::TabItem 'Second'
        $mthird = Among $manual $CT::TabItem 'Third'
        Key '{TAB}'
        Check 'Tab goes on to the next tabs'' active tab' (IsFocused $mfirst) "$($AE::FocusedElement.Current.Name)"
        $plain = Look $msecond
        try {
            Key '{RIGHT}'
            Shot 'tabs-focus-ring'
            Check 'there ArrowRight moves the focus to the next tab' (IsFocused $msecond) "$($AE::FocusedElement.Current.Name)"
            Check 'and chooses nothing, as activateOnFocus is off' ((Picked $mfirst) -and -not (Picked $msecond))
            $ring = Changed $plain (Look $msecond)
            Check 'and draws its focus ring' ($ring -gt $Moved) "$ring sampled pixels differ"
        }
        finally { $plain.Dispose() }
        Key '{ENTER}'
        Check 'Enter chooses it' (Picked $msecond)
        Key '{RIGHT}'
        Key ' '
        Check 'ArrowRight and Space choose the next' ((IsFocused $mthird) -and (Picked $mthird)) "$($AE::FocusedElement.Current.Name)"
    }

    # tabs-motion-scroll.scenario.tsx: twenty tabs, the ninth active, centred in the tab list on mount
    # (scrollParentToCentreTarget), the highlight under it. A finger's drag sideways along the tabs scrolls them and chooses
    # nothing; one mostly up that starts on them scrolls the page (docs/controls/Tabs). Each drag is held still before the
    # lift, so nothing carries on after it.
    Section 'tabs: the Scroll example opens with Nine centred, and a finger''s sideways drag scrolls the tabs, not the page' {
        Open 'Tabs'
        $scroll = RawById 'Scroll'
        $list = PartOf $scroll 'TabList'
        $nine = Among $scroll $CT::TabItem 'Nine'
        Reveal $list
        $l = $list.Current.BoundingRectangle
        $n = $nine.Current.BoundingRectangle
        Check 'Nine is chosen' (Picked $nine)
        Check 'and centred in the tab list' (Centred $n.X $n.Width $l.X $l.Width (Px 2)) "its middle $($n.X + $n.Width / 2) against $($l.X + $l.Width / 2)"
        $under = (PartOf $scroll 'TabHighlight').Current.BoundingRectangle.X
        Check 'the highlight under it' ([math]::Abs($under - $n.X) -le (Px 1)) "$under against $($n.X)"
        function Top { $list.Current.BoundingRectangle.Y }
        $top = Top
        $cx = [int]($l.X + $l.Width / 2 + (Px 80)); $cy = [int]($l.Y + $l.Height / 2)
        TouchDrag $cx $cy (-(Px 160)) 0 15 16 300
        Start-Sleep -Milliseconds 400
        Shot 'tabs-touch-drag'
        $moved = $n.X - $nine.Current.BoundingRectangle.X
        Check 'a finger''s drag sideways along the tabs scrolls them with it' ($moved -gt (Px 60) -and $moved -le (Px 170)) "$moved px of a 160 view px drag"
        Check 'and chooses nothing' (Picked $nine)
        Check 'and leaves the page' ((Top) -eq $top) "$(Top) against $top"
        TouchDrag $cx $cy 0 (-(Px 150)) 20 16 300
        Start-Sleep -Milliseconds 600
        Check 'a finger''s drag mostly up that starts on them scrolls the page' ((Top) -lt ($top - (Px 60))) "$(Top) against $top"
        Check 'and still chooses nothing' (Picked $nine)
    }

    Section 'The window can be resized' {
        $transform = $win.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern)
        Check 'the window says it can be resized' ($transform.Current.CanResize)
        # The pattern sets the window's outer size, title bar and all, so only the width is checked.
        $r = $win.Current.BoundingRectangle
        $transform.Resize($r.Width + 300, $r.Height)
        Start-Sleep -Milliseconds 500
        Open 'Theme'
        $line = $script:ready
        "        $line"
        $w, $h = PageOf $line
        # 300 pixels wider, less what the frame takes, which is far less than 100.
        Check 'once wider, the page is laid out wider' ($w -gt $WindowWidth + 200 / (ScalingOf $line)) "$line"
        Shot 'theme-resized'
        $transform.Resize($r.Width, $r.Height)
        Start-Sleep -Milliseconds 300
    }

    # A mistyped -Only would otherwise pass with nothing run.
    Check 'a section ran' ($script:sections -gt 0) "none is like '$Only'"
    Check 'the app is still running' (-not $p.HasExited)
}
# A run that stops (the app exits, the window never appears) is a failure too, in the report and its list, and then the
# error it was.
catch { Check "the run stopped: $($_.Exception.Message) at line $($_.InvocationInfo.ScriptLineNumber)" $false; throw }
finally {
    LetGo
    [void][RealInput]::SetCursorPos($cursor.X, $cursor.Y)
    if (-not $p.HasExited) { [void]$p.CloseMainWindow(); Start-Sleep -Milliseconds 500 }
    if (-not $p.HasExited) { $p.Kill() }
    # Every failure again at the end, with its section, where a cut output still shows it; and the report closed, after
    # an error or Ctrl+C too.
    if ($script:failed) {
        '== the failures, again'
        $script:failed | ForEach-Object { "  FAIL  $_" }
    }
    "$($script:checks - $script:failures) of $($script:checks) checks passed"
    "report in $report"
    Stop-Transcript | Out-Null
}

if ($script:failures -gt 0) { exit 1 }
