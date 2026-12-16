using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Cs2StarWarsCivis.Adapters;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Headless.P31
{
    /// <summary>
    /// Standalone net8.0 checks for P3.1 adapters. The pinned Wsii.Civis.Core is the
    /// only state owner: every mutation here goes through a CivisCommandEnvelope
    /// admitted by CivisWorldState.AdmitAndApply. Code uses generic labels; themed
    /// vocabulary stays in the external naming profiles selected by the manifest.
    /// </summary>
    public static class Program
    {
        private const string CoreCommit = "86d59faf42308eed4c2e2cdfd28d262f6a5fd407";
        private static int _checks;

        public static int Main()
        {
            Console.WriteLine("core-reference=" + CoreCommit);
            TestEnvelopeDefaultsAndAdmission();
            TestStableCommandIdAndRevision();
            TestNeutralByDefaultRelations();
            TestRaiderHostilityComesFromCore();
            TestMutationOnlyThroughEnvelope();
            TestNamingIsManifestSwitchOnly();
            TestFactionAdapterDeterminism();
            TestFactionAdapterProfileSwitchOnlyChangesName();
            TestFactionAdapterRaiderHostilityComesFromCore();
            TestFactionAdapterAdmissionAndPhysicalHq();
            Console.WriteLine("PASS Cs2StarWarsCivis.Headless.P31 checks=" + _checks);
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

        private static CivisCommandEnvelope Spawn(
            uint polityId, uint siteId, PolityType type, string commandId, string label)
        {
            return new CivisCommandEnvelope
            {
                CommandId = commandId,
                Type = "god.spawn_polity",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = 0,
                RequestedTick = 0,
                SourcePolityId = polityId,
                SiteId = siteId,
                TileX = 3 + (int)polityId,
                TileY = 5,
                Name = label,
                PolityType = type,
                PolityFlags = PolityFlags.AiEnabled | PolityFlags.TradeEnabled,
                PrefabId = "cs2:CityHall01"
            };
        }

        private static void TestEnvelopeDefaultsAndAdmission()
        {
            var blank = new CivisCommandEnvelope();
            Assert(blank.Schema == "civitas.p1.command", "default envelope schema is the pinned value");
            Assert(blank.Version == 1, "default envelope version is 1");
            Assert(blank.CommandId == string.Empty, "command id is not defaulted by the core");

            var world = new CivisWorldState();
            world.CurrentTick = 10;
            Assert(world.CityId == blank.CityId, "envelope city matches world city");

            var badSchema = Spawn(1, 101, PolityType.Lord, "p31-bad-schema", "Polity-One");
            badSchema.Schema = "other.command";
            var badSchemaResult = world.AdmitAndApply(badSchema);
            Assert(badSchemaResult.Status == CommandAdmissionStatus.Rejected, "wrong schema is rejected");
            Assert(badSchemaResult.Reason == "invalid-schema", "wrong schema reason is stable");

            var badVersion = Spawn(1, 101, PolityType.Lord, "p31-bad-version", "Polity-One");
            badVersion.Version = 2;
            var badVersionResult = world.AdmitAndApply(badVersion);
            Assert(badVersionResult.Status == CommandAdmissionStatus.Rejected, "wrong version is rejected");
            Assert(badVersionResult.Reason == "unsupported-version", "wrong version reason is stable");

            var noId = Spawn(1, 101, PolityType.Lord, string.Empty, "Polity-One");
            var noIdResult = world.AdmitAndApply(noId);
            Assert(noIdResult.Status == CommandAdmissionStatus.Rejected, "empty command id is rejected");
            Assert(noIdResult.Reason == "missing-id", "missing id reason is stable");

            var past = Spawn(1, 101, PolityType.Lord, "p31-past-tick", "Polity-One");
            past.RequestedTick = world.CurrentTick - 1;
            var pastResult = world.AdmitAndApply(past);
            Assert(pastResult.Status == CommandAdmissionStatus.Rejected, "past tick is rejected");
            Assert(pastResult.Reason.StartsWith("past-tick:", StringComparison.Ordinal),
                "past tick reason names the protocol check");

            var stale = Spawn(1, 101, PolityType.Lord, "p31-stale-revision", "Polity-One");
            stale.RequestedTick = world.CurrentTick;
            stale.ExpectedRevision = world.Commands.Revision + 1;
            var staleResult = world.AdmitAndApply(stale);
            Assert(staleResult.Status == CommandAdmissionStatus.Rejected, "stale revision is rejected");
            Assert(staleResult.Reason.StartsWith("stale-revision:", StringComparison.Ordinal),
                "stale revision reason names the protocol check");
            Assert(world.Commands.Revision == 0 && world.Polities.Count == 1,
                "all rejected commands leave state untouched");

            var current = Spawn(1, 101, PolityType.Lord, "p31-current-tick", "Polity-One");
            current.RequestedTick = world.CurrentTick;
            var currentResult = world.AdmitAndApply(current);
            Assert(currentResult.Status == CommandAdmissionStatus.Accepted, "tick equal to current is admitted");
            Assert(currentResult.Reason == "ok", "accepted reason is stable");

            var future = Spawn(2, 102, PolityType.LocalFaction, "p31-future-tick", "Polity-Two");
            future.RequestedTick = world.CurrentTick + 1;
            future.ExpectedRevision = world.Commands.Revision;
            Assert(world.AdmitAndApply(future).Status == CommandAdmissionStatus.Accepted,
                "tick later than current is admitted");
            Assert(world.Commands.Revision == 2, "each accepted command advances revision once");
            world.AssertAllInvariants();
        }

        private static void TestStableCommandIdAndRevision()
        {
            var world = new CivisWorldState();
            var first = Spawn(1, 101, PolityType.Lord, "p31-stable-id", "Polity-One");
            Assert(world.AdmitAndApply(first).Status == CommandAdmissionStatus.Accepted,
                "stable-id first submission is accepted");
            Assert(world.Commands.Revision == 1, "revision advanced once");

            var replay = Spawn(1, 101, PolityType.Lord, "p31-stable-id", "Polity-One");
            var replayResult = world.AdmitAndApply(replay);
            Assert(replayResult.Status == CommandAdmissionStatus.Replayed, "same command id replays");
            Assert(replayResult.Reason == "duplicate-id", "replay reason is stable");
            Assert(world.Commands.Revision == 1 && world.Polities.Count == 2,
                "replay does not advance revision or create another polity");

            var conflict = Spawn(1, 101, PolityType.Lord, "p31-stable-id", "Polity-One");
            conflict.TileX = 99;
            var conflictResult = world.AdmitAndApply(conflict);
            Assert(conflictResult.Status == CommandAdmissionStatus.Rejected, "same id with new payload is rejected");
            Assert(conflictResult.Reason.StartsWith("payload-conflict:", StringComparison.Ordinal),
                "payload conflict reason names the protocol check");

            var staleNext = Spawn(2, 102, PolityType.Lord, "p31-next-id", "Polity-Two");
            var staleNextResult = world.AdmitAndApply(staleNext);
            Assert(staleNextResult.Status == CommandAdmissionStatus.Rejected, "revision must advance with the ledger");
            Assert(staleNextResult.Reason.StartsWith("stale-revision:", StringComparison.Ordinal),
                "next command with old revision is stale");

            var next = Spawn(2, 102, PolityType.Lord, "p31-next-id", "Polity-Two");
            next.ExpectedRevision = world.Commands.Revision;
            Assert(world.AdmitAndApply(next).Status == CommandAdmissionStatus.Accepted,
                "command with current revision is accepted");
            Assert(world.Commands.Revision == 2, "revision advanced to 2");
            world.AssertAllInvariants();
        }

        private static void TestNeutralByDefaultRelations()
        {
            var world = new CivisWorldState();
            var a = Spawn(1, 101, PolityType.Lord, "p31-neutral-a", "Polity-One");
            var b = Spawn(2, 102, PolityType.LocalFaction, "p31-neutral-b", "Polity-Two");
            b.ExpectedRevision = 1;
            Assert(world.AdmitAndApply(a).Status == CommandAdmissionStatus.Accepted, "first polity spawned");
            Assert(world.AdmitAndApply(b).Status == CommandAdmissionStatus.Accepted, "second polity spawned");

            var pair = new PolityPair(1, 2);
            Assert(pair.Lo == 1 && pair.Hi == 2, "pair orders numeric ids");
            Assert(world.Relations.ContainsKey(pair), "spawn seeds the relation between both polities");
            var rel = world.GetOrCreateRelation(1, 2);
            Assert(rel.State == DiplomaticState.Cooperative, "default relation between non-raiders is cooperative");
            Assert(rel.Standing == 0, "default standing is zero");
            Assert(rel.ActiveCasusBelli == CasusBelli.None, "default relation has no casus belli");

            Assert(world.Relations.ContainsKey(new PolityPair(0, 1)), "spawn seeds relation with player polity");
            var withPlayer = world.GetOrCreateRelation(0, 1);
            Assert(withPlayer.State == DiplomaticState.Cooperative && withPlayer.Standing == 0,
                "player relation is neutral by default");

            Assert(world.Sites[101].Type == SiteType.MainHQ, "non-raider HQ is a physical main site");
            Assert(world.Sites[101].OwnerPolityId == 1 && world.Polities[1].HqSiteId == 101,
                "HQ site and polity point at the same numeric id");
            Assert(world.Sites[101].Tile.X == a.TileX && world.Sites[101].Tile.Y == a.TileY,
                "HQ carries a real tile coordinate");
            Assert(world.Sites[101].PrefabId == a.PrefabId, "HQ uses the supplied on-map prefab");
            Assert(world.Sites[102].Type == SiteType.MainHQ, "second HQ is physical too");
            Assert(world.Ledger.OwnerTotal("polity:1") == 0, "opening equity keeps the ledger zero-sum");
            world.AssertAllInvariants();
        }

        private static void TestRaiderHostilityComesFromCore()
        {
            var world = new CivisWorldState();
            var a = Spawn(1, 101, PolityType.Lord, "p31-party-a", "Polity-One");
            var r = Spawn(3, 103, PolityType.Raider, "p31-party-r", "Polity-Three");
            r.ExpectedRevision = 1;
            Assert(world.AdmitAndApply(a).Status == CommandAdmissionStatus.Accepted, "ordinary polity spawned");
            Assert(world.AdmitAndApply(r).Status == CommandAdmissionStatus.Accepted, "raider polity spawned");

            var hostile = world.GetOrCreateRelation(1, 3);
            Assert(hostile.State == DiplomaticState.ActiveConflict,
                "core seeds conflict only for a raider pair");
            Assert(hostile.Standing == -600, "core standing for a raider pair is its real default");
            Assert(hostile.ActiveCasusBelli == CasusBelli.RetaliationStrike,
                "core casus belli for a raider pair is its real default");
            Assert(world.Sites[103].Type == SiteType.RaiderCamp, "raider HQ site type comes from core");
            Assert(world.GetOrCreateRelation(0, 1).State == DiplomaticState.Cooperative,
                "non-raider pair remains neutral");
            world.AssertAllInvariants();
        }

        private static void TestMutationOnlyThroughEnvelope()
        {
            var world = new CivisWorldState();
            int polities = world.Polities.Count;
            int sites = world.Sites.Count;
            int units = world.Units.Count;
            int relations = world.Relations.Count;

            var rejected = Spawn(1, 101, PolityType.Lord, "", "Polity-One");
            Assert(world.AdmitAndApply(rejected).Status == CommandAdmissionStatus.Rejected,
                "invalid envelope is rejected before any mutation");
            Assert(world.Polities.Count == polities && world.Sites.Count == sites
                   && world.Units.Count == units && world.Relations.Count == relations
                   && world.Commands.Revision == 0,
                "rejection leaves all authoritative collections and revision unchanged");

            var cmd = Spawn(1, 101, PolityType.Lord, "p31-mutation", "Polity-One");
            Assert(world.AdmitAndApply(cmd).Status == CommandAdmissionStatus.Accepted,
                "accepted envelope is the only mutation path used");
            Assert(world.Polities.Count == polities + 1 && world.Sites.Count == sites + 1,
                "accepted spawn adds exactly one polity and one site");
            Assert(world.Units.Count == units, "spawn_polity does not create units");
            Assert(world.Relations.Count > relations, "spawn seeds relations through the core only");
            Assert(world.Polities[1].PolityId == cmd.SourcePolityId
                   && world.Sites[101].OwnerPolityId == cmd.SourcePolityId,
                "core keys state by the numeric ids carried in the envelope");
            Assert(typeof(CivisWorldState).GetField("Polities")?.FieldType
                   == typeof(SortedDictionary<uint, PolityState>),
                "polity map is keyed by opaque numeric id");
            Assert(typeof(CivisWorldState).GetField("Units")?.FieldType
                   == typeof(SortedDictionary<uint, UnitGroupState>),
                "unit map is keyed by opaque numeric id");
            world.AssertAllInvariants();
        }

        private static void TestNamingIsManifestSwitchOnly()
        {
            string root = FindRepoRoot();
            using (var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "mod", "mod.json"))))
            {
                string profile = manifest.RootElement.GetProperty("namingProfile").GetString();
                Assert(!string.IsNullOrWhiteSpace(profile), "manifest declares a naming profile");
                JsonElement declared;
                Assert(manifest.RootElement.GetProperty("namingProfiles").TryGetProperty(profile, out declared),
                    "selected naming profile is declared in the manifest");
                Assert(File.Exists(Path.Combine(root, declared.GetString())),
                    "selected naming profile is an external file, not compiled code");
            }

            using (var generic = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(root, "docs", "naming", "generic.profile.json"))))
            {
                bool independent = false;
                foreach (JsonElement rule in generic.RootElement.GetProperty("guardrails").EnumerateArray())
                {
                    string text = rule.GetString();
                    if (text != null
                        && text.IndexOf("profile-independent", StringComparison.Ordinal) >= 0
                        && text.IndexOf("command envelope", StringComparison.Ordinal) >= 0)
                    {
                        independent = true;
                    }
                }
                Assert(independent, "generic profile declares core ids and envelope independent of naming");
            }

            var world = new CivisWorldState();
            var cmd = Spawn(1, 101, PolityType.Lord, "p31-opaque-ids", "Polity-One");
            Assert(world.AdmitAndApply(cmd).Status == CommandAdmissionStatus.Accepted,
                "labelled command is admitted by numeric payload");
            Assert(world.Polities.ContainsKey(cmd.SourcePolityId) && world.Sites.ContainsKey(cmd.SiteId),
                "core addresses state by opaque ids regardless of label");
            Assert(world.Polities[1].Name == "Polity-One", "label remains a string payload value");
            world.AssertAllInvariants();
        }

        private static FactionDefinition Faction(
            uint polityId, uint siteId, FactionArchetype archetype)
        {
            return new FactionDefinition
            {
                PolityId = polityId,
                SiteId = siteId,
                Archetype = archetype,
                NameKey = "polity",
                TileX = (int)(10 + polityId),
                TileY = 20
            };
        }

        private static string Serialize(CivisCommandEnvelope envelope)
        {
            return JsonSerializer.Serialize(envelope);
        }

        private static void TestFactionAdapterDeterminism()
        {
            string root = FindRepoRoot();
            var adapter = new FactionAdapter(new NamingProfile(root, "starwars"));
            var def = Faction(7, 707, FactionArchetype.Lord);
            var first = adapter.BuildSpawnEnvelope(def, 0, 0);
            var second = adapter.BuildSpawnEnvelope(def, 0, 0);
            Assert(Serialize(first) == Serialize(second),
                "adapter envelope is deterministic for identical inputs");
            Assert(first.CommandId == FactionAdapter.BuildCommandId(def),
                "command id is derived from archetype and opaque ids");
            Assert(first.CommandId == second.CommandId,
                "command id is stable across builds");
            Assert(first.Type == "god.spawn_polity" && first.ActorKind == CommandActorKind.God,
                "adapter emits a god-sponsored spawn envelope");
            Assert(first.PolityType == PolityType.Lord
                   && first.PolityFlags == (PolityFlags.AiEnabled | PolityFlags.TradeEnabled),
                "adapter maps archetype and flags onto pinned core values");
            Assert(first.TileX == def.TileX && first.TileY == def.TileY,
                "adapter carries real on-map tile coordinates");
        }

        private static void TestFactionAdapterProfileSwitchOnlyChangesName()
        {
            string root = FindRepoRoot();
            var def = Faction(8, 808, FactionArchetype.LocalFaction);
            var starwars = new FactionAdapter(new NamingProfile(root, "starwars"))
                .BuildSpawnEnvelope(def, 0, 0);
            var generic = new FactionAdapter(new NamingProfile(root, "generic"))
                .BuildSpawnEnvelope(def, 0, 0);
            Assert(starwars.Name == "faction" && generic.Name == "polity",
                "profile switch changes only the resolved label");
            Assert(starwars.CommandId == generic.CommandId,
                "command id is profile-independent");
            Assert(starwars.Schema == generic.Schema && starwars.Version == generic.Version
                   && starwars.Type == generic.Type && starwars.CityId == generic.CityId
                   && starwars.SourcePolityId == generic.SourcePolityId
                   && starwars.SiteId == generic.SiteId && starwars.TileX == generic.TileX
                   && starwars.TileY == generic.TileY && starwars.PrefabId == generic.PrefabId
                   && starwars.PolityType == generic.PolityType
                   && starwars.PolityFlags == generic.PolityFlags,
                "no core field changes when the naming profile flips");
        }

        private static void TestFactionAdapterRaiderHostilityComesFromCore()
        {
            string root = FindRepoRoot();
            var adapter = new FactionAdapter(new NamingProfile(root, "starwars"));
            var world = new CivisWorldState();
            var lord = adapter.BuildSpawnEnvelope(Faction(1, 101, FactionArchetype.Lord), 0, 0);
            var raider = adapter.BuildSpawnEnvelope(Faction(3, 103, FactionArchetype.Raider), 1, 0);
            Assert(world.AdmitAndApply(lord).Status == CommandAdmissionStatus.Accepted,
                "adapter lord envelope admitted by core");
            Assert(world.AdmitAndApply(raider).Status == CommandAdmissionStatus.Accepted,
                "adapter raider envelope admitted by core");

            var hostile = world.GetOrCreateRelation(1, 3);
            Assert(hostile.State == DiplomaticState.ActiveConflict && hostile.Standing == -600
                   && hostile.ActiveCasusBelli == CasusBelli.RetaliationStrike,
                "core seeds raider hostility from the archetype, not the adapter");
            Assert(world.GetOrCreateRelation(0, 1).State == DiplomaticState.Cooperative,
                "non-raider adapter pair stays cooperative by core default");
            Assert(world.Sites[103].Type == SiteType.RaiderCamp,
                "core types the raider HQ from the archetype");
            world.AssertAllInvariants();
        }

        private static void TestFactionAdapterAdmissionAndPhysicalHq()
        {
            string root = FindRepoRoot();
            var adapter = new FactionAdapter(new NamingProfile(root, "starwars"));
            var def = Faction(5, 505, FactionArchetype.Lord);
            var envelope = adapter.BuildSpawnEnvelope(def, 0, 0);
            var world = new CivisWorldState();
            Assert(world.AdmitAndApply(envelope).Status == CommandAdmissionStatus.Accepted,
                "adapter envelope admitted through the core ledger");
            Assert(world.Commands.Revision == 1 && world.Polities.Count == 2,
                "accepted adapter command advances revision once and adds one polity");

            var replay = world.AdmitAndApply(adapter.BuildSpawnEnvelope(def, 1, 0));
            Assert(replay.Status == CommandAdmissionStatus.Replayed && replay.Reason == "duplicate-id",
                "stable adapter command id replays through the core ledger");
            Assert(world.Commands.Revision == 1,
                "replay does not advance the revision");

            BaseSiteState site = world.Sites[def.SiteId];
            Assert(site.Type == SiteType.MainHQ && site.OwnerPolityId == def.PolityId,
                "adapter HQ is a physical core site owned by the numeric polity");
            Assert(site.Tile.X == def.TileX && site.Tile.Y == def.TileY,
                "adapter HQ carries a real tile coordinate");
            Assert(site.PrefabId == envelope.PrefabId,
                "adapter HQ uses the supplied on-map prefab");
            world.AssertAllInvariants();
        }

        private static string FindRepoRoot()
        {
            DirectoryInfo dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, "mod", "mod.json"))
                    && Directory.Exists(Path.Combine(dir.FullName, "docs", "naming")))
                {
                    return dir.FullName;
                }
            }
            throw new DirectoryNotFoundException("repo root with mod/mod.json and docs/naming not found");
        }
    }
}
