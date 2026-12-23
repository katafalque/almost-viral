using System;
using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    // SPEC-milestones.md §9 test 11.
    public class MilestoneCatalogTests
    {
        [Test]
        public void Catalog_SortsAscending_AndRejectsDuplicateIds()
        {
            var defs = new List<MilestoneDef>
            {
                new MilestoneDef("ms_10k", 10_000, "Trend Setter", "10,000 FOLLOWERS", "", 2500),
                new MilestoneDef("ms_1k", 1_000, "Rising Star", "1,000 FOLLOWERS", "", 250),
                new MilestoneDef("ms_100k", 100_000, "Main Character", "100,000 FOLLOWERS", "", 25000),
            };

            var catalog = new MilestoneCatalog(defs);

            Assert.AreEqual(3, catalog.All.Count);
            Assert.AreEqual("ms_1k", catalog.All[0].Id);
            Assert.AreEqual("ms_10k", catalog.All[1].Id);
            Assert.AreEqual("ms_100k", catalog.All[2].Id);

            var dupes = new List<MilestoneDef>
            {
                new MilestoneDef("ms_1k", 1_000, "Rising Star", "1,000 FOLLOWERS", "", 250),
                new MilestoneDef("ms_1k", 2_000, "Dupe", "2,000 FOLLOWERS", "", 500),
            };

            Assert.Throws<ArgumentException>(() => new MilestoneCatalog(dupes));
        }
    }
}
