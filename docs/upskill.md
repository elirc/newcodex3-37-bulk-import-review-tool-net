# Bulk Import Review .NET Upskill Notes

## Core patterns

- Stage uploaded rows before writing production records.
- Store row-level validation errors for actionable review.
- Commit idempotently by batch and external key.
- Keep provenance so rollback only removes records from the selected batch.

## Production checklist

- Add robust CSV parser and file-size limits.
- Validate mappings before row normalization.
- Commit in a database transaction.
- Add async parsing and validation workers for large files.

## Interview prompts

- Why not write CSV rows directly into production tables?
- How do you make a bulk import rollbackable?
- What makes a commit operation idempotent?
