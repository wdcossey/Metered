# Performance

What the theme costs an app, and what stops that creeping up unnoticed: the style budget, the timing
trend, the sample's Debug line and the breakage runner. Some choices behind them are at the end.

## What it costs

Avalonia checks **every global style rule against every element**, in any app, even one that uses
none of these controls. It keeps no cache by type, and it visits nested rules whether or not the
parent matched. What that costs each element, measured here (#223), depends on how far an
alternative gets:

| One global rule, per element, as it joins the tree | Cost |
|---|---|
| An alternative stopped by the element's type (`Image.a` on a `TextBlock` or a `Border`) | **7.5 to 8.5 ns** each, nothing allocated |
| An alternative past its type (`TextBlock.a` on a `TextBlock`, `Border.a` on a `Border`) | **185 to 220 ns** each, and about 150 bytes |
| The rule itself, whatever its alternatives | under 40 ns, within the spread (the intercepts of the fits stopped by type read −17 to 35) |
| A descendant selector, its ancestor a type (`Grid TextBlock`) | **8.5 to 10.5 ns** an ancestor (the fit over every depth): 215 to 285 ns at a depth of 20 (23 ancestors), against 70 to 100 ns at a depth of 0 (3 ancestors) |
| A descendant selector, its ancestor a class (`.a TextBlock`) | **123 to 127 ns** an ancestor (the fit over every depth) and about 140 bytes: 2.9 to 3.0 µs and 3.5 KB at a depth of 20 (23 ancestors), against 0.6 to 0.7 µs and 0.7 KB at a depth of 0 (3 ancestors) |

An alternative that gets past the element's type costs some 25 times one that doesn't, and allocates:
its class can still be added to the element later, so it stays attached to watch for it (Avalonia
keeps nothing for one the type rules out). That is why the budget counts the alternatives past a
common element's type apart, and allows none that looks at every ancestor: a class on an ancestor is
watched on each one. For scale, a `TextBlock` takes 1.8 to 1.9 µs to join the tree with no rule (a
`Border` 1.5 to 1.7), and 16.9 to 17.2 µs whole: what the trend's benchmark times, a window of them
opened, laid out and drawn once, per element, measured on the same machine (#240, below). At the
limits, 10 alternatives of which 5 get past a `TextBlock`'s type, a `TextBlock` would pay 0.96 to
1.14 µs by the fitted slopes (5 × 185 to 220 ns, and 5 × 7.5 to 8.5 ns; no point was measured at 5,
and one under 10 is within the noise): 5.6 to 6.8 % of its whole cost, about 6 % (by the slopes,
kept 2026-12-03 (second decisions page of 2026-12-03)). Both figures are from that one machine,
though from separate runs (the spike's chain one `Border` deeper).

**How it was measured.** `Spikes/GlobalRuleCostSpike`, by hand, in Release, with Avalonia's
diagnostics off as an app has them:

```sh
METERED_BENCH=1 dotnet test tests/Metered.Tests -c Release --filter FullyQualifiedName~GlobalRuleCost
```

5,000 of an element, in a `StackPanel` built off the tree, join a shown headless window as the child
of a host `Border` under a chain of `Border`s (20 for the alternatives, so 21 above the panel, one
more than the trend's benchmark; 0 to 20 for the descendant selectors, the depth given), the rule in
the window's `Styles`. The stopwatch times only the joining, where
Avalonia styles each element, not layout or drawing, which a rule that matches nothing doesn't
change. Each of 25 rounds, after 4 to warm up, times the same scene without the rule and with it,
in alternating order; a point is the median of the paired differences per element. The alternatives
are 1, 2, 5, 10, 20, 50, 100 and 200 classes on one type, in one rule, and the slope per alternative
is a least-squares fit over them; a descendant selector's is a fit over the logical ancestors (the
`Border`s, the host `Border`, the `StackPanel` and the window), so it is a little steeper than a line
through the two ends: the cost doesn't grow evenly over the small depths (0 and 1 read the same). Allocation is
`GC.GetAllocatedBytesForCurrentThread`, the same in every run. The spike takes about six minutes.

Measured 2026-12-03 on Linux with 8 logical processors of a desktop-class x64 CPU,
.NET 10.0.15, Avalonia 12.1.4, the load average 1 to 2 and nothing else of ours running; five runs,
whose ranges are the table's. The whole `TextBlock` was measured there the same day by the trend's
benchmark (its command below, Release, headless, the load average 1 to 1.5), five runs: the first
figure of its `TextBlock` cell, without `BaseTheme`, read 16.9, 17.0, 16.9, 17.2 and 16.9 µs. Those
runs stay out of the trend, which is another machine's (kept 2026-12-03, second decisions page of
2026-12-03). With `BaseTheme` they read 1.1 to 1.4 µs more, where the trend's machine reads 0.3 to
0.5 (below): left unexplained, with no issue (kept 2026-12-03, second decisions page of 2026-12-03). Within a run the quartiles of a point spread
by about ±100 ns at the small counts (so a point under 10 alternatives stopped by type is within the noise, and the slope
comes from the larger counts) and by a few per cent at the large ones. Up to 20 alternatives past
the type, the slope reads 206 to 246 ns and the intercept below zero: the cost per alternative grows
a little between 10 and 20 (1.5 to 1.8 µs at 10, 4.2 to 5.0 µs at 20, in every run), not explained
yet, and left so (2026-12-03): it doesn't matter at today's 0 alternatives. These figures replace an earlier measurement made outside this repository (about 30 ns an
alternative, and 385 ns for a descendant selector at a depth of 20 against 27): that one didn't
tell an alternative stopped by its type from one past it, and the descendant figure falls between
an ancestor by type's and an ancestor by class's.

**Rules inside a `ControlTheme` aren't global**: they cost only the controls that use the theme.
All of Metered's styling is in `ControlTheme`s: a control's template, and each part's
`{Component}.Styled{Part}` (ADR 0001). `BaseTheme` holds resource dictionaries and no rule at all.
`StyleBudgetTests.A_ControlThemes_Rules_Are_Not_Checked_Against_Other_Elements` holds that such
rules stay free for everything else.

## The budget

`StyleBudgetTests` counts `BaseTheme`'s global rules, through Avalonia's own trace, and fails CI when:

| Check | Now | Limit |
|---|---|---|
| Alternatives in all global rules | 0 | 10 |
| Alternatives getting past a `TextBlock`'s type | 0 | 5 |
| Alternatives getting past the type of any other common element, at most | 0 | 5 |
| Alternatives that look at every ancestor of a common element | 0 | 0 |

The common elements are `TextBlock`, `Border`, `Panel`, `StackPanel`, `Grid`, `DockPanel`, `Image`,
Avalonia's `Button`, `ScrollViewer` and `ContentPresenter`. Each is counted alone: the trace listens
only while the element joins the tree, and keeps only checks of the theme's global rules, as
Avalonia reports a `ControlTheme`'s own checks through the same activity.

The trace needs Avalonia's diagnostics, which the tests turn on as their assembly loads
(`TestApp.EnableDiagnostics`). It refuses to run with them off, as they are when `METERED_BENCH` is
set, since it would see nothing and every budget would pass. So run the cost spike and its profile on
their own (the profile takes about three minutes):

```sh
METERED_BENCH=1 dotnet test tests/Metered.Tests -c Release --filter FullyQualifiedName~StyleCost
```

**When a control goes over,** the failure lists the largest rules. First see whether the rule can
move into the control's `ControlTheme`. If not, raise the limit in `StyleBudgetTests` in that
commit, on purpose, and say so in its message, with the new total (`CLAUDE.md`, rule 6).

**100 alternatives is a checkpoint**: 0.7 to 0.9 µs per element if every one is stopped by the
element's type, and 18.7 to 20.3 µs, about 1.1 to 1.2 times a `TextBlock`'s whole cost (16.9 to 17.2 µs), for each kind of element they
all get past (the spike's points at 100, both elements, five runs). A test stops the limit going past it; at that point, measure on a phone
before going on.

## What the budget doesn't cover

**A control's own cost.** None of a Button's styles is global, so the budget reads 0 beside it; it
only keeps the cost from spreading to elements that aren't ours. Virtualising and scrolling aren't
measured.

`StyleCostProfile` (spike 2) opens 300 of an element in a window, 41 runs with the variants in a new
order each run, and times each phase in the UI thread's own CPU cycles (Windows'
`QueryThreadCycleTime`, which other processes don't add to), once with the GC as an app has it and
once inside a no-GC region; allocation is `GC.GetAllocatedBytesForCurrentThread`, the same every
run. Each ablation switches one thing off for the test only, through the window's resources or a
subclass, so the difference is that thing's cost. Measured 2026-11-16 on one Windows desktop, with two
other agents building and testing on it; a run's quartiles spread by 20 to 60 kcycles without the
GC, 70 to 300 with it, and the Button's median held within 3 % across runs (four with the GC, two
without). Two reruns at review, under more load, put the Button at 1,198 and 1,322 kcycles without
the GC (+2 % and +13 %, the floor up as much in the second) and at 2,124 and 2,073 with it; each
row's share of the Button held. Rows marked † changed at review and are from the second rerun: read
them as a share of its Button, 1,322.

| A default Button, per element | kcycles, no GC | KB |
|---|---|---|
| TextBlock (the floor) | 297 | 9 |
| **Button** (with the GC: 2,136 kcycles, about 600 µs, of which 206 µs GC pauses) | **1,170** | **174** |
| Its template's `Build` alone, unstyled † | 45 | 28 |
| Its parts' six themes without their 121 styles, their own setters kept † | −563 (43 %) | −94 (54 %) |
| The 114 state styles a default Button doesn't match (of 121) | −370 | −78 |
| The other six kinds' styles alone | −208 | −50 |
| Those of other kinds, sizes and shapes | −269 | −60 |
| Every `DynamicResource` setter given its resource's value instead: the bindings alone, the look kept † | −104 (8 %) | −27 (15 %) |
| The spinner's theme, and its container's five state styles | −103 | −18 |
| The spinner's turning `Animation`, alone | −45, within the spread (−19 in the second rerun) | −7 |
| The pseudoclasses' mirroring (`Parts.Attach` is 100 kcycles, the matched styles taking effect) | −239, with what the matched styles draw | −9 |
| Mirroring before the parts are styled, in place of after (the parts are then attached twice; the second pass, 8 kcycles, is counted) | −30, within the spread | +0.5 |

**Where it goes.** Nearly half of a Button's work and more than half its allocation is its parts'
themes' styles, and most of that is state styles it doesn't match: Avalonia instances every style of a
`ControlTheme` on every element that uses it, at about 3 kcycles and 0.7 KB each (spike 2's
finding). The allocation then costs again in the GC: in a page of 300, its pauses are a third of the
time, and they fall in steps as the allocation crosses the GC's budget. The mirrored pseudoclasses
cost what the matched styles cost to take effect, which they would cost at any time; the rest of the
gap to the floor is the template's ten elements, their measure, and drawing the fill and shadow.

**Not reduced.** Nothing within ADR 0001 removes the state styles: a theme of one part is one
`ControlTheme`, all of whose styles Avalonia instances. Two designs would, and both change the ADR:

- **A part's theme copied without the styles its control's kind, size and shape can't match**,
  cached per theme and combination as an override's copy is (ADR item 5), and copied again when
  one of them changes: 23 % of the work and 35 % of the allocation (35 % of the time with the GC),
  measured as "those of other kinds, sizes and shapes" above.
  The part's `Theme` would no longer be the `Styled{Part}` resource itself.
- **Kind and state chosen in code** (Base Web's style functions as code, setting token keys), the
  theme keeping only what a Button matches: at most 32 % and 45 %, measured with the matching styles
  alone. It gives up item 3, states as pseudoclass styles that an override's state styles meet in
  the cascade.

Smaller ones within the ADR were left: comma selectors for the styles that set the same values
(5 fewer of 121), and the spinner's animation (2 to 4 %, within the spread), whose look lives in its
theme.

## The trend

Run by hand at each roll-up, on the same machine, and add a row: a CI machine's timings would mean
nothing. `METERED_BENCH` names the file the row is appended to (any other value, such as the
spikes' `1`, leaves the benchmark alone), and leaves Avalonia's diagnostics off, as an app has them:

```sh
METERED_BENCH=/absolute/path/row.md dotnet test tests/Metered.Tests -c Release --filter FullyQualifiedName~StyleCostBenchmark
```

`StyleCostBenchmark` alternates with and without `BaseTheme`, 25 rounds after 4 to
warm up, attaching 5,000 elements at a depth of 20; times are µs per element, the median. *Rules* and
*Alternatives* are `BaseTheme`'s global rules. *Button* is a default Metered `Button`, 500 to a window,
with `BaseTheme` (it has no look without it): what a control's own cost comes to, which the budget
doesn't see. A row can go straight in the table.

| When | Rules | Alternatives | `TextBlock` | `Border` | `Button` |
|---|---|---|---|---|---|
| 2026-11-16, the pilot and the sample (#7) | 0 | 0 | 19.2 to 19.7 (+0.5) | 2.9 to 3.2 (+0.3) | 545 |

The first row is the pilot's end, with no global rule. Even so, a `TextBlock` or a `Border` costs
0.3 to 0.5 µs more beside the theme, in both runs made for it (the second: 18.8 to 19.1 (+0.3),
2.8 to 3.3 (+0.5), 554); not explained yet. A Button is about half a millisecond, as spike 2 found.
Measured on one Windows desktop with two other agents building and testing on it, so the absolute
times are higher than a quiet machine's.

## In a Debug build

The sample's shell (`SampleShell`) writes a line for each page it opens, of what it cost to its first
drawn frame, so a control's page has no code for it: on standard output after the page's ready line,
as `METERED cost <line>`, and in a footer laid over the page's foot, wrapped to the view's width. The
footer takes nothing from the page's size, and the bar has one height in every build, so a page's size
doesn't change with the build or with the line. A tap on the footer hides it, until the next page:

```
METERED cost Button: 196 ms, 326 elements, 3 rules (3), layout 61.0, render 29.8
```

(The Button page, the first opened in a headless Debug run, so its time has the JIT in it.)

The time is the shell's own, from before the page is made to its first drawn frame, the same as its
ready line's `open=`; for a page shown before the shell is in a window (a phone's start page), the time
it took to make and then from the shell's joining the window, not the platform's start between. Nor does it
count a wait for the view's size: a page whose view has none yet (Android's 1 × 1 placeholder before its
surface) waits for one, up to 10 s, and the wait is left out; the frames after the size arrives are counted (#37).
*Elements* is the page's visual tree. *Rules* are the global rules the page is
checked against (the application's, and those of the page and its logical ancestors), with their
alternatives in brackets: the three are the shell's own, its headings, its labels and the margin
between buttons in a `WrapPanel`, which every element of every page pays; `SimpleTheme` and
`BaseTheme` have none. *Layout* (measure and arrange) and *render* (the UI thread's, not the compositor's,
which Avalonia meters apart) are Avalonia's own meter (`Avalonia.Diagnostic.Meter`),
which each head turns on in Debug before Avalonia starts (`PerformanceMonitor.EnableDiagnostics`);
without it the line says so rather than show zeros. A monitor hears every measurement in the
process, so one lives only while its page opens. Release builds write only the ready line.
On a phone, `tools/android/run.ps1 -Configuration Debug -Page <title> -Reopen <n>` is to read the
line from logcat for the cold start and for each warm reopen from the list; the cold one includes
the app's start and the JIT, so a page's cost is the reopens'
([`tools/android/README.md`](../../tools/android/README.md), which has the first phone's numbers: #29, #10).

## Breakage runs

`tools/breakage/run.cs` breaks each behaviour on its own, in a fresh clone, and checks that a test
goes red. A test that can't fail proves nothing. It is a C# file-based app (#248): the .NET SDK runs
it, with nothing else to install.

```sh
git clone <this repo> <temp folder>
dotnet run tools/breakage/run.cs -- <temp folder> <list.json> <results.txt> "<test filter>"
```

The list is JSON, an array of `[name, file, text to find, text to put there]`. It and the meaning
of each result are in the app's header. A list written for the Node runner (`list.js`, before #248)
becomes one with `node -e "console.log(JSON.stringify(require('./list.js'), null, 1))" > list.json`.
It finds the clone's one `*.Tests.csproj` under `tests/` unless one is named. A run that times out
(10 minutes, or `BREAKAGE_TIMEOUT_MS`) has whatever it left running from the clone killed, so a
hung test host can't lock the next build; `-- --kill-strays <temp folder>` does only that, for a
run stopped by hand. It never kills itself or anything that started it: `dotnet run`, which built
and started it, has the clone's path on its command line too, as may a shell or a script. On Linux
and macOS it matches the clone's path literally and whole. On Windows it matches the path as a
`-like` wildcard and a prefix, so a clone at `C:\tmp\clone` also matches `C:\tmp\clone2` (#24).
Until #24 is fixed, give parallel runs on Windows clone paths where neither is a prefix of the
other. The clone needs no `npm install`: the tests read the committed oracle.
`dotnet run tools/breakage/strays.test.cs` tests the kill on real processes; CI runs it on Linux
(`generated`) and on Windows (`real-window`).

Kept 2026-12-03 (third decisions page): on Windows too it spares itself and its ancestors (from the
same process snapshot); the lists are JSON; `--kill-strays` stays; and a run that times out sends
`dotnet` SIGTERM (on Linux and macOS; Windows has only the one way), then kills it after 10 s.

Run on 2026-11-16 against the colour guard, the census, the trace, the budget and the discovery
tests: 10 breaks, all caught (one of them on a second run, as its text to find was mistyped in the
list and the runner reported it not applied).

## Choices

- **`StyleCensus` lives in the sample** (`samples/Metered.Sample/Diagnostics/`), for the Debug line;
  the tests reach it through a global using.
- **No exemption for our own controls after a descendant combinator.** Metered's `Button` shares its
  name with Avalonia's, so a rule can't be told apart by name, and no global rule is needed.
- **The trend has a `Button` column**: a Metered control's cost is its own, not global.
- **The ready line has no page transition to wait for**: Base Web has none, so a page takes the
  list's place at once, and the line follows its first frame.
