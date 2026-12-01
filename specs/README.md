# Executable specs

Specs are Markdown files in this folder. Each acceptance criterion has a stable ID
(`GOT-001.1`) and is linked to xUnit tests with `[Spec("GOT-001.1")]`.
`SpecCoverageTests` (in `tests/GardenOfTime.Tests/Specs`) fails the build when specs and tests drift.

## What the guard checks
- Every criterion ID found in `specs/*.md` has at least one test with `[Spec("<id>")]`.
- Every `[Spec]` ID refers to a criterion that exists.
- IDs are unique across all specs.
- Criteria marked `[draft]` are *pending*: they may have no test (reported, not failed).
  Once a test is added, remove `[draft]` (a draft criterion that already has a test fails, so drafts don't linger).

The test output lists `IMPLEMENTED`, `PENDING (draft)` and `MISSING`.

## Criterion format
One line per criterion, exactly:

    1. **GOT-001.1** Plain-language, testable statement.
    2. **GOT-001.2** [draft] Not implemented yet.

## Adding a spec (human or agent)
1. Copy `_template.md` to `NNN-short-name.md` and pick the next free ID `GOT-NNN`.
2. Write the Intent and numbered criteria (`GOT-NNN.1`, `.2`, ...). Each must be observable and testable.
3. Add tests tagged `[Spec("GOT-NNN.k")]` (several IDs allowed per test; a criterion may have many tests).
4. Run `dotnet test`. Filter by spec: `dotnet test --filter "Spec=GOT-001.1"`.

Never renumber or reuse an ID; mark obsolete criteria by deleting them along with their tests.
