using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using WeatherDataset.Models;

namespace WeatherDataset.Services;

public class WeatherService
{
    private readonly string[] _possiblePaths;
    private List<WeatherRecord>? _cache;
    private readonly object _lock = new();

    public WeatherService()
    {
        // Try several locations: base dir (published), current dir (dotnet run), repo root
        _possiblePaths = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "weatherHistory.csv"),
            Path.Combine(Directory.GetCurrentDirectory(), "weatherHistory.csv"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "weatherHistory.csv")
        };
    }

    private string? ResolveCsvPath()
    {
        foreach (var p in _possiblePaths)
        {
            if (File.Exists(p)) return p;
        }
        return null;
    }

    private void EnsureLoaded()
    {
        if (_cache != null) return;
        lock (_lock)
        {
            if (_cache != null) return;
            var path = ResolveCsvPath();
            if (path is null) throw new FileNotFoundException("weatherHistory.csv not found. Place it next to the executable or the project root.");

            using var reader = new StreamReader(path);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null,
                BadDataFound = null,
            };
            using var csv = new CsvReader(reader, config);
            var records = new List<WeatherRecord>();
            try
            {
                records = csv.GetRecords<WeatherRecord>().ToList();
            }
            catch (Exception)
            {
                // Try manual parsing fallback (very robust simple split)
                reader.BaseStream.Seek(0, SeekOrigin.Begin);
                reader.DiscardBufferedData();
                var lines = new List<string>();
                string? line;
                while ((line = reader.ReadLine()) != null) lines.Add(line);
                if (lines.Count <= 1) throw;
                var header = lines[0].Split(',');
                for (int i = 1; i < lines.Count; i++)
                {
                    var parts = SplitCsvLine(lines[i]);
                    if (parts.Length < 12) continue;
                    if (!DateTime.TryParse(parts[0], out var dt)) continue;
                    records.Add(new WeatherRecord
                    {
                        FormattedDate = dt,
                        Summary = parts[1],
                        PrecipType = parts[2],
                        TemperatureC = ParseDouble(parts[3]),
                        ApparentTemperatureC = ParseDouble(parts[4]),
                        Humidity = ParseDouble(parts[5]),
                        WindSpeedKmh = ParseDouble(parts[6]),
                        WindBearingDegrees = ParseDouble(parts[7]),
                        VisibilityKm = ParseDouble(parts[8]),
                        CloudCover = ParseDouble(parts[9]),
                        PressureMillibars = ParseDouble(parts[10]),
                        DailySummary = parts[11]
                    });
                }
            }

            _cache = records;
        }
    }

    private static double ParseDouble(string s)
    {
        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0.0;
    }

    private static string[] SplitCsvLine(string line)
    {
        // naive CSV splitter that handles quoted commas
        var result = new List<string>();
        var cur = new System.Text.StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"') { inQuotes = !inQuotes; continue; }
            if (c == ',' && !inQuotes)
            {
                result.Add(cur.ToString());
                cur.Clear();
                continue;
            }
            cur.Append(c);
        }
        result.Add(cur.ToString());
        return result.ToArray();
    }

    public IEnumerable<WeatherRecord> QueryRecords(DateTime? start = null, DateTime? end = null, double? minTemp = null, double? maxTemp = null, string? summaryContains = null, string? precipType = null)
    {
        EnsureLoaded();
        var q = _cache!.AsEnumerable();
        if (start.HasValue) q = q.Where(r => r.FormattedDate >= start.Value);
        if (end.HasValue) q = q.Where(r => r.FormattedDate <= end.Value);
        if (minTemp.HasValue) q = q.Where(r => r.TemperatureC >= minTemp.Value);
        if (maxTemp.HasValue) q = q.Where(r => r.TemperatureC <= maxTemp.Value);
        if (!string.IsNullOrWhiteSpace(summaryContains)) q = q.Where(r => r.Summary != null && r.Summary.Contains(summaryContains, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(precipType)) q = q.Where(r => r.PrecipType != null && r.PrecipType.Equals(precipType, StringComparison.OrdinalIgnoreCase));
        return q;
    }

    public WeatherRecord? GetByIndex(int index)
    {
        EnsureLoaded();
        if (index < 0 || index >= _cache!.Count) return null;
        return _cache[index];
    }

    public IEnumerable<WeatherRecord> GetSample(int n)
    {
        EnsureLoaded();
        return _cache!.Take(n);
    }

    public object GetStatistics()
    {
        EnsureLoaded();
        var total = _cache!.Count;
        var avg = _cache.Average(r => r.TemperatureC);
        var min = _cache.Min(r => r.TemperatureC);
        var max = _cache.Max(r => r.TemperatureC);
        var byPrecip = _cache.GroupBy(r => r.PrecipType ?? "(none)").ToDictionary(g => g.Key, g => g.Count());
        return new { total, avg, min, max, byPrecip };
    }

    // CRUD operations
    public int AddRecord(WeatherRecord rec, bool persist = true)
    {
        EnsureLoaded();
        lock (_lock)
        {
            _cache!.Add(rec);
            var idx = _cache.Count - 1;
            if (persist) _ = SaveToCsv();
            return idx;
        }
    }

    public bool UpdateRecord(int index, WeatherRecord rec, bool persist = true)
    {
        EnsureLoaded();
        lock (_lock)
        {
            if (index < 0 || index >= _cache!.Count) return false;
            _cache[index] = rec;
            if (persist) _ = SaveToCsv();
            return true;
        }
    }

    public bool DeleteRecord(int index, bool persist = true)
    {
        EnsureLoaded();
        lock (_lock)
        {
            if (index < 0 || index >= _cache!.Count) return false;
            _cache.RemoveAt(index);
            if (persist) _ = SaveToCsv();
            return true;
        }
    }

    // Save current cache back to CSV file (returns true on success)
    public bool SaveToCsv()
    {
        EnsureLoaded();
        lock (_lock)
        {
            var path = ResolveCsvPath() ?? Path.Combine(Directory.GetCurrentDirectory(), "weatherHistory.csv");
            try
            {
                using var writer = new StreamWriter(path, false);
                var config = new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HasHeaderRecord = true,
                };
                using var csv = new CsvWriter(writer, config);
                csv.WriteHeader<WeatherRecord>();
                csv.NextRecord();
                foreach (var r in _cache!)
                {
                    csv.WriteRecord(r);
                    csv.NextRecord();
                }
                return true;
            }
            catch
            {
                // ignore write errors
                return false;
            }
        }
    }
}
