using VerityDQ.Application;
using VerityDQ.Core.DataQuality;

namespace VerityDQ.Tests;

public class JsonPriorityAttributeProviderTests
{
    private static string GetCatalogPath() => Path.Combine(AppContext.BaseDirectory, "Data", "Catalogs", "PriorityAttributes", "wellbore-priority-attributes.json");

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllPriorityAttributes()
    {
        var provider = new JsonPriorityAttributeProvider(GetCatalogPath());

        var attributes = await provider.GetAllAsync();

        Assert.Equal(7, attributes.Count);
    }

    [Fact]
    public async Task GetByDataTypeAsync_ShouldReturnMatchingPriorityAttributes()
    {
        var provider = new JsonPriorityAttributeProvider(GetCatalogPath());

        var attributes = await provider.GetByDataTypeAsync("WellBore");

        Assert.Equal(7, attributes.Count);
        Assert.All(attributes, attribute => Assert.Equal("WellBore", attribute.DataType));
    }

    [Fact]
    public async Task GetByDataTypeAsync_ShouldBeCaseInsensitive()
    {
        var provider = new JsonPriorityAttributeProvider(GetCatalogPath());

        var attributes = await provider.GetByDataTypeAsync("wellbore");

        Assert.Equal(7, attributes.Count);
    }

    [Fact]
    public async Task GetByDataTypeAsync_ShouldReturnEmptyForUnknownDataType()
    {
        var provider = new JsonPriorityAttributeProvider(GetCatalogPath());

        var attributes = await provider.GetByDataTypeAsync("MarkerPick");

        Assert.Empty(attributes);
    }
}