# Bulk Import Review .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs): 70 lines of ASP.NET Core minimal APIs (`net8.0`). It mirrors the TypeScript twin (`newcodex3-37-bulk-import-review-tool`), and it gets one thing the TypeScript version misses, **idempotent commit**, while introducing new bugs of its own. Nothing was built or run for this guide; framework defaults are marked **(verify)**.

## 1. Program.cs Trace

| Lines | What it does | Notes |
| --- | --- | --- |
| 1-4 | Builder, allow-any CORS | No auth, no health route |
| 6 | `batch-1`, status `Validated`, mapping `Email -> email`, `Name -> name` | Same seed as the TypeScript twin |
| 7-11 | Two staging rows (Ada valid; `not-an-email` with an error), `Committed = false` | `StagingRow` is a class, so `Committed` is mutable |
| 12 | `committed` list of `ImportedRecord` | |
| 14-15 | List batches; list rows for a batch | Unknown batch gives an empty list |
| 16-21 | Create a batch: `Uploaded`, empty mapping, 201 + Location | `input.Csv` is bound and ignored; no parser |
| 23-30 | Save the mapping, set `Mapped` | No column checks; any status can go back to `Mapped` |
| 32-41 | Commit rows with no errors **and `!row.Committed`**; each record gets `rec-{Count+1}` and `ExternalKey = Raw["Email"]` or `row-N`; mark the row committed; 202 | Idempotent per row; **batch status never set to `Committed`** |
| 43-48 | Rollback: `RemoveAll` by batch, reset every row's `Committed` | Allows a clean re-commit; status not set to `RolledBack` |
| 52-70 | `ImportBatch` and `StagingRow` classes, records, `ImportStatus` enum (6 states) | `RolledBack` and `Approved` are never used |

## 2. Findings

| ID | Finding | Evidence | Fix |
| --- | --- | --- | --- |
| N-F1 | CSV never parsed | Line 18 ignores `input.Csv` | A parser (CsvHelper or hand-rolled), then stage rows |
| N-F2 | Duplicate record IDs after a partial rollback | Line 37 uses `committed.Count + 1`; rec-1 (batch A), rec-2 (batch B), roll back A, and the next record is rec-2 again | `Guid.NewGuid()` |
| N-F3 | Batch status not updated on commit or rollback | Lines 32-48 never touch `batch.Status` | Set `Committed` / `RolledBack` through a transition check |
| N-F4 | No approval gate | Commit works from any status | Require `Approved` |
| N-F5 | Mapping not applied | Line 37 stores `row.Raw` | Store normalized data |
| N-F6 | Check-then-set race on `Committed` | Lines 34-38 run on thread-pool threads; two concurrent commits can both read `false` | Lock per batch, or a database unique constraint on `(BatchId, ExternalKey)` |
| N-F7 | `Accepted` Location points to a route that does not exist | Line 40; there is no `GET /api/batches/{id}` | Add the route, or return 200 |
| N-F8 | External key is case-sensitive | `GetValueOrDefault("Email", ...)` uses the raw value | Normalize (trim, lowercase) before keying |

## 3. Behaviour to Expect (read, not run)

| Sequence | Expected |
| --- | --- |
| Commit `batch-1` twice | `{committed: 1}` then `{committed: 0}`, the opposite of the TypeScript twin, which returns 1 and 1 (verified there) |
| Commit, roll back, commit | 1, removed 1, then 1 again |
| Commit an `Uploaded` batch | 202 with 0, status unchanged |
| Body over the default request size limit | 413 from Kestrel **(verify the default for your version)** |

## 4. Cross-Stack Comparison

| Concern | .NET (this repo) | TypeScript twin |
| --- | --- | --- |
| Idempotent commit | yes (row flag) | no (verified duplicates) |
| External key | Email or `row-N` | none |
| Status after commit | unchanged | `COMMITTED` |
| Rollback resets rows | yes | n/a (no row flag) |
| Record IDs | `rec-N`, can collide | `randomUUID()` |
| Thread safety | race on `Committed` | single-threaded |
| Body size | Kestrel default **(verify)** | 4 MB JSON limit |

## 5. Exercises

**N1. Parse on upload.** Goal: split `input.Csv` into staging rows with a parser that handles quoted commas. Check: `Email,Name\r\nada@example.com,"Lovelace, Ada"` creates one row whose `Name` is `Lovelace, Ada`.

**N2. Unique IDs.** Goal: replace `rec-{Count+1}` with `Guid.NewGuid()`. Check: replay the partial-rollback sequence from N-F2 and assert that all IDs are distinct.

**N3. Transition table.** Goal: `static bool CanMove(ImportStatus from, ImportStatus to)` covering `Uploaded -> Mapped -> Validated -> Approved -> Committed -> RolledBack`. Check: committing a `Mapped` batch returns 409, and rollback sets `RolledBack`.

**N4. Normalize before keying.** Goal: apply the mapping, trim, and lowercase the email, then key on it. Check: `Ada@Example.com ` and `ada@example.com` in one batch produce one record.

**N5. Concurrency.** Goal: wrap the commit loop in `lock (rows) { ... }`. Check: write the two-thread interleaving that duplicates a record without the lock, and show which line serializes it.

## 6. Production Checklist

- A robust CSV parser with file-size and row-count limits.
- Mapping validation before row normalization.
- Commit inside a database transaction, with a unique `(BatchId, ExternalKey)` constraint as the real idempotency guarantee.
- Async parsing and validation workers for large files, with progress.
- Approval permission for commit; an audit trail for commit and rollback.

## 7. Interview Prompts

- Why not write CSV rows directly into production tables?
- How do you make a bulk import rollbackable, and what if records were edited after import?
- What makes a commit operation idempotent, and why is an in-memory flag not enough under concurrency?
- Why can `Count + 1` IDs collide after `RemoveAll`?

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` next to the TypeScript twin, whose behaviour was verified by running it. No `dotnet` commands were run. The client is a hardcoded mock, and its `tsconfig.json` extends a base file that exists only in the parent monorepo.
