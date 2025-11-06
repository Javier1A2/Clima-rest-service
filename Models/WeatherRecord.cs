using System.Globalization;
using CsvHelper.Configuration.Attributes;

namespace WeatherDataset.Models
{
    public class WeatherRecord
    {
        [Name("Formatted Date")]
        public DateTime FormattedDate { get; set; }

        [Name("Summary")]
        public string? Summary { get; set; }

        [Name("Precip Type")]
        public string? PrecipType { get; set; }

        [Name("Temperature (C)")]
        public double TemperatureC { get; set; }

        [Name("Apparent Temperature (C)")]
        public double ApparentTemperatureC { get; set; }

        [Name("Humidity")]
        public double Humidity { get; set; }

        [Name("Wind Speed (km/h)")]
        public double WindSpeedKmh { get; set; }

        [Name("Wind Bearing (degrees)")]
        public double WindBearingDegrees { get; set; }

        [Name("Visibility (km)")]
        public double VisibilityKm { get; set; }

        // Header is "Loud Cover" in the CSV; map to CloudCover
        [Name("Loud Cover")]
        public double CloudCover { get; set; }

        [Name("Pressure (millibars)")]
        public double PressureMillibars { get; set; }

        [Name("Daily Summary")]
        public string? DailySummary { get; set; }
    }
}
