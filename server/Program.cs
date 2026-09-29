var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var batches = new List<ImportBatch> { new("batch-1", "contacts-july.csv", ImportStatus.Validated, new Dictionary<string, string> { ["Email"] = "email", ["Name"] = "name" }) };
var rows = new List<StagingRow>
{
    new("batch-1", 1, new Dictionary<string, string> { ["Email"] = "ada@example.com", ["Name"] = "Ada" }, Array.Empty<string>(), false),
    new("batch-1", 2, new Dictionary<string, string> { ["Email"] = "not-an-email", ["Name"] = "Broken" }, new[] { "email is invalid" }, false)
};
var committed = new List<ImportedRecord>();

app.MapGet("/api/batches", () => Results.Ok(batches));
app.MapGet("/api/batches/{batchId}/rows", (string batchId) => Results.Ok(rows.Where(row => row.BatchId == batchId)));
app.MapPost("/api/batches", (CreateBatch input) =>
{
    var batch = new ImportBatch($"batch-{batches.Count + 1}", input.SourceName, ImportStatus.Uploaded, new());
    batches.Add(batch);
    return Results.Created($"/api/batches/{batch.Id}", batch);
});

app.MapPost("/api/batches/{batchId}/map", (string batchId, SaveMapping input) =>
{
    var batch = batches.FirstOrDefault(item => item.Id == batchId);
    if (batch is null) return Results.NotFound();
    batch.Mapping = input.Mapping;
    batch.Status = ImportStatus.Mapped;
    return Results.Ok(batch);
});

app.MapPost("/api/batches/{batchId}/commit", (string batchId) =>
{
    var validRows = rows.Where(row => row.BatchId == batchId && row.Errors.Length == 0 && !row.Committed).ToArray();
    foreach (var row in validRows)
    {
        committed.Add(new($"rec-{committed.Count + 1}", batchId, row.Raw.GetValueOrDefault("Email", $"row-{row.RowNumber}"), row.Raw));
        row.Committed = true;
    }
    return Results.Accepted($"/api/batches/{batchId}", new { committed = validRows.Length });
});

app.MapPost("/api/batches/{batchId}/rollback", (string batchId) =>
{
    var removed = committed.RemoveAll(record => record.BatchId == batchId);
    foreach (var row in rows.Where(row => row.BatchId == batchId)) row.Committed = false;
    return Results.Ok(new { removed });
});

app.Run();

class ImportBatch(string id, string sourceName, ImportStatus status, Dictionary<string, string> mapping)
{
    public string Id { get; } = id;
    public string SourceName { get; } = sourceName;
    public ImportStatus Status { get; set; } = status;
    public Dictionary<string, string> Mapping { get; set; } = mapping;
}
class StagingRow(string batchId, int rowNumber, Dictionary<string, string> raw, string[] errors, bool committed)
{
    public string BatchId { get; } = batchId;
    public int RowNumber { get; } = rowNumber;
    public Dictionary<string, string> Raw { get; } = raw;
    public string[] Errors { get; } = errors;
    public bool Committed { get; set; } = committed;
}
record ImportedRecord(string Id, string BatchId, string ExternalKey, Dictionary<string, string> Data);
record CreateBatch(string SourceName, string Csv);
record SaveMapping(Dictionary<string, string> Mapping);
enum ImportStatus { Uploaded, Mapped, Validated, Approved, Committed, RolledBack }
