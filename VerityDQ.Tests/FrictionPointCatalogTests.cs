using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Tests
{
    public class FrictionPointCatalogTests
    {
        [Fact]
        public async Task WellBoreFrictionPoints_ShouldLoadAllDefinitions()
        {
            var filePath = Path.Combine(AppContext.BaseDirectory, "Data", "Catalogs", "FrictionPoints", "wellbore-friction-points.json");

            Assert.True(File.Exists(filePath), $"Friction point catalog not found: {filePath}");

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new JsonStringEnumConverter());

            var json = await File.ReadAllTextAsync(filePath);
            var frictionPoints = JsonSerializer.Deserialize<List<FrictionPointDefinition>>(json, options);

            Assert.NotNull(frictionPoints);
            Assert.Equal(50, frictionPoints.Count);
            Assert.Equal(50, frictionPoints.Select(x => x.Id).Distinct().Count());
            Assert.Equal("WB-001", frictionPoints.First().Id);
            Assert.Equal("WB-050", frictionPoints.Last().Id);
            Assert.All(frictionPoints, x =>
            {
                Assert.False(string.IsNullOrWhiteSpace(x.Id));
                Assert.Equal("WellBore", x.DataType);
                Assert.False(string.IsNullOrWhiteSpace(x.Description));
                Assert.NotEmpty(x.Applicability);
                Assert.False(string.IsNullOrWhiteSpace(x.Source));
                Assert.True(Enum.IsDefined(x.AssessmentReadiness));
            });
        }
    }
}
