using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Wsii.Civis.Core;

namespace Cs2StarWarsCivis.Adapters
{
    /// <summary>
    /// Presentation-only faction archetypes. The numeric values are the pinned core's
    /// PolityType ordinals; no fourth domain or off-map theater is introduced.
    /// </summary>
    public enum FactionArchetype : byte
    {
        Lord = PolityType.Lord,
        LocalFaction = PolityType.LocalFaction,
        Raider = PolityType.Raider
    }

    /// <summary>
    /// Opaque numeric identity for a faction site. Every field is a value carried in a
    /// core command envelope; themed words live only in the naming profile.
    /// </summary>
    public sealed class FactionDefinition
    {
        public uint PolityId;
        public uint SiteId;
        public FactionArchetype Archetype;
        public string NameKey;
        public int TileX;
        public int TileY;
    }

    /// <summary>
    /// Reads mod/mod.json:namingProfile and the corresponding docs/naming profile.
    /// Flipping the profile changes labels only. It never touches a core enum, field,
    /// handler, save key or engine rule (ADR 0002, D3=B).
    /// </summary>
    public sealed class NamingProfile
    {
        private readonly Dictionary<string, string> _labels;

        public string ProfileName { get; }

        public NamingProfile(string repoRoot)
            : this(repoRoot, null)
        {
        }

        /// <summary>
        /// Test-facing overload selects a declared profile by name. Production uses the
        /// manifest-selected constructor; both read the same docs/naming profile files.
        /// </summary>
        public NamingProfile(string repoRoot, string profileOverride)
        {
            if (string.IsNullOrWhiteSpace(repoRoot) || !Directory.Exists(repoRoot))
            {
                throw new DirectoryNotFoundException("repo root not found: " + repoRoot);
            }

            string manifestPath = Path.Combine(repoRoot, "mod", "mod.json");
            using (JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)))
            {
                JsonElement root = manifest.RootElement;
                ProfileName = profileOverride ?? root.GetProperty("namingProfile").GetString();
                string relative = root.GetProperty("namingProfiles")
                    .GetProperty(ProfileName).GetString();
                string profilePath = Path.Combine(repoRoot, relative.Replace('/', Path.DirectorySeparatorChar));

                _labels = new Dictionary<string, string>(StringComparer.Ordinal);
                using (JsonDocument profile = JsonDocument.Parse(File.ReadAllText(profilePath)))
                {
                    foreach (JsonProperty label in profile.RootElement.GetProperty("labels").EnumerateObject())
                    {
                        _labels[label.Name] = label.Value.GetString();
                    }
                }
            }
        }

        /// <summary>
        /// Returns the profile's label for a key, or the key itself when the profile
        /// does not override it. The key is presentation-only payload.
        /// </summary>
        public string ResolveLabel(string nameKey)
        {
            if (string.IsNullOrEmpty(nameKey))
            {
                return nameKey;
            }
            string label;
            return _labels.TryGetValue(nameKey, out label) ? label : nameKey;
        }

        /// <summary>
        /// Locates the repo root by the same anchors used by the standalone test harness.
        /// </summary>
        public static string FindRepoRoot()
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

    /// <summary>
    /// Thin adapter: turns a FactionDefinition into a god.spawn_polity envelope that is
    /// admitted by the pinned core. All state mutation, relation defaults and HQ site
    /// typing remain inside Wsii.Civis.Core.AdmitAndApply.
    /// </summary>
    public sealed class FactionAdapter
    {
        private readonly NamingProfile _profile;

        public FactionAdapter(NamingProfile profile)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        /// <summary>
        /// Stable, profile-independent command id derived from archetype and opaque ids.
        /// Replaying the same envelope is deduplicated by the core ledger.
        /// </summary>
        public static string BuildCommandId(FactionDefinition def)
        {
            return string.Concat(
                "p31.faction.",
                ((byte)def.Archetype).ToString(System.Globalization.CultureInfo.InvariantCulture),
                ".",
                def.PolityId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ".",
                def.SiteId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public CivisCommandEnvelope BuildSpawnEnvelope(
            FactionDefinition def, long expectedRevision, long requestedTick)
        {
            if (def == null)
            {
                throw new ArgumentNullException(nameof(def));
            }

            return new CivisCommandEnvelope
            {
                CommandId = BuildCommandId(def),
                Type = "god.spawn_polity",
                ActorKind = CommandActorKind.God,
                ExpectedRevision = expectedRevision,
                RequestedTick = requestedTick,
                SourcePolityId = def.PolityId,
                SiteId = def.SiteId,
                TileX = def.TileX,
                TileY = def.TileY,
                Name = _profile.ResolveLabel(def.NameKey),
                PolityType = (PolityType)def.Archetype,
                PolityFlags = PolityFlags.AiEnabled | PolityFlags.TradeEnabled,
                PrefabId = "cs2:CityHall01"
            };
        }
    }
}
