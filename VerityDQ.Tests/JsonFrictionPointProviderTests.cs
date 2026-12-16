using System;
using System.Collections.Generic;
using System.Text;
using VerityDQ.Application;

namespace VerityDQ.Tests
{
    public class JsonFrictionPointProviderTests
    {
        private static string GetCatalogPath()
        {
            return Path.Combine(AppContext.BaseDirectory, "Data", "Catalogs", "FrictionPoints", "wellbore-friction-points.json");
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnAllFrictionPoints()
        {
            var provider = new JsonFrictionPointProvider(GetCatalogPath());

            var frictionPoints = await provider.GetAllAsync();

            Assert.Equal(45, frictionPoints.Count);
        }

        [Fact]
        public async Task GetByDataTypeAsync_ShouldReturnMatchingFrictionPoints()
        {
            var provider = new JsonFrictionPointProvider(GetCatalogPath());

            var frictionPoints = await provider.GetByDataTypeAsync("WellBore");

            Assert.Equal(45, frictionPoints.Count);
            Assert.All(frictionPoints, point => Assert.Equal("WellBore", point.DataType));
        }

        [Fact]
        public async Task GetByDataTypeAsync_ShouldBeCaseInsensitive()
        {
            var provider = new JsonFrictionPointProvider(GetCatalogPath());

            var frictionPoints = await provider.GetByDataTypeAsync("wellbore");

            Assert.Equal(45, frictionPoints.Count);
        }

        [Fact]
        public async Task GetByDataTypeAsync_ShouldReturnEmptyForUnknownDataType()
        {
            var provider = new JsonFrictionPointProvider(GetCatalogPath());

            var frictionPoints = await provider.GetByDataTypeAsync("MarkerPick");

            Assert.Empty(frictionPoints);
        }
    }
}
