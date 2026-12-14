using System.Text.Json;
using VerityDQ.Application.Profiling;
using Xunit;

namespace VerityDQ.Tests;

public class DataQualityProfilerTests
{
    [Fact]
    public void Profile_ShouldCalculateAttributeStatistics()
    {
        var json = """
        [
            { "UWI": "1001", "GROUND_ELEV": 1200.5, "WELL_NAME": "Well A" },
            { "UWI": "1002", "GROUND_ELEV": 1250.0, "WELL_NAME": null },
            { "UWI": "1003", "GROUND_ELEV": null, "WELL_NAME": "" },
            { "UWI": "1004", "GROUND_ELEV": 1200.5 },
            { "UWI": "1005", "WELL_NAME": "Well A" },
            { "UWI": "1006", "GROUND_ELEV": -99999.000000000, "WELL_NAME": "UNKNOWN" },
            { "UWI": "1007", "GROUND_ELEV": 1300.0, "WELL_NAME": "Well B", "COMPLETION_DATE": "1900-01-01" }
        ]
        """;

        using var document = JsonDocument.Parse(json);
        var records = document.RootElement.EnumerateArray().ToList();
        var attributes = new[] { "UWI", "GROUND_ELEV", "WELL_NAME", "COMPLETION_DATE" };

        var profiler = new DataQualityProfiler();
        var result = profiler.Profile("WellBore", records, attributes);

        Assert.Equal(7, result.RecordCount);

        var elevation = result.Attributes.Single(a => a.AttributeName == "GROUND_ELEV");
        Assert.Equal(1, elevation.MissingCount);
        Assert.Equal(1, elevation.NullCount);
        Assert.Equal(0, elevation.EmptyCount);
        Assert.Equal(3, elevation.DistinctCount);
        Assert.Equal(1, elevation.SentinelCount);
        Assert.Equal(1200.5m, elevation.MinimumNumericValue);
        Assert.Equal(1300.0m, elevation.MaximumNumericValue);

        var completionDate = result.Attributes.Single(a => a.AttributeName == "COMPLETION_DATE");
        Assert.Equal(1, completionDate.SentinelCount);
        Assert.Null(completionDate.MinimumDateValue);
        Assert.Null(completionDate.MaximumDateValue);

        var wellName = result.Attributes.Single(a => a.AttributeName == "WELL_NAME");
        Assert.Equal(1, wellName.MissingCount);
        Assert.Equal(1, wellName.NullCount);
        Assert.Equal(1, wellName.EmptyCount);
        Assert.Equal(2, wellName.DistinctCount);
        Assert.Equal(1, wellName.SentinelCount);
    }
}