# Checks drive.ps1 without running it: its pure helpers (helpers.ps1) on known answers, the sizes it expects against the
# sample's XAML, and the script itself as parsed: that it parses, that each section's title selects it alone under -Only,
# and that every page it opens and every control it finds by name is in the sample. Takes no input and opens no window, so
# it runs on any OS, as CI's generated job runs it:
#   pwsh -NoProfile -File tools/real-window/selftest.ps1
# Exits 1 if a check fails. From Cornflower's tools/real-window/selftest.ps1.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'helpers.ps1')

$script:failures = 0
$script:checks = 0

'== the helpers'
$line = 'METERED ready open=212ms scaling=1.25 view=390x844 raw=488x1055 safe=0,0,0,0 page=389.6x788 title=a page, with spaces'
$w, $h = PageOf $line
Check 'PageOf reads page=, not view=' (($w -eq 389.6) -and ($h -eq 788)) "$w x $h"
Check 'ScalingOf reads scaling=' ((ScalingOf $line) -eq 1.25) (ScalingOf $line)
Check 'ScalingOf is 1 without it' ((ScalingOf 'METERED ready open=1ms') -eq 1)
Check 'TitleOf reads the title to the end, spaces and all' ((TitleOf $line) -ceq 'a page, with spaces') (TitleOf $line)
Check 'WithinAPixel takes 389.6 for 390 at 1.25' (WithinAPixel 389.6 390 1.25)
Check 'but not 388.8 (a pixel and a half)' (-not (WithinAPixel 388.8 390 1.25))
Check 'Literal escapes a pattern' (('a*b' -like (Literal 'a*b')) -and -not ('axb' -like (Literal 'a*b')))
# FirstOf takes what Select-Object -First takes (#182).
$taken = @(FirstOf @('a', 'b', 'c'))
Check 'FirstOf takes the first of several' (($taken.Count -eq 1) -and ($taken[0] -ceq 'a')) ($taken -join ', ')
Check 'FirstOf takes the one there is, and nothing of none' (((FirstOf @('a')) -ceq 'a') -and (@(FirstOf @()).Count -eq 0))
$taken = @(FirstOf (1..20) 12)
Check 'FirstOf takes the first $count in order, or all of fewer' (($taken.Count -eq 12) -and ($taken[0] -eq 1) -and ($taken[11] -eq 12) -and (@(FirstOf @(1, 2, 3) 12).Count -eq 3)) ($taken -join ' ')
$taken = @(FirstOf @(@(1, 2), @(3, 4)))
Check 'FirstOf keeps an item that is a list whole' (($taken.Count -eq 1) -and ($taken[0].Count -eq 2) -and ($taken[0][1] -eq 2)) "$($taken.Count) items"
# The Android head's line, from tools/android/fixtures: the same fields, so one reader serves both.
$phone = 'METERED ready open=1265ms scaling=2.625 view=411.43x914.29 raw=1080x2400 safe=0,50.29,0,24 page=411.43x784 title=Button'
$pw, $ph = PageOf $phone
Check 'the phone''s line reads the same' (($pw -eq 411.43) -and ($ph -eq 784) -and ((ScalingOf $phone) -eq 2.625) -and ((TitleOf $phone) -ceq 'Button'))

Check 'Selected takes * for every title' (Selected 'switch: anything' '*')
Check 'Selected takes one of several patterns' (Selected 'switch: a tap' 'radio*, switch*')
Check 'Selected leaves a title no pattern is like' (-not (Selected 'switch: a tap' 'radio*,checkbox*'))
Check 'Selected takes a title with a comma, by itself' (Selected 'one, two' 'one, two')
Check 'Selected ignores an empty part' (-not (Selected 'x' 'a,,b'))

Check 'Inside is inside' (Inside 0 0 10 10 5 5)
Check 'Inside leaves out the edges' (-not (Inside 0 0 10 10 0 5) -and -not (Inside 0 0 10 10 5 10))
Check 'Inside leaves out a point beyond them' (-not (Inside 0 0 10 10 11 5))

$whole = @(WholeLines "one`r`ntwo`nthree, still being writ")
Check 'WholeLines leaves out a last line with no line break yet' (($whole.Count -eq 2) -and ($whole[0] -ceq 'one') -and ($whole[1] -ceq 'two')) ($whole -join ' | ')
Check 'WholeLines keeps every line that ends in one' (@(WholeLines "a`nb`n").Count -eq 2)
Check 'WholeLines is nothing for a text with no line break, or none' ((@(WholeLines 'partial').Count -eq 0) -and (@(WholeLines '').Count -eq 0))

Check 'After reads a line''s one value' ((After 'Selected: 3' 'Selected') -ceq '3') (After 'Selected: 3' 'Selected')
$group = 'Clicked: 1; selected: 1, 2'
Check 'After reads each of two, by its label, case and all' (((After $group 'Clicked') -ceq '1') -and ((After $group 'selected') -ceq '1, 2')) "$(After $group 'Clicked') / $(After $group 'selected')"
Check 'After is nothing for a label not there' (($null -eq (After $group 'Selected')) -and ($null -eq (After 'Clicked: none' 'selected')))
Check 'After reads an empty selection as empty' ((After 'Clicked: 0; selected: ' 'selected') -ceq '') "'$(After 'Clicked: 0; selected: ' 'selected')'"

$path = @(DragPath 10 20 30 -60 3)
Check 'DragPath ends where the drag does, in even steps' (($path.Count -eq 3) -and ($path[0].X -eq 20) -and ($path[0].Y -eq 0) -and ($path[2].X -eq 40) -and ($path[2].Y -eq -40)) (($path | ForEach-Object { "$($_.X),$($_.Y)" }) -join ' ')
$sx, $sy = SliderAt 100 200 350 1 50
Check 'SliderAt puts 50 in the middle of the line, on it' (($sx -eq 275) -and ($sy -eq 217)) "$sx, $sy"
$sx, $sy = SliderAt 100 200 700 2 0
Check 'SliderAt puts the minimum at the line''s start, at a scaling of 2' (($sx -eq 132) -and ($sy -eq 234)) "$sx, $sy"
$sx, $null = SliderAt 0 0 350 1 300 -300 300
Check 'SliderAt reads a custom minimum and maximum' ($sx -eq 334) "$sx"
Check 'TapVerdict: a look back at its rest is at rest' (((TapVerdict 100 0 $false) -eq 'at rest') -and ((TapVerdict 100 ($Same - 1) $true) -eq 'at rest'))
Check 'TapVerdict: still drawn, the cursor off it, is left drawn' ((TapVerdict 100 50 $false) -eq 'left drawn')
Check 'TapVerdict: between the same and the moved settles nothing' (((TapVerdict 100 $Same $false) -eq 'unsettled') -and ((TapVerdict 100 $Moved $false) -eq 'unsettled'))
Check 'TapVerdict: still drawn with the cursor on it is not settled' ((TapVerdict 100 50 $true) -like 'drawn, but*')
Check 'TapVerdict: a hover the samples don''t show settles nothing' ((TapVerdict $Moved 50 $false) -eq 'unsettled')
Check 'the same is under the moved' ($Same -lt $Moved)

$ex, $ey = EnhancerAt 100 200 48 1
Check 'EnhancerAt is past the border, the root''s padding and the enhancer''s own, half way down' (($ex -eq 124) -and ($ey -eq 224)) "$ex, $ey"
$ex, $ey = EnhancerAt 100 200 96 2
Check 'EnhancerAt scales its lengths, not the box' (($ex -eq 148) -and ($ey -eq 248)) "$ex, $ey"
$tx, $ty = TextAt 100 200 48 1
Check 'TextAt is 2 view px into the text, past the border and its padding' (($tx -eq 118) -and ($ty -eq 224)) "$tx, $ty"
$tx, $null = TextAt 0 0 48 1.25 0
Check 'TextAt scales, and takes how far in' ($tx -eq 20) "$tx"
$gx, $gy = GripAt 300 400 1
Check 'GripAt is the grip''s middle, inside the border, in the end corner' (($gx -eq 290) -and ($gy -eq 390)) "$gx, $gy"
$gx, $gy = GripAt 300 400 2
Check 'GripAt scales' (($gx -eq 280) -and ($gy -eq 380)) "$gx, $gy"
Check 'Grew takes a growth within its tolerance' ((Grew 100 141 40 2) -and (Grew 100 70 -30 2))
Check 'Grew leaves one beyond it, or the wrong way' (-not (Grew 100 137 40 2) -and -not (Grew 100 130 -30 2))
$lines = @(LinesOf "one`r`ntwo")
Check 'LinesOf splits at CR LF' (($lines.Count -eq 2) -and ($lines[0] -ceq 'one') -and ($lines[1] -ceq 'two')) ($lines -join ' | ')
Check 'LinesOf splits at LF, and keeps an empty text one line' ((@(LinesOf "a`nb").Count -eq 2) -and (@(LinesOf '').Count -eq 1))
Check 'InsertedAt reads where a letter went in' (((InsertedAt 'Clear me!Z' 'YClear me!Z' 'Y') -eq 0) -and ((InsertedAt 'Clear me!Z' 'CYlear me!Z' 'Y') -eq 1) -and ((InsertedAt 'Clear me!Z' 'Clear me!ZY' 'Y') -eq 10))
Check 'InsertedAt is -1 when the rest has changed' (((InsertedAt 'Clear me!Z' 'Ylear me!Z' 'Y') -eq -1) -and ((InsertedAt 'Clear me!Z' 'Clear me!Z' 'Y') -eq -1))
Check 'Wholly takes a box within the area, edges and all' ((Wholly 10 20 0 100) -and (Wholly 0 100 0 100))
Check 'Wholly leaves one over either edge' (-not (Wholly -1 20 0 100) -and -not (Wholly 10 101 0 100))
Check 'ScrollBy is nothing for a box that shows' ((ScrollBy 10 20 0 100 4) -eq 0)
Check 'ScrollBy scrolls down to a box below, with the margin' ((ScrollBy 90 120 0 100 4) -eq 24) (ScrollBy 90 120 0 100 4)
Check 'ScrollBy scrolls up to a box above, by its top' ((ScrollBy -30 200 0 100 4) -eq -34) (ScrollBy -30 200 0 100 4)
Check 'ScrollPercentFor: a view half of what it scrolls, 400 high, scrolls 400; 100 of it is 25 %' ((ScrollPercentFor 0 50 400 100) -eq 25) (ScrollPercentFor 0 50 400 100)
Check 'ScrollPercentFor goes back, too' ((ScrollPercentFor 50 50 400 -100) -eq 25) (ScrollPercentFor 50 50 400 -100)
Check 'ScrollPercentFor stops at either end' (((ScrollPercentFor 90 50 400 100) -eq 100) -and ((ScrollPercentFor 10 50 400 -100) -eq 0))
Check 'RoomLeft: a quarter of the way down a view that scrolls 400, 300 are left' ((RoomLeft 25 50 400) -eq 300) (RoomLeft 25 50 400)
Check 'RoomLeft is nothing at the end, or for a view that can''t scroll' (((RoomLeft 100 50 400) -eq 0) -and ((RoomLeft 0 100 400) -eq 0) -and ((RoomLeft -1 50 400) -eq 0))
Check 'ScrollPercentFor leaves a view that can''t scroll' (((ScrollPercentFor 0 100 400 100) -eq 0) -and ((ScrollPercentFor -1 50 400 100) -eq -1))
Check 'Apart is the distance between two points' ((Apart 0 0 3 4) -eq 5) (Apart 0 0 3 4)
Check 'Centred takes a box whose middle is the area''s' ((Centred 100 50 0 250 1) -and (Centred 101 50 0 250 1))
Check 'Centred leaves one off it by more than the tolerance' (-not (Centred 100 50 0 240 1))
# A view of 516: Chromium's page is the larger of 451.5 and 476.
Check 'APage takes Chromium''s page step, and the whole view' ((APage 476 516 2) -and (APage 451.5 516 2) -and (APage 516 516 2))
Check 'APage leaves less than 87.5 % of the view, or more than all of it' (-not (APage 440 516 2) -and -not (APage 520 516 2) -and -not (APage 0 516 2))
Check 'Slid takes a sample on the way, either way round' ((Slid @(0, 0, 40, 100, 100) 0 100 2) -and (Slid @(100, 60, 0) 100 0 2))
Check 'Slid leaves a jump, and a sample within the margin of an end' (-not (Slid @(0, 0, 100, 100) 0 100 2) -and -not (Slid @(0, 1.5, 99, 100) 0 100 2))
Check 'ReachedAt is when it came to stay' ((ReachedAt @(0, 10, 20, 30, 40) @(0, 50, 99.5, 100, 100) 100 1) -eq 20) (ReachedAt @(0, 10, 20, 30, 40) @(0, 50, 99.5, 100, 100) 100 1)
Check 'ReachedAt counts from its last arrival, not a pass on the way' ((ReachedAt @(0, 10, 20, 30) @(100, 50, 100, 100) 100 1) -eq 20)
Check 'ReachedAt is -1 when the last sample isn''t there' ((ReachedAt @(0, 10) @(0, 50) 100 1) -eq -1)
Check 'MidFrames counts the frames unlike both ends' ((MidFrames @(0, 30, 30, 30) @(30, 30, 25, 0)) -eq 2) (MidFrames @(0, 30, 30, 30) @(30, 30, 25, 0))
Check 'MidFrames is nothing for a jump, or a change of no more than Moved' (((MidFrames @(0, 30) @(30, 0)) -eq 0) -and ((MidFrames @($Moved) @($Moved)) -eq 0))

# A failure is kept for the summary to list again (#136), with its section. Made on a copy of the counts, so the failures
# made here aren't this run's.
$saved = $script:checks, $script:failures
$savedFailed = $script:failed
$script:failed = $null
$script:section = 'a section'
$said = Check 'a name' $false 'a detail'
$script:section = $null
$null = Check 'another' $false
$kept = @($script:failed)
$script:checks, $script:failures = $saved
$script:failed = $savedFailed
Check 'Check prints a failure' ($said -ceq '  FAIL  a name a detail') $said
Check 'and keeps it, with its section, for the summary' (($kept.Count -eq 2) -and ($kept[0] -ceq 'a section: a name a detail') -and ($kept[1] -ceq 'another')) ($kept -join ' | ')

'== the sizes it expects, against the sample'
$repo = (Resolve-Path (Join-Path (Join-Path $PSScriptRoot '..') '..')).Path
$sample = Join-Path $repo 'samples'
[xml]$window = Get-Content -Raw (Join-Path (Join-Path $sample 'Metered.Sample') 'MainWindow.axaml')
Check "the window is $WindowWidth x $WindowHeight, as MainWindow.axaml says" (([double]$window.Window.Width -eq $WindowWidth) -and ([double]$window.Window.Height -eq $WindowHeight)) "$($window.Window.Width) x $($window.Window.Height)"
[xml]$shell = Get-Content -Raw (Join-Path (Join-Path $sample 'Metered.Sample') 'SampleShell.axaml')
$bar = @($shell.SelectNodes('//*') | Where-Object { $_.GetAttribute('Name', 'http://schemas.microsoft.com/winfx/2006/xaml') -ceq 'Bar' })
Check "the bar is $BarHeight high, as SampleShell.axaml says" (($bar.Count -eq 1) -and ([double]$bar[0].Height -eq $BarHeight)) "$($bar | ForEach-Object { $_.Height })"

'== the lengths it aims by, against the themes'
$themes = Join-Path (Join-Path (Join-Path $repo 'src') 'Metered.Themes') 'Controls'
# A setter's value in a theme file: the ControlTheme by its x:Key, its own setter or a style's in it by the selector.
function SetterOf($file, $key, $selector, $property) {
    [xml]$doc = Get-Content -Raw (Join-Path $themes $file)
    $ns = New-Object Xml.XmlNamespaceManager $doc.NameTable
    $ns.AddNamespace('a', 'https://github.com/avaloniaui')
    $ns.AddNamespace('x', 'http://schemas.microsoft.com/winfx/2006/xaml')
    $owner = $doc.SelectSingleNode("//a:ControlTheme[@x:Key='$key']", $ns)
    if ($owner -and $selector) { $owner = $owner.SelectSingleNode("a:Style[@Selector='$selector']", $ns) }
    if ($owner) { $setter = $owner.SelectSingleNode("a:Setter[@Property='$property']", $ns); if ($setter) { $setter.GetAttribute('Value') } }
}
# A thickness's left, as Avalonia reads '2' or '14,0,0,0'.
function LeftOf($thickness) { if ("$thickness" -match '^\s*([\d.]+)') { [double]$Matches[1] } }
$v = SetterOf 'Input.Parts.g.axaml' 'Input.StyledRoot' $null 'BorderThickness'
Check "an input's border is $InputBorder, as Input.StyledRoot's" ((LeftOf $v) -eq $InputBorder) "$v"
$v = SetterOf 'Input.Parts.g.axaml' 'Input.StyledRoot' '^:adjoined-left' 'Padding'
Check "its root's padding beside a start enhancer is $InputRootPadding" ((LeftOf $v) -eq $InputRootPadding) "$v"
$v = SetterOf 'Input.Parts.g.axaml' 'Input.StyledRoot' '^:adjoined-both' 'Padding'
Check "and beside both enhancers" ((LeftOf $v) -eq $InputRootPadding) "$v"
$plain = SetterOf 'Input.Parts.g.axaml' 'Input.StyledRoot' $null 'Padding'
$trailing = SetterOf 'Input.Parts.g.axaml' 'Input.StyledRoot' '^:has-icon-trailing' 'Padding'
Check 'and none before the text with no start enhancer, a trailing icon or not, as TextAt takes it' (((LeftOf $plain) -eq 0) -and ((LeftOf $trailing) -eq 0)) "$plain / $trailing"
$v = SetterOf 'Input.Parts.g.axaml' 'Input.StyledStartEnhancer' $null 'Padding'
Check "a default-size start enhancer's padding is $EnhancerPadding" ((LeftOf $v) -eq $EnhancerPadding) "$v"
$v = SetterOf 'Input.Parts.g.axaml' 'Input.StyledInput' $null 'Padding'
Check "a default-size input's text is $InputPadding in" ((LeftOf $v) -eq $InputPadding) "$v"
$v = SetterOf 'Textarea.Parts.g.axaml' 'Textarea.StyledRoot' $null 'BorderThickness'
Check "a textarea's border is $InputBorder too, as Textarea.StyledRoot's" ((LeftOf $v) -eq $InputBorder) "$v"
$gw = SetterOf 'Textarea.axaml' 'Textarea.Resizer' $null 'Width'
$gh = SetterOf 'Textarea.axaml' 'Textarea.Resizer' $null 'Height'
Check "the grip is $GripSize square, as Textarea.Resizer's" (([double]$gw -eq $GripSize) -and ([double]$gh -eq $GripSize)) "$gw x $gh"
$ga = "$(SetterOf 'Textarea.axaml' 'Textarea.Resizer' $null 'HorizontalAlignment') $(SetterOf 'Textarea.axaml' 'Textarea.Resizer' $null 'VerticalAlignment')"
Check 'in the bottom right corner' ($ga -ceq 'Right Bottom') $ga

'== drive.ps1, as parsed'
$drive = Join-Path $PSScriptRoot 'drive.ps1'
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($drive, [ref]$null, [ref]$errors)
Check 'it parses' ($errors.Count -eq 0) (($errors | ForEach-Object { "line $($_.Extent.StartLineNumber): $($_.Message)" }) -join '; ')

# No Select-Object that stops its pipeline early, with -First or -Index (by any abbreviation, or its alias select), in the
# driver or its helpers: under the run's transcript a stop is a line of its own in report.txt, "The pipeline has been
# stopped" (#182). helpers.ps1's FirstOf, or a foreach that returns, takes the first instead. Only a parameter written
# out is seen, not one splatted or a command named by a variable, which the script doesn't do.
function Stoppers($file) {
    $tree = [System.Management.Automation.Language.Parser]::ParseFile($file, [ref]$null, [ref]$null)
    $tree.FindAll({ param($n)
            $n -is [System.Management.Automation.Language.CommandAst] -and ("$($n.GetCommandName())" -replace '^.*\\', '') -in 'Select-Object', 'select' -and
            [bool]@($n.CommandElements | Where-Object { $_ -is [System.Management.Automation.Language.CommandParameterAst] -and
                    (('First' -like "$($_.ParameterName)*") -or ($_.ParameterName.Length -ge 3 -and 'Index' -like "$($_.ParameterName)*")) })
        }, $true) | ForEach-Object { "$(Split-Path -Leaf $file) line $($_.Extent.StartLineNumber): $($_.Extent.Text)" }
}
$stoppers = @(Stoppers $drive) + @(Stoppers (Join-Path $PSScriptRoot 'helpers.ps1'))
Check 'no Select-Object -First or -Index in it or its helpers, which stops a pipeline and writes an error line in the report' ($stoppers.Count -eq 0) ($stoppers -join '; ')

# The first argument of each call to a command, where it is a string.
function ArgumentsOf($name) {
    $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq $name }, $true) |
        ForEach-Object { $_.CommandElements[1] } |
        Where-Object { $_ -is [System.Management.Automation.Language.StringConstantExpressionAst] } |
        ForEach-Object { $_.Value }
}
# A section's title may be in double quotes, for an apostrophe: expandable, but with nothing in it to expand.
function TitlesOf($name) {
    $ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq $name }, $true) |
        ForEach-Object { $_.CommandElements[1] } |
        Where-Object { $_ -is [System.Management.Automation.Language.StringConstantExpressionAst] -or
            ($_ -is [System.Management.Automation.Language.ExpandableStringExpressionAst] -and $_.NestedExpressions.Count -eq 0) } |
        ForEach-Object { $_.Value }
}
$sections = @(TitlesOf 'Section')
$all = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq 'Section' }, $true))
Check 'it has sections' ($sections.Count -gt 0)
Check 'every section''s title is a plain string' ($sections.Count -eq $all.Count) "$($all.Count - $sections.Count) not"
$twice = @($sections | Group-Object -CaseSensitive | Where-Object Count -gt 1 | ForEach-Object Name)
Check 'no two sections share a title' ($twice.Count -eq 0) ($twice -join ', ')
foreach ($title in $sections) {
    $also = @($sections | Where-Object { $_ -cne $title -and (Selected $_ $title) })
    Check "-Only '$title' runs that section alone" ((Selected $title $title) -and $also.Count -eq 0) ($also -join ', ')
}

# The sample's pages, by their [SamplePage] titles, and its controls' x:Names.
# Not bin/ or obj/, where a stale copy could keep a name the source has lost; matched on the path below samples/, so a
# clone that sits under a folder called bin or obj is still read.
function Sources($filter) { Get-ChildItem $sample -Recurse -Filter $filter | Where-Object { $_.FullName.Substring($sample.Length) -notmatch '[\\/](bin|obj)[\\/]' } }
# Each page's title, from its [SamplePage], and the XAML beside its code. Keyed case and all, as drive.ps1 matches a title
# (Named): PowerShell's own @{} would take 'TextArea' for 'Textarea'.
$pageFile = New-Object Collections.Hashtable ([StringComparer]::Ordinal)
foreach ($cs in @(Sources *.axaml.cs)) {
    $m = Select-String -Path $cs.FullName -Pattern '\[SamplePage\("([^"]+)"' | Select-Object -First 1
    if ($m) { $pageFile[$m.Matches[0].Groups[1].Value] = $cs.FullName -replace '\.cs$', '' }
}
Check 'the sample has pages' ($pageFile.Count -gt 0)
$opened = @(ArgumentsOf 'Open' | Sort-Object -Unique)
Check 'it opens pages by name' ($opened.Count -gt 0)
foreach ($title in $opened) {
    Check "the page it opens, '$title', is in the sample" ($pageFile.ContainsKey($title))
}

# Each section's names against its own page and the shell, not the whole sample, where two pages can both have a 'Basic'.
# A control found by ById or ReadOut is an x:Name there; one found by Named, by its text, is a quoted value there: a
# Content, a Text, an AutomationProperties.Name, or the shell's IndexTitle.
$shellFiles = @('SampleShell.axaml', 'SampleShell.axaml.cs') | ForEach-Object { Join-Path (Join-Path $sample 'Metered.Sample') $_ }
function XNames($files) { @($files | ForEach-Object { Select-String -Path $_ -Pattern 'x:Name="([^"]+)"' -AllMatches } | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value }) }
# Only where a control's text comes from: a Content, a Text or an AutomationProperties.Name, a menu item's Label or a tab's
# Title, or a C# constant (the shell's IndexTitle): not any quoted value, as Kind="Primary" beside Content="Primary" would
# let a changed label pass. In a page's own code ($code), the same properties set there (a button it makes); and with
# -AnyInCode, any string there, for what a page lists in code (a select's options, a child menu's labels), which Among and
# Nearest find inside a control or beside another, never Named.
function Quoted($files, $text, $code = @(), [switch]$AnyInCode) {
    $t = [regex]::Escape($text)
    $inCode = if ($AnyInCode) { "`"$t`"" } else { "\b(Content|Text|Label|Title)\s*=\s*`"$t`"" }
    [bool]@($files | Where-Object { (Get-Content -Raw $_) -cmatch "(\b(Content|Text|Label|Title|AutomationProperties\.Name)=`"$t`")|(const string \w+ = `"$t`")" }) -or
        [bool]@($code | Where-Object { (Get-Content -Raw $_) -cmatch $inCode })
}
function Calls($root, $name) { @($root.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq $name }, $true)) }
function Literally($call, $at) {
    $e = $call.CommandElements
    if ($e.Count -gt $at -and $e[$at] -is [System.Management.Automation.Language.StringConstantExpressionAst]) { $e[$at].Value }
}
function InSection($node) {
    for ($up = $node.Parent; $up; $up = $up.Parent) {
        if ($up -is [System.Management.Automation.Language.CommandAst] -and $up.GetCommandName() -eq 'Section') { return $true }
    }
    $false
}
# What Inner finds inside a control is a part of its template, named by the control's code: a C# constant there.
$library = Join-Path (Join-Path $repo 'src') 'Metered.Controls'
$controls = @(Get-ChildItem $library -Recurse -Filter *.cs | Where-Object { $_.FullName.Substring($library.Length) -notmatch '[\\/](bin|obj)[\\/]' } | ForEach-Object { $_.FullName })
Check 'the library has sources' ($controls.Count -gt 0)
# What PartOf finds is a part of a control's template: a Name in one of the themes' templates.
$templateNames = @(Get-ChildItem $themes -Filter *.axaml | ForEach-Object { Select-String -Path $_.FullName -Pattern '\bName="([^"]+)"' -AllMatches -CaseSensitive } | ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value })
Check 'the themes have template parts' ($templateNames.Count -gt 0)
$found = 0
foreach ($section in (Calls $ast 'Section')) {
    $title = $section.CommandElements[1].Value
    $body = $section.CommandElements[2]
    $page = @(Calls $body 'Open' | ForEach-Object { Literally $_ 1 } | Where-Object { $_ } | Select-Object -First 1)
    $files = @($shellFiles)
    $code = @()
    if ($page.Count -and $pageFile.ContainsKey($page[0])) {
        $files += $pageFile[$page[0]]
        $code = @("$($pageFile[$page[0]]).cs" | Where-Object { Test-Path $_ })
    }
    $ids = XNames $files
    foreach ($call in @(@(Calls $body 'ById') + @(Calls $body 'RawById') + @(Calls $body 'ReadOut'))) {
        $id = Literally $call 1
        if ($id) { $found++; Check "'$title' finds '$id', an x:Name on its page or the shell" ($ids -ccontains $id) ($files -join ', ') }
    }
    foreach ($call in (Calls $body 'Named')) {
        $text = Literally $call 2
        # A list item is an option a page may list in code (a select's), so any string there names it; anything else, a
        # property set there.
        $listed = $call.CommandElements.Count -gt 1 -and $call.CommandElements[1].Extent.Text -ceq '$CT::ListItem'
        if ($text) { $found++; Check "'$title' finds '$text' by its text, on its page or the shell" (Quoted $files $text $code -AnyInCode:$listed) ($files -join ', ') }
    }
    # Among finds an element by its name inside a control, and Nearest the one closest to another: both a page's text.
    foreach ($call in (Calls $body 'Among')) {
        $text = Literally $call 3
        if ($text) { $found++; Check "'$title' finds '$text' inside a control, by its text on its page" (Quoted $files $text $code -AnyInCode) ($files -join ', ') }
    }
    foreach ($call in (Calls $body 'Nearest')) {
        $text = Literally $call 2
        if ($text) { $found++; Check "'$title' finds the nearest '$text', by its text on its page" (Quoted $files $text $code -AnyInCode) ($files -join ', ') }
    }
    foreach ($call in (Calls $body 'PartNear')) {
        $id = Literally $call 1
        if ($id) { $found++; Check "'$title' finds the nearest part '$id', a Name in a control's template" ($templateNames -ccontains $id) }
    }
    foreach ($call in (Calls $body 'Inner')) {
        $text = Literally $call 3
        if ($text) { $found++; Check "'$title' finds '$text' inside a control, a label of Metered.Controls" (Quoted $controls $text) }
    }
    foreach ($call in (Calls $body 'Labelled')) {
        $text = Literally $call 2
        if ($text) { $found++; Check "'$title' reads the label '$text', one of Metered.Controls'" (Quoted $controls $text) }
    }
    foreach ($call in (Calls $body 'PartOf')) {
        $id = Literally $call 2
        if ($id) { $found++; Check "'$title' finds the part '$id', a Name in a control's template" ($templateNames -ccontains $id) }
    }
}
# Outside the sections: what the list's and the pages' helpers find, which is the shell's. NoFooter's footer too.
$shellIds = XNames $shellFiles
Check "the shell has 'Footer', which NoFooter finds by its AutomationId" ($shellIds -ccontains 'Footer')
foreach ($call in @(Calls $ast 'Named' | Where-Object { -not (InSection $_) })) {
    $text = Literally $call 2
    if ($text) { $found++; Check "the shell has '$text', which the helpers find by its text" (Quoted $shellFiles $text) }
}
Check 'it finds controls by name' ($found -gt 0)
# Every call outside the two functions' own definitions names its control in single quotes, so the checks above see it.
function InsideFinder($node) {
    for ($up = $node.Parent; $up; $up = $up.Parent) {
        if ($up -is [System.Management.Automation.Language.FunctionDefinitionAst]) { return $up.Name -in 'ById', 'RawById', 'ReadOut' }
    }
    $false
}
$unquoted = @($ast.FindAll({ param($n)
            $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -in 'ById', 'RawById', 'ReadOut' -and
            -not ($n.CommandElements[1] -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
                $n.CommandElements[1].StringConstantType -eq 'SingleQuoted') -and -not (InsideFinder $n)
        }, $true) | ForEach-Object { "line $($_.Extent.StartLineNumber): $($_.Extent.Text)" })
Check 'every control it finds by name is named in single quotes' ($unquoted.Count -eq 0) ($unquoted -join '; ')
$unquoted = @($ast.FindAll({ param($n)
            $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq 'Inner' -and
            -not ($n.CommandElements.Count -gt 3 -and $n.CommandElements[3] -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
                $n.CommandElements[3].StringConstantType -eq 'SingleQuoted')
        }, $true) | ForEach-Object { "line $($_.Extent.StartLineNumber): $($_.Extent.Text)" })
Check 'every part it finds inside a control is named in single quotes' ($unquoted.Count -eq 0) ($unquoted -join '; ')
$unquoted = @($ast.FindAll({ param($n)
            $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -in 'Labelled', 'PartOf' -and
            -not ($n.CommandElements.Count -gt 2 -and $n.CommandElements[2] -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
                $n.CommandElements[2].StringConstantType -eq 'SingleQuoted')
        }, $true) | ForEach-Object { "line $($_.Extent.StartLineNumber): $($_.Extent.Text)" })
Check 'every label it reads and part it finds by name is named in single quotes' ($unquoted.Count -eq 0) ($unquoted -join '; ')
# Among's name is its third argument, Nearest's its second, PartNear's its first.
$at = @{ Among = 3; Nearest = 2; PartNear = 1 }
$unquoted = @($ast.FindAll({ param($n)
            $n -is [System.Management.Automation.Language.CommandAst] -and $at.ContainsKey("$($n.GetCommandName())") -and
            -not ($n.CommandElements.Count -gt $at[$n.GetCommandName()] -and
                $n.CommandElements[$at[$n.GetCommandName()]] -is [System.Management.Automation.Language.StringConstantExpressionAst] -and
                $n.CommandElements[$at[$n.GetCommandName()]].StringConstantType -eq 'SingleQuoted')
        }, $true) | ForEach-Object { "line $($_.Extent.StartLineNumber): $($_.Extent.Text)" })
Check 'every element it finds among others, or nearest another, is named in single quotes' ($unquoted.Count -eq 0) ($unquoted -join '; ')

# Its own report in -Out (#136), opened once and closed before the exit, so a failure can be read after the run.
function CallsTo($name) { @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] -and $n.GetCommandName() -eq $name }, $true)) }
$starts = CallsTo 'Start-Transcript'
$stops = CallsTo 'Stop-Transcript'
$exits = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.ExitStatementAst] }, $true))
$inOut = [regex]::IsMatch($ast.Extent.Text, '(?m)^\$report = Join-Path \$Out ''report\.txt''$')
Check 'it writes its report to report.txt in -Out' ($inOut -and $starts.Count -eq 1 -and $starts[0].Extent.Text -cmatch '-Path \$report\b') (($starts | ForEach-Object { $_.Extent.Text }) -join '; ')
Check 'and closes it before it exits' ($stops.Count -eq 1 -and $exits.Count -gt 0 -and $stops[0].Extent.StartOffset -lt $exits[-1].Extent.StartOffset -and $stops[0].Extent.StartOffset -gt $starts[0].Extent.StartOffset)
# In the finally of the try that comes right after it starts, so an error or Ctrl+C closes it too, with the list.
$closing = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.TryStatementAst] -and $n.Finally -and
            $n.Finally.Extent.StartOffset -lt $stops[0].Extent.StartOffset -and $stops[0].Extent.EndOffset -le $n.Finally.Extent.EndOffset }, $true))
$between = if ($closing.Count -eq 1 -and $starts.Count -eq 1) { $ast.Extent.Text.Substring($starts[0].Extent.EndOffset, $closing[0].Extent.StartOffset - $starts[0].Extent.EndOffset) }
# Between them, only the sample's start: nothing that can stop the run with the report left open.
$lines = @($between -split '\r?\n' | Where-Object { $_.Trim() -and $_.Trim() -notmatch '^(#|\| Out-Null$)' })
Check 'in the finally of the try just after it opens' ($closing.Count -eq 1 -and $null -ne $between -and $lines.Count -le 2 -and $between -notmatch '\bthrow\b') ("$(@($lines).Count) lines, the first: $(@($lines)[0])")
Check 'and the failures are listed in that finally' ($closing.Count -eq 1 -and $closing[0].Finally.Extent.Text -cmatch '== the failures, again')

# A run on another machine copies a sample built elsewhere and passes these; losing one fails there, after the copy.
$driveParams = @($ast.ParamBlock.Parameters | ForEach-Object { $_.Name.VariablePath.UserPath })
foreach ($name in 'Exe', 'Configuration', 'Only', 'Out') {
    Check "it takes -$name" ($driveParams -contains $name) ($driveParams -join ', ')
}

"$($script:checks - $script:failures) of $($script:checks) checks passed"
if ($script:failures -gt 0) { exit 1 }
