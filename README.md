# 37. Bulk Import Review Tool (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app for staged CSV imports: upload, column mapping, row validation, commit, and rollback. It is the .NET twin of `newcodex3-37-bulk-import-review-tool`.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 70 lines: batches, staging rows, mapping, commit, rollback |
| `server/BulkImportReview.Api.csproj` | Web SDK, `net8.0`, no package references |
| `client/` | A hardcoded review UI mock; it does not call the API |
| `docs/upskill.md` | Trace, findings, cross-stack comparison, exercises |

Commit is idempotent per staging row (unlike the TypeScript twin), and rollback resets rows so they can be re-committed. Not implemented: CSV parsing (the `Csv` field is ignored), applying the mapping, approval, and batch status updates on commit or rollback. Record IDs can collide after a partial rollback.

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK.

Start with [docs/upskill.md](docs/upskill.md).
