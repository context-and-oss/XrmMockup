using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using DG.Tools.XrmMockup;
using DG.Tools.XrmMockup.Internal;
using Microsoft.Xrm.Sdk.Metadata;
using Xunit;

namespace DG.XrmMockupTest
{
    public class TestMetadataCulture : IClassFixture<XrmMockupFixture>
    {
        private readonly XrmMockupFixture fixture;
        private static readonly string[] SyntheticNames = { "mock_aa_record", "mock_i_record" };

        public TestMetadataCulture(XrmMockupFixture fixture)
        {
            this.fixture = fixture;
        }

        [Theory]
        [InlineData("en-US", "da-DK", false)]
        [InlineData("da-DK", "en-US", false)]
        [InlineData("en-US", "nb-NO", false)]
        [InlineData("nb-NO", "en-US", false)]
        [InlineData("en-US", "da-DK", true)]
        [InlineData("da-DK", "en-US", true)]
        [InlineData("en-US", "nb-NO", true)]
        [InlineData("nb-NO", "en-US", true)]
        [InlineData("en-US", "en-US", false)]
        [InlineData("da-DK", "da-DK", false)]
        public void EntityMetadataLookupSurvivesCultureChange(string loadCulture, string queryCulture, bool reuseCache)
        {
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(loadCulture);
                var settings = new XrmMockupSettings
                {
                    MetadataDirectoryPath = fixture.Settings.MetadataDirectoryPath,
                    IncludeAllWorkflows = false,
                    EnableProxyTypes = false,
                    BasePluginTypes = Array.Empty<Type>(),
                    CodeActivityInstanceTypes = Array.Empty<Type>()
                };
                var cache = Core.BuildStaticMetadataCache(settings);

                // Exercise the legacy/default comparer too: callers can supply metadata directly,
                // and merely copying a SortedDictionary can preserve its old search-tree layout.
                cache.Metadata.EntityMetadata = new SortedDictionary<string, EntityMetadata>(
                    cache.Metadata.EntityMetadata.ToDictionary(p => p.Key, p => p.Value));
                // Use a synthetic publisher prefix. The aa digraph in the table names changes
                // ordering in Danish/Norwegian; surrounding names determine the search-tree shape.
                foreach (var name in new[]
                {
                    "mock_m_record", "mock_k_record", "mock_aa_spare", "mock_aac_record",
                    "mock_aa_record", "mock_i_record", "mock_aab_record", "mock_z_record"
                })
                {
                    // Only metadata lookups are tested; these tables do not need generated types.
                    cache.Metadata.EntityMetadata.Add(name, new EntityMetadata
                    {
                        LogicalName = name
                    });
                }

                var core = new Core(settings, cache);
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(queryCulture);
                if (reuseCache)
                {
                    // A new simulation can run on a different-culture test thread while sharing
                    // metadata loaded by the first simulation.
                    core = new Core(settings, cache);
                }

                var catalog = ((MetadataSkeleton)typeof(Core)
                    .GetField("metadata", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(core)).EntityMetadata;
                Assert.All(SyntheticNames, name =>
                {
                    Assert.Contains(name, catalog.Select(p => p.Key));
                    Assert.Equal(name, core.GetEntityMetadata(name).LogicalName);
                });
                foreach (var entry in catalog)
                {
                    Assert.Same(entry.Value, core.GetEntityMetadata(entry.Key));
                }
                Assert.Throws<MockupException>(() => core.GetEntityMetadata("missing_entity"));
                Assert.Throws<MockupException>(() => core.GetEntityMetadata("MOCK_AA_RECORD"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        [Fact]
        public void XmlMetadataCatalogUsesOrdinalComparison()
        {
            var metadata = Utility.GetMetadata(fixture.Settings.MetadataDirectoryPath);
            Assert.Same(StringComparer.Ordinal, metadata.EntityMetadata.Comparer);
        }
    }
}
