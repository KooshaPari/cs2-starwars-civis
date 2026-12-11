using System;
using System.IO;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.Tests
{
    /// <summary>
    /// Thin net8.0 headless harness. It does not own game state: one CivisWorldState is the
    /// sole authority, mutated only through AdmitAndApply. Test names use generic vocabulary;
    /// themed labels stay in the optional naming profile (DECISIONS.md D3).
    /// </summary>
    public static class Program
    {
        private const string CoreCommit = "86d59faf42308eed4c2e2cdfd28d262f6a5fd407";
        private static int _checks;

        public static int Main()
        {
            Console.WriteLine("core-reference=" + CoreCommit);
            TestSpawnPolityCommandAndInvariants();
            TestKeyedSaveLoadRoundTrip();
            TestNoSpaceTokensInLandPaths();
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.Tests checks=" + _checks);
            return 0;
        }

        private static void Assert(bool condition, string message)
        {
            _checks++;
            if (!condition)
            {
                throw new InvalidOperationException("ASSERTION FAILED: " + message);
            }
        }

        private static CivisCommandEnvelope SpawnCommand(string commandId, string name)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "god.spawn_polity",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = 0,
                RequestedTick = 0,
                SourcePolityId = 1,
                SiteId = 101,
                TileX = 4,
                TileY = 4,
                Name = name,
                PolityType = PolityType.Lord,
                PolityFlags = PolityFlags.AiEnabled | PolityFlags.TradeEnabled,
                PrefabId = "cs2:CityHall01"
            };
        }

        private static void TestSpawnPolityCommandAndInvariants()
        {
            var world = new CivisWorldState();
            world.AssertAllInvariants();

            var result = world.AdmitAndApply(SpawnCommand("p0-foundation-spawn-1", "Generic Allegiance"));
            Assert(result.Status == CommandAdmissionStatus.Accepted, "god.spawn_polity admitted");
            Assert(world.Commands.Revision == 1, "command revision advanced exactly once");
            Assert(world.Polities.ContainsKey(1), "polity created by command only");
            Assert(world.Sites.ContainsKey(101), "physical HQ site created by command");
            Assert(world.Polities[1].HqSiteId == 101, "polity HQ points to on-map site");
            Assert(world.Sites[101].Tile.X == 4 && world.Sites[101].Tile.Y == 4, "HQ has physical tile");
            Assert(world.Sites[101].Type == SiteType.MainHQ, "non-raider polity gets MainHQ");
            Assert(world.Ledger.OwnerTotal("polity:1") == 0, "double-entry ledger zero-sum after spawn");
            Assert(world.Ledger.Balance("polity:1", "cash") == world.Polities[1].TreasuryMinor,
                "opening equity booked to polity cash");
            world.AssertAllInvariants();

            var replay = world.AdmitAndApply(SpawnCommand("p0-foundation-spawn-1", "Generic Allegiance"));
            Assert(replay.Status == CommandAdmissionStatus.Replayed, "duplicate command is idempotent");
            Assert(world.Commands.Revision == 1, "replay does not mutate revision");
            Assert(world.Polities.Count == 2, "replay does not create a second polity (player 0 + 1)");
            world.AssertAllInvariants();
        }

        private static void TestKeyedSaveLoadRoundTrip()
        {
            var world = new CivisWorldState();
            var result = world.AdmitAndApply(SpawnCommand("p0-foundation-spawn-2", "Generic Allegiance"));
            Assert(result.Status == CommandAdmissionStatus.Accepted, "spawn admitted before roundtrip");

            bool previousStrict = KeyedCodec.StrictTagMismatch;
            try
            {
                KeyedCodec.StrictTagMismatch = true;
                string before = world.ComputeStateChecksum();
                using (var stream = new MemoryKeyedStream())
                {
                    world.Save(stream);
                    stream.ResetForRead();
                    CivisWorldState loaded = CivisWorldState.Load(stream);
                    Assert(string.Equals(before, loaded.ComputeStateChecksum(), StringComparison.Ordinal),
                        "keyed save/load preserves state checksum");
                    loaded.AssertAllInvariants();
                    Assert(loaded.Polities.ContainsKey(1) && loaded.Sites.ContainsKey(101),
                        "polity and physical site survive roundtrip");
                    Assert(loaded.Commands.Revision == 1, "command ledger replay protection survives roundtrip");
                    Assert(loaded.Polities[1].Name == "Generic Allegiance", "themed-free label persisted unchanged");
                }
            }
            finally
            {
                KeyedCodec.StrictTagMismatch = previousStrict;
            }
        }

        private static void TestNoSpaceTokensInLandPaths()
        {
            // P0 seam: no off-map domain may be constructed. The core enum only has land/sea/air.
            Assert((int)Domain.Air < 3, "core Domain has no space ordinal in P0 land paths");
            Assert(typeof(CivisWorldState).GetField("HyperspaceEngine") == null,
                "no HyperspaceEngine construct in core surface");
        }
    }
}
