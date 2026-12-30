# ChurchSlides

A Windows desktop app (.NET 10, WPF) for building and running church service slideshows. It must run well on old hardware with integrated graphics and limited RAM. No browser engine, no database, works fully offline.

## Read first

- `docs/STATUS.md`: current version, work in progress, open follow-ups, known issues. Read this at the start of every session.
- `docs/DEVELOPMENT-PLAN.md`: how work is done: chunks and small fixes, the plan/execute/verify routine.
- `docs/plans/Cx.y.md`: the plan for the chunk you're working on, if it has one. Stay inside it.
- `docs/ARCHITECTURE.md`: design. Read only the sections the plan names.
- `docs/FRD.md`: requirements. Look up only the requirement IDs the plan names (`docs/TRACEABILITY.md` gives each ID's status).
- `docs/archive/`: history to release 1.1.0. Don't read it by default. A code comment like "C2.2 decision 11" points to `docs/archive/plans/C2.2.md`.

## Rules

1. **Never reverse FRD section 2 decisions** (DEC-xxx) or "improve" them. Ask first. Stay out of FRD section 22 (out of scope).
2. **Use glossary names** (FRD section 3) for classes, files and UI labels: Library, Catalog, Show, Slide, TextBox, Template, Service, ServiceItem, Variable, Timer, Action, Cue. No synonyms such as Project, Section, Group. Four collide with .NET/WPF types, so their C# names are `TriggeredAction` (Action), `CountdownTimer` (Timer), `ActionTrigger` (Trigger) and `SlideTextBox` (Text Box). The Slide title is `Label` in code and files. UI labels keep the glossary words. In the UI a Service Item is called a Show (or a Placeholder); `ServiceItem` stays the code and file name. Screens have proper names (FRD section 3, Screens): Home, Catalog, Services, Templates, Settings, Show Editor, Service Editor, Template Editor, Output; title bars and UI text use them.
3. **Reference requirement IDs** (for example `AUD-017`) in tests, and in commit messages. Name tests so the ID is findable.
4. **Dependency rule** (enforced by `tests/ChurchSlides.Architecture.Tests`):
   `Domain` ← `Storage`, `Scripture` ← `Engine` ← `Audio`, `Projectors`, `Rendering`, `Remote` ← `App`.
   `Domain`, `Storage`, `Scripture` and `Engine` must stay free of WPF, Windows-only APIs and ASP.NET.
5. **Headless first.** Logic lives in `Domain`/`Storage`/`Engine` and is tested test-first with `dotnet test`. WPF views stay thin. Behavior goes in view-models that are unit tested.
6. **Memory discipline.** No full-resolution images in memory during presentation. Bounded caches. No Electron/CEF/WebView2.
7. **Simplicity.** When two designs meet a requirement, pick the one with fewer settings and modes.
8. **Open questions:** if you reach an unresolved item (FRD section 23) or an ambiguity, stop and ask. Don't guess.
9. **Scope:** anything found but outside the current chunk goes in `docs/STATUS.md` under Follow-ups. Don't widen the diff.
10. All time access goes through `IClock`. No `DateTime.Now` in Engine or Domain logic.

## Commands

```powershell
dotnet build -warnaserror        # whole solution
dotnet test                      # all tests
./scripts/check.ps1              # build + test, as run before every commit
./scripts/publish.ps1            # release: zip and per-user setup file in publish/ (needs Inno Setup 6)
```

Run the app: `dotnet run --project src/ChurchSlides.App`. With no Library folder in `%LOCALAPPDATA%\ChurchSlides\settings.json`, it offers **Choose folder** or **Create sample Library** (written into an empty folder you pick). The Output goes full screen on the first non-primary display (or `outputDisplay` in `settings.json`), else in a window. Log: `%LOCALAPPDATA%\ChurchSlides\logs\app.log`.

Project slash commands live in `.claude/commands/` and are .NET versions of the user-level (Python) ones, named `dotnet-*` so they don't collide with them: `/dotnet-verify` (format, warnings-as-errors build, tests, project rules), `/dotnet-test`, `/dotnet-simplify`, `/dotnet-push`. Run `/dotnet-verify` and `/dotnet-simplify` before every code commit. Do not use the user-level `/verify` here (it runs ruff/mypy/pytest).

The user guide (`docs/user/`) is written in batches with `/docs-next` (the next batch due, by hand), `/docs-write <batch>`, `/docs-review <batch>` and `/docs-run <from> <to>` (several batches by agents); state and rules are in `docs/user-work/` (`PROGRESS.md`, `WRITING-GUIDE.md`).

## Chunk routine (summary)

Plan (fresh session, write `docs/plans/Cx.y.md`) → Execute (fresh session, test-first) → Verify (`/dotnet-verify`, `/dotnet-simplify`, update `docs/TRACEABILITY.md` and `docs/STATUS.md`) → Commit with the chunk ID and requirement IDs in the message. New chunks are numbered from C11.7. A small fix skips the plan: test-first, verify, commit citing the requirement ID, one line in STATUS (DEVELOPMENT-PLAN section 3). Before a release, run `docs/checklists/RELEASE.md`.

## Local data

Machine-local data lives in `%LOCALAPPDATA%\ChurchSlides\` (never in the Library). The Library is a user-chosen synced folder of plain JSON files. Never store absolute paths in Library files.
