# WeatherDataset Minimal API

This is a small .NET 7 Minimal API that serves `weatherHistory.csv` as a JSON dataset.

How to run (Windows PowerShell):

```powershell
# From project folder
dotnet restore
dotnet run --project "WeatherDataset.csproj"
```

Default endpoints:

- GET /health -> { status: "ok" }
- GET /records -> all records (supports query params: page, pageSize, start, end, minTemp, maxTemp, summary, precipType)
  - `start` and `end` are ISO-8601 date/times
  - `minTemp` and `maxTemp` are in Celsius
- GET /records/{index} -> single record by zero-based index
- GET /sample?n=10 -> first `n` records (default 10)
- GET /stats -> dataset statistics (count, avg/min/max temp, counts by precip)

Notes:
- Place `weatherHistory.csv` next to the project file or next to the built executable. The service will try multiple locations (AppContext.BaseDirectory and current directory).
- It uses `CsvHelper` to parse the CSV; a fallback naive parser is included in case of parsing errors.

If you want, I can:
- Add Dockerfile
- Add more endpoints (group by day/month, time-series aggregation)
- Add unit tests
