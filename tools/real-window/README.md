# tools/real-window

The desktop sample in a real window, with real input: the mouse, the keyboard and touch through Windows' touch injection.
Headless tests can't see everything: in Avonic, the first run of its version of this found a control bug that 1,486
tests had missed.

**It takes over the cursor and focus for a few seconds a page, so ask first** (PROCESS §2), and run it through the
desktop lease, which other projects' sessions share. It puts the cursor back and closes only the window it opened.

```powershell
node ~/.claude/device-lease/lease.js run desktop --who metered --for "real-window run" --idle-seconds 60 -- pwsh -NoProfile -File tools/real-window/drive.ps1
# the script alone:
pwsh -NoProfile -File tools/real-window/drive.ps1
# or, under Windows PowerShell 5.1:
powershell -ExecutionPolicy Bypass -File tools\real-window\drive.ps1
# only some sections, by their titles as -like patterns, comma-separated:
pwsh -NoProfile -File tools/real-window/drive.ps1 -Only 'switch*,radio*'
```

**Windows only**, by nature: it moves the real cursor through Win32 and finds the window through UI Automation. It is
written for PowerShell 7 (`pwsh`) and Windows PowerShell 5.1 alike. macOS and Fedora need another way in.

It builds the sample first, from the repo so that `global.json` picks the SDK, as `tools/android/run.ps1` does: a stale
build runs the old code, and fails checks the new code passes. `-Configuration Release` builds and runs Release instead
of Debug; only a Debug build has the cost line to check. `-NoBuild` runs the build as it is. **Close the sample first**
if it's open: it locks its files, so the script stops rather than build. Frames go to a new folder in the temp folder for
each run, which it prints, unless you pass `-Out`; the sample's standard output goes there too, as `stdout.txt`, and the
run's own report, every line it prints from the sample's start, as `report.txt` (#136), closed even when the run stops
on an error or Ctrl+C, so a failure can be read after the run
however much of its output a terminal or a tool kept. Every failure is listed again at the end, with its section. It
exits 1 if a check fails. The script never ends a pipeline with `Select-Object -First`, which stops it, as the transcript
records in a line of its own, `PS>TerminatingError(): "The pipeline has been stopped."`, once for each search (#182):
`helpers.ps1`'s `FirstOf`, or a `foreach` that returns, takes the first.

`-Only` runs the sections whose title is like the pattern, or like one of its comma-separated parts (`'switch*'`,
`'checkbox*,radio*'`); it fails if none is. The whole run is the gate.

**If something else keeps the focus, it stops sending input** rather than type into another app, and fails those checks.
It stops at once if the window doesn't fit on the screen. It never starts a press outside the sample's window; whatever
an error leaves held, the mouse button or a touch, it lets go of.

## A sample built elsewhere

`-Exe <path>` runs a sample built elsewhere and copied here, as it is, with no build; `-Configuration` says which
build it is. That is how a machine with no display runs it on a Windows machine over SSH: it publishes the sample for
`win-x64`, copies it and this folder across, and runs `drive.ps1 -Exe` there in the signed-in console session.

## What it does

- **Every page on the list,** with nothing to add for a new control: opens it with a real click, checks that the shell
  writes the page's ready line under its title, saves a frame, fails on a button, check box or radio with no size and, in a Debug build, on
  a missing cost line in the shell's footer, then clicks Back and checks the list is back. A page that throws fails on its own, and the pages after it still run. A page below the fold of a long list
  is opened through UI Automation instead: a click never goes outside the window. Titles are matched exactly, case and
  all, from each page's `[SamplePage]`.
- **The phone's view:** the Theme page's ready line,
  `METERED ready open=<ms>ms scaling=<s> view=<w>x<h> raw=<w>x<h> safe=<l>,<t>,<r>,<b> page=<w>x<h> title=<title>`, has to
  report a 390 × 788 page: `MainWindow`'s 390 × 844, less the shell's 56 bar, to the pixel. Windows gives a window whole
  pixels, so at 125 % a 390 page can come out at 389.6. Only `page=`, `scaling=` and `title=` are read.
- **Alt+Left,** Avalonia's back request on desktop, from a page to the list.
- **Light and Dark:** the bar's switch names the other variant, and the list's background changes, and changes back.
- **Resizing:** the window has to say it can be resized, and the page is laid out wider once the window is; then the
  window goes back to its size.

Then a section for each control with input of its own, on its sample page. A control is found by its `x:Name`, which
Avalonia gives UI Automation as its AutomationId, or by its text, which is its name there. A checkbox's or a switch's
state is read through UI Automation's toggle pattern; a page's line under a control, as its text. A labelled control is
pressed on its mark, at its start: its root is a flex row whose empty end takes no input. Pixels are compared as how
many of a region's sampled pixels differ: under 5 is the same, over 20 a change (`helpers.ps1`).

- **button:** the mouse over Primary draws its hover, which goes when it leaves; a held touch draws it pressed. Whether a
  lifted touch leaves anything drawn (a hover stuck after a tap) is counted only when it settles: Windows moves the cursor
  to a touch it injects, which hovers the button as the mouse would, and then it prints why it isn't counted. On this
  PC it never settles; a phone is where that is seen (`tools/android`). "Click to load" turns its spinner, and after
  `ButtonPage.LoadingFor` (2 s) is drawn as it was.
- **buttongroup:** taps and a click on the checkbox group's pills, read from the page's `Clicked` line.
- **checkbox:** the parent follows its two children, and UI Automation reads it indeterminate (`CheckboxAutomationPeer`);
  a click focuses a box, Space and an Enter on it toggle it; a held touch draws the backplate's pressed tint (#49: kept,
  where Base Web shows none), and the lift checks it.
- **radio:** the mouse hovers a radio; a held touch draws the pressed tint and leaves the checked one checked; a tap and a
  click select; Down and Up move the selection, wrapping.
- **switch:** a tap on its track, a click, Space and an Enter on it each toggle it, read from the page's `State` line and
  through UI Automation; an Enter pressed on the next switch, then let go once the
  focus is back on the first, toggles neither (#49); a held touch draws the pressed tint (#68).
- **progress bar:** the stepped bar's Next (a click) and Previous (a tap) move it a step; UI Automation reads its range,
  read only, and Base Web's name for it, "Step 2 of 5" (#53).
- **slider:** in the page's ScrollViewer, a touch drag across the first slider moves its thumb from 60 to 80 and leaves the
  page; a tap on its line puts it at 30; a drag mostly up the page, 150 view px up and a fifth of the line across, still
  moves it, to 50, and still leaves the page; a mouse drag moves it back to 20; and a touch drag up off the slider, on its
  heading, does scroll the page, so the first two prove something. Read from the page's `State` line (`Value: 60`).
- **input:** a click focuses the first input and what is typed goes in at its end (the page's `Value:` line and UI
  Automation's value pattern); Tab goes from the clearable input to its clear icon, to the password, to its mask toggle,
  and Shift+Tab back. The clear icon by a click, a tap and Space (which types no space), and Escape in the input, each
  clear it and leave the input focused. Enter in the password leaves it masked; Enter on its toggle and a click relabel it
  (`Show password text`, `Hide password text`) and draw the text unmasked, compared in the input's left half, and back. A
  click on the `@` enhancer and a tap on the `$` one focus their inputs (known difference 1 in `docs/controls/Input`).
  #94: a finger's drag up on an input scrolls the page, unfocused and focused, and leaves the caret where it was (a typed
  `Z` goes at the end); a tap on its first letter puts the caret there.
- **textarea:** a click focuses it and Enter starts a line; the clear icon by a click, and Escape, clear it. With the page
  scrolled just far enough to show the long text, so the page can still scroll on: a notch of the wheel scrolls the text
  and not the page, and a notch back undoes it; a finger's short drag scrolls the text partway, and a long one to its end
  with the page left where it was (latched); a drag that starts with the text at its end scrolls the page. Where the text
  is, from its own scroller's scroll pattern. The resize grip: a mouse drag makes it 40 wider and 30 taller, a finger's 30
  narrower and 20 shorter, within 2 view px, and neither moves the page.
- **popover** (#119, #175): the click example opens by a click on its anchor and closes by a second, by a press outside,
  by Escape's release (held, it stays open: `layers-manager.js`'s `onKeyUp`) and by Alt+Left, the page staying (#123). A
  mouse resting on the hover example opens it after 200 ms, not before; moved on to its body, it stays open; leaving it,
  it closes 200 ms later, not at once (`default-props.js`). Opened by Enter, its entrance has frames between closed and
  open (not counted when too few frames were taken in its first 150 ms to see its 0.1 s); its shadow is drawn below its
  body, outside its box. The dismiss example is closed by neither Escape nor a press outside, only by its button. #166
  (the page scrolls only some 150 view px, so "Always open" is the one popover it can scroll away): with the page scrolled
  until its anchor is out of view and its body's middle at the view's top, nothing is drawn over the bar, where its body
  would partly be had it followed its anchor; scrolled back, it is drawn where it was. At the page's end the overrides
  example's anchor is in view and its body shown beside it (the report lists every `Body` UI Automation sees, and a frame
  is kept); back at the top, its anchor below
  the view, Alt+Left passes over it, hidden, to the list (not counted if its anchor shows at the top).
- **tooltip** (#161): a mouse resting on the inline anchor opens it after 200 ms, not before, and leaving closes it 200 ms
  later, not at once, unless the mouse reaches its body. From the example open from the start, Tab opens the inline
  anchor's tooltip and closes the first; Tab on to the complex content's opens it (its link shown) and closes the inline
  one; Shift+Tab opens the inline one again and the complex content's stays open (autoFocus); Escape closes the top one,
  then the next. A click on a button anchor leaves its tooltip open.
- **menu** (#126): the mouse over the basic example's Item Two focuses its list and highlights it, Item Three (disabled)
  doesn't take the highlight, and a click highlights Item One. ArrowDown and ArrowUp (onto a disabled option too), End
  and Home, each scrolled into the list's view; type-ahead: `x` is Item Six, a capital `V` (with Shift) matches nothing,
  `v` is Item Five, `ele` Item Eleven. Tab from one list into the next highlights its first option and draws its outline.
  In the long list, Page Down scrolls a page (Chromium's page step: 87.5 % to all of the view) and moves no highlight,
  Space then leaves it a page down (a type-ahead letter scrolls the highlight back into view first), Page Up takes it
  back. The child menu: four ArrowDowns highlight Open Recent, which shows its child at its right; ArrowRight goes into it,
  ArrowLeft back, Escape in it closes it and resets the parent. By the mouse: over Open Recent shows it, over its option
  highlights that, back over the parent's first option closes it, and 200 ms after the mouse leaves no option is
  highlighted. An option is read as highlighted through UI Automation's selection item pattern (`aria-selected`).
- **select** (#133, #175): a click opens the basic select and focuses its input, a second closes it, a click on Aqua
  chooses it (its combo box named `Selected Aqua.`), its clear icon clears it, and a click outside closes it and lets the
  focus go; the clear icon is found by its part, `ClearIcon`, as a select's isn't focusable, so UI Automation reads it as
  an image. Escape closes it, focused; ArrowUp, Page Down, Page Up, Home, End and ArrowDown each open it; the arrows and
  Enter choose; Escape with it closed clears it; Tab closes it and focuses the next select, which stays closed. Typing
  `aq` leaves Aqua and Aquamarine, and Enter chooses Aqua; the creatable select offers one option for `Teal`, and Enter
  chooses it. The multi select's last tag by Shift+Tab and Backspace, and the other by a click on its action, are removed,
  the dropdown left closed. The select that isn't searchable toggles by a click and opens by Space, its value's option
  highlighted. #166: the wheel scrolls the basic select out of view with its dropdown open: still open, drawn again where
  it was when the wheel brings it back, and closed by Escape while hidden, which changes nothing drawn. Open and closed is
  the combo box's expand and collapse state.
- **tabs** (#159): a click chooses the second tab, the highlight sampled as it moves from under the first to under it,
  not jumping, there at about 400 ms (`timing400`); a tap chooses the third; a click on a disabled tab chooses nothing.
  The mouse over a tab tints it, and the tint goes. The arrows move the focus and the choice, looping at the ends; Tab
  goes on to the next tabs' active tab; there (`activateOnFocus` off) ArrowRight moves the focus and draws the focus
  ring without choosing, Enter and Space choose. The Scroll example opens with Nine chosen and centred, the highlight
  under it; a finger's drag sideways scrolls its tabs and chooses nothing, and one mostly up scrolls the page.

A control below the fold is brought into view through UI Automation's scroll pattern, which sends no input (`Reveal`,
just far enough; `ScrollToEnd`). A part inside a control, such as the clear icon or the mask toggle, is found inside it
by its type and its label (`Inner`); a menu's option, a tab or a popover's anchor inside the control a section found, by
its text (`Among`), which searches under the control in UI Automation's raw view, else the window's elements whose middle
is in the control's box (`InsideOf`, `InBox`): under a control that holds a popup (a Popover, a Tooltip, a Select), a
control-view search from it came back empty or partial on a real window, where the window's own searches didn't. Of the elements of a text, or a template's parts of a name (a popover's `Body`), the one closest to another (`Nearest`,
`PartNear`), as a popover's content is in the window's overlay layer, not inside its popover. A touch drag that a scroller
shouldn't carry on after the lift is held still for a moment first, so it ends with no speed for inertia. A check timed
from a mouse's move or a click moves it with no wait after (`MoveTo`, `Off`, `ClickNow`); a key whose press and release
do different things is held (`HoldKey`, `LetKeyGo`).

The input and textarea sections (#98) haven't been run against a real window yet: the first run is the coordinator's,
through the device lease. The popover, tooltip, menu, select and tabs sections (#193) had a first run on a real window:
all of Menu and Tabs passed, and the rest's failures were the script's own lookups, since changed.

**Look at the frames as well.** Most of what's wrong with a page isn't something it checks.

## Checking it without a run

`helpers.ps1` holds the script's pure helpers: the ready line's fields, `-Only`'s match, a page line's
values, the whole lines of a growing file, the pixel thresholds and the tap's verdict, and the sizes it expects; where an
input's start enhancer and its text are and where a textarea's grip is, from Base Web's lengths; a text's lines, where a
letter was typed, how much a box grew, and how far, in the scroll pattern's percent, a page has to scroll to show a box;
whether a box is centred, a scroll a browser's page, a sampled motion slid rather than jumped and when it arrived, and
how many frames of a motion are between its ends; and the first of a list (`FirstOf`).
`selftest.ps1` checks them on known answers, checks those sizes against `MainWindow.axaml` and `SampleShell.axaml` and
those lengths against the generated `Input.Parts.g.axaml` and `Textarea.Parts.g.axaml` and `Textarea.axaml`'s grip, and
checks the script as parsed: that it parses, that each section's title selects it alone, that every page it opens is in
the sample, and that every control a section finds is on that section's page or the shell: an `x:Name` for `ById` and
`ReadOut`, a quoted value (a `Content`, a `Text`, an `AutomationProperties.Name`, a menu item's `Label`, a tab's `Title`,
also set in the page's own code) for `Named`; for `Among`, `Nearest` and `Named`'s list items, any string in the page's
own code too, where it lists options and menus; that every
part `Inner` finds inside a control is named by a constant in `Metered.Controls` (BaseInput's `Clear value`, `Show password
text`); that every part `PartOf` and `PartNear` find is a `Name` in a control's template; and that neither it nor
`helpers.ps1` has a `Select-Object -First` or `-Index`. It takes no input and opens no window, so it runs on any OS, under pwsh 7 (and Windows PowerShell 5.1, as
`helpers.ps1` has to, since `drive.ps1` loads it under both). CI's `generated` job runs it on Linux, and its `real-window`
job on Windows under both:

```powershell
pwsh -NoProfile -File tools/real-window/selftest.ps1
```

## What it can't tell you

- **Scale** is whatever this PC's display is set to.
- **Windows only.** CI doesn't run it, as CI has no display.
- **Not a phone's touch.** Its touch is Windows' injected touch, through Avalonia's Win32 backend, with one contact; a
  phone's comes through Android (`:pointer-coarse` is set only there), and the phone is the real touch test
  (`tools/android`).
- **Not a phone's soft keyboard.** The input and textarea sections type with the real keyboard. A touch that focuses a
  text box may bring up Windows' touch keyboard on a PC set to show it, over the window, where a later press would miss;
  the caret, the selection handles and the soft keyboard under a finger are the phone's to show (#90).

The frames come from the screen, not `PrintWindow`, which offsets a window by its invisible border, and that looks like a
bug in the app. They are the window's client area: UI Automation reports that as the window's bounds.

Ported from Cornflower's `tools/real-window/` (`wdcossey/CornflowerUI`), which came from Avonic's: the window, the input,
touch, the pixel reads, the frames, the every-page loop, `-Only`, the pure helpers and the self-test. Metered's own: the
sections after the loop, the sizes read from the sample's XAML and the lengths from the themes, `Mark`, `After`,
`TapVerdict`, `Reveal`, `Inner` and the wheel.
