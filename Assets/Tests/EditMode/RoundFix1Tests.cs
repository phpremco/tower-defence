using System.Collections.Generic;
using Game.Bosses;
using Game.Levels;
using Game.PathObjects;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Round FIX1 (Remco's play of 2026-12-15): the map opens on the continent of the level just played, a parking R.A.T.
    /// stops on the base's doorstep instead of inside the base, and a boss between acts is never left standing off its
    /// road. Pure rules plus the generated campaign and level data.
    /// </summary>
    public sealed class RoundFix1Tests
    {
        private const string CatalogPath = "Assets/_Project/Data/Levels/CampaignCatalog.asset";
        private const string RatPath = "Assets/_Project/Data/PathObjects/GroundDrone.asset";
        private const string PlayedLevelPath = "Assets/_Project/Data/Levels/Level_C2_01.asset";
        private const string ArenaPath = "Assets/_Project/Data/Levels/Arena/Arena_Lava.asset";
        private const float Step = 0.1f;

        private static CampaignCatalog Catalog => AssetDatabase.LoadAssetAtPath<CampaignCatalog>(CatalogPath);

        private static PathObjectDefinition Rat => AssetDatabase.LoadAssetAtPath<PathObjectDefinition>(RatPath);

        // ---------------------------------------------------------------- the map's first node

        private static List<bool> OpenUpTo(int count, int last)
        {
            var open = new List<bool>(count);
            for (int i = 0; i < count; i++)
            {
                open.Add(i <= last);
            }

            return open;
        }

        // Catches the map opening on the furthest continent after a level of an earlier one (C2_01 then continent 3).
        [Test]
        public void TheMap_BackFromALevel_OpensOnThatLevel()
        {
            CampaignCatalog catalog = Catalog;
            var played = AssetDatabase.LoadAssetAtPath<LevelDefinition>(PlayedLevelPath);
            Assert.IsNotNull(catalog, "the campaign catalog is missing");
            Assert.IsNotNull(played, "C2_01 is missing");
            int node = CampaignRules.NodeOf(catalog, played);
            Assert.GreaterOrEqual(node, 0, "C2_01 is not on the map");
            int furthest = catalog.Nodes.Count - 1;

            int start = CampaignRules.MapStartNode(catalog, OpenUpTo(catalog.Nodes.Count, furthest), played);

            Assert.AreEqual(node, start, "the map does not open on the level just played");
            Assert.AreEqual(catalog.Nodes[node].Region, catalog.Nodes[start].Region, "the map opens on another continent");
        }

        // Catches a fresh entry that no longer opens where the player is working.
        [Test]
        public void TheMap_OnAFreshEntry_OpensOnTheFurthestOpenLevel()
        {
            CampaignCatalog catalog = Catalog;
            int last = catalog.Nodes.Count / 2;

            Assert.AreEqual(last, CampaignRules.MapStartNode(catalog, OpenUpTo(catalog.Nodes.Count, last), null));
        }

        // Catches a start on a node the player cannot play, or on a level that is no map node (a practice arena).
        [Test]
        public void TheMap_AfterALockedOrUnmappedLevel_OpensOnTheFurthestOpenLevel()
        {
            CampaignCatalog catalog = Catalog;
            var played = AssetDatabase.LoadAssetAtPath<LevelDefinition>(PlayedLevelPath);
            var arena = AssetDatabase.LoadAssetAtPath<LevelDefinition>(ArenaPath);
            int node = CampaignRules.NodeOf(catalog, played);
            Assume.That(node, Is.GreaterThan(0), "C2_01 must have an open node before it for this case");
            List<bool> open = OpenUpTo(catalog.Nodes.Count, node - 1);

            Assert.AreEqual(node - 1, CampaignRules.MapStartNode(catalog, open, played), "a locked level was opened on");
            if (arena != null)
            {
                Assert.AreEqual(-1, CampaignRules.NodeOf(catalog, arena), "the arena is a map node");
                Assert.AreEqual(node - 1, CampaignRules.MapStartNode(catalog, open, arena), "an arena was opened on");
            }
        }

        // ---------------------------------------------------------------- the parking roller

        private static bool PastFive(Vector3 point) => point.x > 5f;

        // Catches a cut that leaves the covered ground in the road, cuts too early, or changes the waypoints before it.
        [Test]
        public void StopShortOf_EndsAtTheLastFreePoint_AndKeepsTheWayThere()
        {
            var route = new[] { new Vector3(0f, 0f, 0f), new Vector3(3f, 0f, 0f), new Vector3(3f, 0f, 0f) + Vector3.right * 6f };

            Vector3[] cut = RollerRoad.StopShortOf(route, route[0], 1, PastFive, Step);

            Assert.AreEqual(3, cut.Length);
            Assert.AreEqual(route[0], cut[0]);
            Assert.AreEqual(route[1], cut[1]);
            Assert.That(cut[2].x, Is.InRange(5f - Step - 0.001f, 5f), "the road does not end just before the covered ground");
        }

        [Test]
        public void StopShortOf_ARoadThatNeverComesOnTheCoveredGround_IsKept()
        {
            var route = new[] { Vector3.zero, new Vector3(4f, 0f, 0f) };

            Assert.AreSame(route, RollerRoad.StopShortOf(route, route[0], 1, PastFive, Step));
        }

        [Test]
        public void StopShortOf_ARollerOnTheCoveredGround_EndsWhereItStands()
        {
            var route = new[] { Vector3.zero, new Vector3(10f, 0f, 0f) };
            var stand = new Vector3(7f, 0f, 0f);

            Vector3[] cut = RollerRoad.StopShortOf(route, stand, 1, PastFive, Step);

            Assert.AreEqual(2, cut.Length);
            Assert.AreEqual(stand, cut[1]);
        }

        // Catches the R.A.T. parking inside the base: on every level of the map that offers it, its cut road ends outside
        // the base and its margin with road left to drive. The cause is shown too: some of those roads end under the base.
        [Test]
        public void TheRat_ParksOnTheDoorstep_OnEveryLevelThatOffersIt()
        {
            PathObjectDefinition rat = Rat;
            Assert.IsNotNull(rat, "the R.A.T. is missing");
            Assert.Greater(rat.ParkSeconds, 0f, "the R.A.T. no longer parks: this case is moot");
            Assert.Greater(rat.ParkClearance, 0f, "the R.A.T. keeps no room from the base");
            int levels = 0;
            int endUnder = 0;
            foreach (MapNode node in Catalog.Nodes)
            {
                LevelDefinition level = node.Level;
                if (level == null || level.PathObjects == null || System.Array.IndexOf(level.PathObjects, rat) < 0)
                {
                    continue;
                }

                levels++;
                for (int p = 0; p < level.Paths.Length; p++)
                {
                    if (level.Paths[p].Flying || level.Paths[p].Waypoints == null || level.Paths[p].Waypoints.Length < 2)
                    {
                        continue;
                    }

                    Vector3[] route = level.Road.Route(p);
                    endUnder += LevelVisualBuilder.UnderBase(level, route[route.Length - 1], 0f) ? 1 : 0;
                    Vector3[] cut = RollerRoad.StopShortOf(route, route[0], 1, point => LevelVisualBuilder.UnderBase(level, point, rat.ParkClearance), level.CellSize * Step);
                    Vector3 end = cut[cut.Length - 1];
                    Assert.IsFalse(LevelVisualBuilder.UnderBase(level, end, rat.ParkClearance), $"{level.name} road {p}: the R.A.T. parks under the base");
                    Assert.Greater(Vector3.Distance(route[0], end), level.CellSize, $"{level.name} road {p}: no road left to drive");
                }
            }

            Assert.Greater(levels, 0, "no level on the map offers the R.A.T.");
            Assert.Greater(endUnder, 0, "no road ends under the base: the cut is not needed");
        }

        // ---------------------------------------------------------------- the stranded boss

        // Catches a rule that lets a boss stand still with its walk held, or one that pulls it off a gate or out of the ground.
        [Test]
        public void ABossIsStranded_OnlyWhenHeld_OnNoStructure_AndInSight()
        {
            Assert.IsTrue(ContinentBossBrain.Stranded(true, false, false), "a held boss in sight off any structure");
            Assert.IsFalse(ContinentBossBrain.Stranded(false, false, false), "a boss walking its road");
            Assert.IsFalse(ContinentBossBrain.Stranded(true, true, false), "a boss on a gate or the base");
            Assert.IsFalse(ContinentBossBrain.Stranded(true, false, true), "a boss under the ground or a liquid");
        }
    }
}
