using System.Text.Json;
using System.Text.Json.Serialization;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Tests;

public class PriorityAttributeCatalogTests
{
    private static string GetCatalogPath() => Path.Combine(AppContext.BaseDirectory, "Data", "Catalogs", "PriorityAttributes", "wellbore-priority-attributes.json");

    [Fact]
    public async Task Catalog_ShouldContainSevenWellBorePriorityAttributes()
    {
        var path = GetCatalogPath();
        Assert.True(File.Exists(path), $"Catalog not found: {path}");

        await using var stream = File.OpenRead(path);
        var attributes = await JsonSerializer.DeserializeAsync<List<PriorityAttributeDefinition>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(attributes);
        Assert.Equal(7, attributes.Count);
        Assert.Equal(7, attributes.Select(x => x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(attributes, x =>
        {
            Assert.Equal("WellBore", x.DataType);
            Assert.False(string.IsNullOrWhiteSpace(x.Name));
            Assert.False(string.IsNullOrWhiteSpace(x.Description));
            Assert.NotEmpty(x.DataAttributes);
            Assert.True(x.IsMandatory);
            Assert.False(string.IsNullOrWhiteSpace(x.Source));
        });
        Assert.Equal(Enumerable.Range(1, 7), attributes.OrderBy(x => x.DisplayOrder).Select(x => x.DisplayOrder));
    }
}