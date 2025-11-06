using System.Globalization;
using WeatherDataset.Services;
using WeatherDataset.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<WeatherService>();

var app = builder.Build();
// Serve static files (wwwroot)
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Get records with optional filters and pagination
app.MapGet("/records", (HttpRequest request, WeatherService svc) =>
{
    var q = request.Query;
    int page = int.TryParse(q["page"], out var p) ? Math.Max(1, p) : 1;
    int pageSize = int.TryParse(q["pageSize"], out var ps) ? Math.Clamp(ps, 1, 1000) : 100;

    DateTime? start = null, end = null;
    if (DateTime.TryParse(q["start"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var s)) start = s;
    if (DateTime.TryParse(q["end"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var e)) end = e;

    double? minTemp = double.TryParse(q["minTemp"], NumberStyles.Any, CultureInfo.InvariantCulture, out var mt) ? mt : (double?)null;
    double? maxTemp = double.TryParse(q["maxTemp"], NumberStyles.Any, CultureInfo.InvariantCulture, out var Mx) ? Mx : (double?)null;
    string? summary = q["summary"].FirstOrDefault();
    string? precip = q["precipType"].FirstOrDefault();

    var filtered = svc.QueryRecords(start, end, minTemp, maxTemp, summary, precip);
    var total = filtered.Count();
    var pageItems = filtered.Skip((page - 1) * pageSize).Take(pageSize);

    return Results.Ok(new { total, page, pageSize, items = pageItems });
});

app.MapGet("/records/{index:int}", (int index, WeatherService svc) =>
{
    var rec = svc.GetByIndex(index);
    return rec is null ? Results.NotFound() : Results.Ok(rec);
});

app.MapGet("/sample", (int? n, WeatherService svc) =>
{
    int take = (n ?? 10);
    return Results.Ok(svc.GetSample(take));
});

app.MapGet("/stats", (WeatherService svc) =>
{
    var s = svc.GetStatistics();
    return Results.Ok(s);
});

// CRUD endpoints: Create, Update, Delete
app.MapPost("/records", (WeatherRecord record, WeatherService svc) =>
{
    var idx = svc.AddRecord(record);
    return Results.Created($"/records/{idx}", new { index = idx });
});

app.MapPut("/records/{index:int}", (int index, WeatherRecord record, WeatherService svc) =>
{
    var ok = svc.UpdateRecord(index, record);
    return ok ? Results.NoContent() : Results.NotFound();
});

app.MapDelete("/records/{index:int}", (int index, WeatherService svc) =>
{
    var ok = svc.DeleteRecord(index);
    return ok ? Results.NoContent() : Results.NotFound();
});

app.Run();
