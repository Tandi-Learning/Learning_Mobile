<!--
Sync Impact Report
==================
Version change: (unratified template) -> 1.0.0
Change type: MAJOR - initial ratification of the project principles
Rationale: The constitution previously contained only template placeholders,
so this amendment creates the first ratified governance baseline rather than
modifying an existing one. A MAJOR version is therefore correct.

Principles established:
  I.   Layered MVVM, One Responsibility
  II.  Testable by Construction (NON-NEGOTIABLE)
  III. Analyzer-Clean, Nullable-Safe
  IV.  Maintainable by Default
  V.   Async-Safe, Accessible Mobile UI

Sections added:
  - Platform & Technical Constraints
  - Development Workflow & Quality Gates
  - Governance

Templates requiring follow-up:
  - .specify/templates/plan-template.md    Constitution Check must cite Principles I-V
  - .specify/templates/spec-template.md    Success criteria must cover testability and accessibility
  - .specify/templates/tasks-template.md   Task lists must include xUnit test tasks and the analyzer gate

Follow-up TODOs:
  - TODO(TEST_PROJECT): Battleship.slnx contains only Battleship.csproj. No test
    project exists yet, so Principle II describes the required target state. The
    first feature to touch business logic must add the xUnit project.

Deferred items: none.
-->

# Battleship Constitution

## Core Principles

### I. Layered MVVM, One Responsibility

The application keeps a strict, one-directional dependency flow:
`Pages` (XAML + code-behind) -> `PageModels` -> `Data` / `Services` -> `Models`.
Views contain no business logic and talk to the UI only through bindable
properties and commands exposed by their page model.

- Every screen has exactly one `PageModel`; navigation, query handling, and
  state live there, not in code-behind.
- Page models depend on repositories and services through constructor
  injection registered in `MauiProgram`; no view resolves dependencies from a
  service locator or a static singleton.
- Repositories own persistence and SQL. A page model MUST NOT open a
  `SqliteConnection` or build SQL.
- Models stay plain data plus presentation helpers (for example
  `AccessibilityDescription`); they MUST NOT reference MAUI controls, Shell, or
  a repository.
- A class has one reason to change. When a page model grows into more than
  loading, saving, and navigation for its screen, split the behavior into a
  service instead of adding another region of commands.

### II. Testable by Construction (NON-NEGOTIABLE)

Business logic must be verifiable without a device, an emulator, or a UI.

- Unit tests use xUnit and run with `dotnet test`; the target state is a
  `Battleship.Tests` project added to `Battleship.slnx` (see
  `TODO(TEST_PROJECT)`).
- Every new branch of logic - validation, ordering, filtering, status or score
  calculation, query parsing - ships with a test in the same change. A bug fix
  ships with a failing test first, then the fix.
- Tests are deterministic: no sleeps, no dependence on wall-clock time, network,
  `Preferences`, `FileSystem.AppDataDirectory`, or a real device database. Those
  are reached through an interface and replaced with a fake or an in-memory
  SQLite connection.
- Tests assert observable behavior through public members. Testing private
  helpers directly is a signal that the helper belongs in a service.
- UI rendering is verified manually or with device automation; it is not a
  substitute for logic tests and is not required for every change.
- A change that cannot be tested must state why in the plan, not silently skip
  coverage.

### III. Analyzer-Clean, Nullable-Safe

Code compiles clean under the project's existing settings and stays warning-free.

- `Nullable` is enabled solution-wide. New code introduces no `null!`, no
  unguarded dereference of a nullable reference, and no suppression attribute
  without a comment explaining the invariant that makes it safe.
- Warnings are treated as errors in CI (`TreatWarningsAsErrors`), so a warning is
  fixed at its source rather than muted.
- Async work is asynchronous end to end: no `.Result`, `.Wait()`, or
  `async void` outside an event handler. Fire-and-forget calls use the existing
  `FireAndForgetSafeAsync` pattern so exceptions reach `IErrorHandler`.
- All SQL uses parameters (`@name`) for values. String-concatenated SQL is
  prohibited, including in one-off migration helpers.
- Every user-visible failure is surfaced through `IErrorHandler`; exceptions are
  never swallowed with an empty `catch`.
- Public types and members carry XML documentation where intent is not obvious
  from the signature, matching the existing `Data` and `Services` convention.

### IV. Maintainable by Default

Prefer the smallest design that solves today's problem and keeps the next change
cheap.

- YAGNI: no speculative abstractions, options, or extension points without a
  current caller. Add the seam when the second implementation appears.
- One source of truth per concept. Database schema, table names, and paths live
  in `Data/Constants.cs` and repository `Init` methods, not duplicated in page
  models; colors, spacing, and text styles live in `Resources/Styles`.
- Schema changes are additive migrations executed in repository initialization
  and are safe to run repeatedly (`CREATE TABLE IF NOT EXISTS`, guarded
  `ALTER TABLE`). Destructive resets require an explicit, documented decision.
- New dependencies require justification in the plan: the problem they solve, the
  alternative already in the project, and the maintenance cost. Prefer the
  already-referenced packages (CommunityToolkit.Mvvm, CommunityToolkit.Maui,
  Syncfusion.Maui.Toolkit) over adding another library for the same job.
- Names describe intent, not mechanism. Files are grouped by layer as they are
  today (`Models`, `Data`, `PageModels`, `Pages`, `Services`, `Utilities`); a new
  folder needs a reason that outlives one feature.
- Generated XAML stays source-generated (`MauiXamlInflator=SourceGen`); do not
  disable it to work around a binding error.

### V. Async-Safe, Accessible Mobile UI

The app must stay responsive and usable with a screen reader on every supported
platform.

- No blocking work on the UI thread. Database and file access is awaited, and
  long operations expose `IsBusy` / `IsRefreshing` state so the screen never
  appears frozen.
- Commands guard re-entry where a double tap could duplicate a write, and
  destructive actions (`Delete`, `CleanTasks`) confirm or report their outcome.
- Every interactive control and every meaningful image has an accessible name or
  description; `AutomationProperties` and model-level descriptions such as
  `AccessibilityDescription` are the pattern to extend.
- Layouts respect dynamic type and dark/light themes: use `AppThemeBinding` and
  style resources rather than hard-coded colors in a page.
- Touch targets remain large enough for one-handed use, and content scrolls or
  reflows instead of clipping on small screens.

## Platform & Technical Constraints

- **Framework**: .NET 10 MAUI, single project, `net10.0-android`,
  `net10.0-ios`, `net10.0-maccatalyst`, and `net10.0-windows10.0.19041.0`.
  Platform-specific code is isolated behind `#if` or a handler mapping in
  `MauiProgram`, never scattered through shared page models.
- **UI stack**: Shell-based navigation with `AddTransientWithShellRoute`, XAML
  views, CommunityToolkit.Mvvm source generators (`[ObservableProperty]`,
  `[RelayCommand]`), CommunityToolkit.Maui behaviors, and Syncfusion controls for
  charts. Hand-written `INotifyPropertyChanged` implementations are not added
  alongside the generators.
- **Persistence**: SQLite via `Microsoft.Data.Sqlite.Core` with
  `SQLitePCLRaw.bundle_green`. The database file lives under
  `FileSystem.AppDataDirectory`. No ORM is introduced without an amendment.
- **State**: `Preferences` is limited to coarse app-level flags (such as seed
  completion). Feature state belongs in the database or the page model.
- **Diagnostics**: `ILogger<T>` through `Microsoft.Extensions.Logging`, debug
  providers only in `DEBUG`. No `Console.WriteLine` in shipped code.
- **Security & privacy**: no secrets, tokens, or personal data in source,
  resources, logs, or seed data. Data remains on device unless a feature
  explicitly specifies otherwise.

## Development Workflow & Quality Gates

1. **Specify before building**: a feature starts as a spec with user scenarios,
   measurable success criteria, and explicit out-of-scope items.
2. **Plan the layers**: the implementation plan names the models, repositories,
   page models, pages, and services touched, and records the Constitution Check
   against Principles I-V.
3. **Test alongside the logic**: tests are written with the behavior, not after
   the feature is declared done. Principle II applies to every merged change.
4. **Build gate**: `dotnet build` succeeds for the targeted frameworks with zero
   new warnings, and `dotnet test` passes once a test project exists.
5. **Manual device check**: the changed screen is exercised on at least one
   target platform, including a screen-reader pass for new interactive elements.
6. **Review**: reviewers verify layering (no SQL in page models, no UI types in
   models), async safety, accessibility, and that new dependencies are
   justified. Unjustified complexity is sent back rather than merged.

## Governance

- This constitution supersedes conflicting local conventions, personal
  preference, and convenience shortcuts. When code and this document disagree,
  the document wins and the code is corrected.
- **Amendments** require a written proposal, the affected principles or
  sections, a migration note for existing code, and approval from the project
  maintainer. The Sync Impact Report at the top of this file is updated in the
  same change.
- **Versioning** is semantic: MAJOR for a removed or redefined principle,
  MINOR for a new principle or materially expanded guidance, PATCH for wording
  and clarification only.
- **Compliance** is checked in every review and every plan's Constitution Check.
  A deviation is allowed only when it is documented, time-bounded, and recorded
  in the plan's complexity tracking; silent deviation is a defect.
- **Runtime guidance** for day-to-day development lives in the repository's
  agent instruction files and the Spec Kit templates; this document defines the
  non-negotiable rules those files must not contradict.

**Version**: 1.0.0 | **Ratified**: 2026-11-20 | **Last Amended**: 2026-11-20
