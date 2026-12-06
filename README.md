# Metered

A faithful reproduction of Uber's [Base design system](https://baseweb.design) (Base Web, npm
`baseui`) for [AvaloniaUI](https://avaloniaui.net/), mobile first. Not affiliated with or endorsed
by Uber or the AvaloniaUI team.

<p>
<img src="docs/preview/light__button-1.png" width="250" alt="The sample's Button page: kinds, sizes, shapes, states and enhancers, light">
<img src="docs/preview/dark__button-1.png" width="250" alt="The sample's Button page, dark">
<img src="docs/preview/light__buttongroup-1.png" width="250" alt="The sample's ButtonGroup page: radio, checkbox and wrapping, light">
</p>

The sample's pages, drawn headless. More in [PREVIEW.md](PREVIEW.md).

> **Status: early, not yet published.** The controls built so far stand on the tokens, the parts and states, Base Web's
> overrides API and its theme builder; [Components](#components) lists every Base Web component and where each stands,
> and [`docs/ROADMAP.md`](docs/ROADMAP.md) has what comes next.

## Components

Every component of `baseui` 18.2.0: 22 done, 0 planned, 53 not started, 6 not planned. **Done** means
built and tested headless against Base Web; a check still open on a phone or in a real window is named in its comment. The packages that aren't components (`a11y`, `helpers`, `layer`, `locale`, `styles`, `themes`, `tokens`,
`types`, `utils`) are left out; Metered has its own theme builder and layers. Two helpers of Metered's own stand in for
what Base Web leaves to the browser: `KeyboardInset` and the overflow scroll bars.

| Component | Status | Comment |
|---|---|---|
| Button (`button`) | Done | Kinds, sizes, shapes, loading, selected, enhancers. The pilot |
| ButtonGroup (`button-group`) | Done | Radio and checkbox modes, wrap, the keys |
| Checkbox (`checkbox-v2`) | Done | v2, which Base Web's v1 page says replaces it; indeterminate, error |
| Radio, RadioGroup (`radio-v2`) | Done | v2, which Base Web recommends for new work; the group's tab stop and arrow keys |
| Switch (`switch`) | Done | Two sizes, the checkmark |
| ProgressBar (`progress-bar`) | Done | Sizes, intents, steps, infinite |
| ProgressBarRounded (`progress-bar`) | Done | Sizes, the percentage, its motion frame by frame against Base Web's |
| Spinner (`spinner`) | Done | Sizes, border widths, colour |
| Slider (`slider`) | Done | One thumb or a range, marks, dragged and stepped as react-range does it |
| Input (`input`) | Done | Enhancers, clearable, the password toggle, a phone's touch menu. On the Pixel: #140 |
| Textarea (`textarea`) | Done | Rows, the resize grip, its own scrolling under a finger |
| FormControl (`form-control`) | Done | Label, caption, counter; the label focuses and clicks what it labels |
| Popover (`popover`) | Done | Placed as popper.js places it, dismissal, Android's Back. On the Pixel and in a real window: #119, #175 |
| Tooltip (`tooltip`) | Done | On the Pixel and in a real window: #161 |
| Link (`link`) | Done | Chromium's underline, the animated underline. On the Pixel and in a real window: #183 |
| Menu (`menu`) | Done | Groups, type-ahead, nested menus, the profile option. On the Pixel and in a real window: #126; Narrator and TalkBack: #202 |
| Select (`select`) | Done | Single and multi, searchable, creatable, tags. On the Pixel and in a real window: #133 |
| Tabs (`tabs-motion`) | Done | The animated highlight, vertical, fill. On the Pixel and in a real window: #159 |
| Tag (`tag`) | Done | Its supported kinds, custom colour, closeable and clickable. On a phone and in a real window: #186 |
| Badge (`badge`) | Done | Badge, NotificationCircle and HintDot, Base Web's fourteen placements. On the Pixel and in a real window: #189 |
| PhoneInput (`phone-input`) | Done | The country picker and the dial code, Base Web's 241 countries, emoji flags or `StyledFlag`'s pictures. On the Pixel and in a real window: #230 |
| MaskedInput (`input`) | Done | react-input-mask 2.0.4's rules, ported and held against it. On the Pixel: #228 |
| Combobox (`combobox`) | Not started | A text input with a list of suggestions |
| Datepicker (`datepicker`) | Not started | Calendar, date input and range |
| TimePicker (`timepicker`) | Not started | A Select of times |
| TimezonePicker (`timezonepicker`) | Not started | A Select of time zones |
| PinCode (`pin-code`) | Not started | One input per digit |
| Rating (`rating`) | Not started | Stars and emoticons |
| FileUploader (`file-uploader`) | Not started | Drop zone with progress and errors |
| FileUploaderBasic (`file-uploader-basic`) | Not started | The plain drop zone |
| SegmentedControl (`segmented-control`) | Not started | A row of choices with a sliding highlight |
| ButtonTimed (`button-timed`) | Not started | A button that counts down |
| SlidingButton (`sliding-button`) | Not started | Slide to confirm |
| Stepper (`stepper`) | Not started | A number with minus and plus |
| PaymentCard (`payment-card`) | Not started | A card-number input |
| Modal (`modal`) | Not started | Dialog over the page |
| Dialog (`dialog`) | Not started | A dialog with a heading and buttons |
| Drawer (`drawer`) | Not started | Panel from an edge |
| Sheet (`sheet`) | Not started | Bottom sheet |
| Toast (`toast`) | Not started | Toaster and toasts |
| Snackbar (`snackbar`) | Not started | Short message with an action |
| Notification (`notification`) | Not started | Inline message |
| Banner (`banner`) | Not started | Message with actions and artwork |
| SystemBanner (`system-banner`) | Not started | Page-wide banner |
| Helper (`helper`) | Not started | A Popover for onboarding hints |
| AppNavBar (`app-nav-bar`) | Not started | App header with navigation and user menu |
| HeaderNavigation (`header-navigation`) | Not started | Header bar |
| Navigation (`side-navigation`) | Not started | Side menu |
| BottomNavigation (`bottom-navigation`) | Not started | Phone's bottom tabs |
| Breadcrumbs (`breadcrumbs`) | Not started |  |
| Pagination (`pagination`) | Not started |  |
| PageControl (`page-control`) | Not started | Dots for pages |
| MobileHeader (`mobile-header`) | Not started | Phone's top bar |
| TreeView (`tree-view`) | Not started |  |
| Accordion (`accordion`) | Not started | Expandable panels |
| ButtonDock (`button-dock`) | Not started | Buttons fixed at a phone screen's foot |
| ProgressSteps (`progress-steps`) | Not started | Numbered steps |
| DataTable (`data-table`) | Not started | Sorting, filtering, selection, virtualised |
| Table (`table`) | Not started | Base Web's first table; `table-semantic` and `table-grid` are its newer ones |
| TableBuilder (`table-semantic`) | Not started | An HTML table's semantics |
| Table grid (`table-grid`) | Not started | Styled grid cells |
| ListItem (`list`) | Not started | Rows with artwork and enhancers |
| List (`dnd-list`) | Not started | A list reordered by dragging |
| Card (`card`) | Not started |  |
| MessageCard (`message-card`) | Not started | Card with an image and a button |
| Tile (`tile`) | Not started | Tile and TileGroup |
| Avatar (`avatar`) | Not started | Image or initials |
| Skeleton (`skeleton`) | Not started | Placeholder while loading |
| Divider (`divider`) | Not started |  |
| Map markers (`map-marker`) | Not started | Fixed and floating markers, location puck |
| TagGroup (`tag-group`) | Not started | Tags in a row |
| Icon (`icon`) | Not started | Base Web's icon set. Input, Select, Tag and FormControl draw the few they use |
| Typography (`typography`) | Not started | Text components by font token |
| Heading (`heading`) | Not started | Headings levelled by nesting |
| LayoutGrid (`layout-grid`) | Not started | Responsive columns at Base Web's breakpoints (320, 600, 1136) |
| Block (`block`) | Not planned | A CSS box by props: Avalonia's own panels do it (decided 2026-12-02) |
| FlexGrid (`flex-grid`) | Not planned | A CSS layout helper: Avalonia's own panels do it (decided 2026-12-02) |
| AspectRatioBox (`aspect-ratio-box`) | Not planned | A CSS layout helper: Avalonia's own panels do it (decided 2026-12-02) |
| Checkbox v1 (`checkbox`) | Not planned | Base Web replaces it with checkbox-v2 |
| Radio v1 (`radio`) | Not planned | Base Web replaces it with radio-v2 |
| Tabs (`tabs`) | Not planned | Deprecated by Base Web for tabs-motion |

## What "faithful" means here

- **Measured, not remembered.** The tokens are generated from the pinned `baseui` package's own
  themes, and the controls are tested against Base Web's own style functions, evaluated for each
  kind, size, shape and state (`tools/reference/`).
- **Base Web's names.** Every token under its own name (`colors.buttonPrimaryFill`,
  `sizing.scale600`); every prop, part and override key as Base Web has it.
- **The overrides API.** Each control's named parts take `Overrides`: Base Web's `style`, `props`
  and `component`, per part, nested ([ADR 0001](docs/decisions/0001-parts-states-and-overrides.md)).
- **The theme builder.** Base Web's `createTheme` and `createDarkTheme` as
  `BaseTheme.CreateTheme` and `CreateDarkTheme`, every derived token written out, and
  `ThemeProvider` for a subtree ([ADR 0002](docs/decisions/0002-theme-builder.md),
  [`docs/theming.md`](docs/theming.md)).
- **Fonts are substituted.** Uber Move is proprietary and isn't shipped. Base Web's two families map
  to Instrument Sans (UberMoveText) and Figtree (UberMove), OFL fonts chosen by measurement against
  baseweb.design ([ADR 0003](docs/decisions/0003-font.md)). `Metered.Fonts` carries them, and
  `WithMeteredFonts()` on the app's builder maps the families (below).

## Packages

| Package | Contents |
|---|---|
| `Metered` | The controls and the themes, the one most apps want. Not the fonts: add `Metered.Fonts` beside it |
| `Metered.Controls` | The controls and the overrides API, no visual opinion |
| `Metered.Themes` | Base Web's light and dark themes: `BaseTheme`, and the theme builder and `ThemeProvider` |
| `Metered.Fonts` | The fonts, apart, so an app with its own carries none: Instrument Sans and Figtree (OFL-1.1) and `WithMeteredFonts()` |
| `Metered.Fonts.Flags` | Optional: country flag emoji where the platform's fonts have none (Windows, Linux, the browser), Twemoji's flags as a font fallback, `FlagEmoji.With()`. Needs only Avalonia. The flags are CC BY 4.0: an app that ships it credits Twemoji ([its README](src/Metered.Fonts.Flags/README.md)) |

Targets .NET 8, Avalonia 12.

```xml
<Application.Styles>
  <b:BaseTheme xmlns:b="using:Metered.Themes" />
</Application.Styles>
```

```csharp
AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .WithMeteredFonts(); // from the Metered.Fonts package: UberMoveText and UberMove drawn in Instrument Sans and Figtree
```

With `Metered.Fonts.Flags` too, one set of font options goes through both: `.WithMeteredFonts(FlagEmoji.With())`.

An app with font options of its own passes them, `WithMeteredFonts(new FontManagerOptions { ... })`, and not to
`With` as well: Avalonia keeps only the last `FontManagerOptions` an app gives it, so one of the two would be dropped.

## Building

```sh
npm install                 # Base Web's package, pinned, for the generators (not committed)
dotnet build Metered.sln
dotnet test  Metered.sln
```

## Attribution

Metered reproduces the design of Uber's Base design system and Base Web (© Uber Technologies, Inc.,
MIT licensed; the notice is in [`licences/baseweb.txt`](licences/baseweb.txt)).
It is an independent implementation for the AvaloniaUI ecosystem and is not affiliated with or
endorsed by Uber or the AvaloniaUI team. Uber and Uber Move are trademarks of Uber Technologies, Inc.

## Licence

Apache License 2.0; see [LICENSE](LICENSE). The third-party notices (Base Web's, FlagKit's, react-input-mask's, the
fonts' and the flags') are in [`licences/`](licences/README.md), each once; each package carries the ones it needs in a
`licences/` folder of its own.
