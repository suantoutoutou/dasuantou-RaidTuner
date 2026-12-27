using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Spt.Config;

namespace Suantou.RaidTuner;

internal record MapRule(int? RaidTimeMinutes = null, double? LooseLootFactor = null, double? StaticLootFactor = null);
internal record Reward(bool Enabled, double Chance, int MinCount, int MaxCount);
internal record Drops(bool Enabled, Reward TarCoin, Reward GPCoin, Reward LegaMedal);
internal record Settings(bool Enabled, int? RaidTimeMinutes, double LooseLootFactor, double StaticLootFactor,
    Dictionary<string, MapRule> MapOverrides, bool EnableBossSpawnOverrides, Drops BossLoot);

internal sealed class Rules
{
    // SPT uses seconds for BotStop. This cutoff is independent of the raid timer.
    internal const int BotStopSeconds = 5400;
    internal static readonly Dictionary<string, string> Items = new()
    {
        ["LegaMedal"] = "6656560053eaaa7a23349c86",
        ["GPCoin"] = "5d235b4d86f7742e017bc88a",
        ["TarCoin"] = "69dd0de23dfe95d9e70b5ebb"
    };
    private static readonly HashSet<string> Bosses = new(StringComparer.OrdinalIgnoreCase)
    {
        "bossBoar","bossBully","bossBullyBlackDiv","bossGluhar","bossKilla","bossKillaAgro","bossKnight",
        "bossKojaniy","bossKolontay","bossPartisan","bossSanitar","bossScourgeEventLab","bossTagilla",
        "bossTagillaAgro","bossWedge","bossWedgeLab","bossZryachiy","sectantPriest","ravangeZryachiyEvent","infectedTagilla"
    };
    private static readonly JsonSerializerOptions Options = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, AllowDuplicateProperties = false,
        RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true
    };
    internal static T Load<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? throw new InvalidDataException("Empty " + Path.GetFileName(path));

    internal static bool Eligible(string? role, bool pmc, bool playerScav) =>
        !pmc && !playerScav && role is not null && Bosses.Contains(role);
    internal static bool Playable(LocationBase b) => b.EscapeTimeLimit > 0 &&
        Key(b.Id) is not ("" or "hideout" or "develop" or "privatearea" or "suburbs" or "town");
    internal static string Key(string? name) => (name ?? "").Replace("_","").ToLowerInvariant();
    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }
    private static bool Chance(double x) => x is >= 0 and <= 100;
    private static void ValidateMap(string id, MapRule map)
    {
        Require(map.RaidTimeMinutes is null or (>= 1 and <= 1440), id+" minutes must be 1..1440 or null");
        Require(map.LooseLootFactor is null or (>= 0 and <= 5), id+" loose factor must be 0..5");
        Require(map.StaticLootFactor is null or (>= 0 and <= 5), id+" static factor must be 0..5");
    }

    internal readonly List<(string Name, Reward Rule)> Rewards = [];
    internal readonly Dictionary<string,Dictionary<string,double>> Spawns = new();
    private readonly List<Action> edits = [];
    private bool applied;
    internal int MapCount { get; private set; }
    internal int OverrideCount => Spawns.Values.Sum(d=>d.Count);
    internal Rules(Settings cfg, IEnumerable<LocationBase> maps, LocationConfig config,
        Dictionary<string,Dictionary<string,double?>> chances)
    {
        if (!cfg.Enabled) return;
        var all = maps.Where(Playable).ToDictionary(m=>Key(m.Id));
        Require(all.Count>0, "No compatible locations");
        var defaults = new MapRule(cfg.RaidTimeMinutes,cfg.LooseLootFactor,cfg.StaticLootFactor);
        ValidateMap("Default", defaults);
        var overrides = new Dictionary<string,MapRule>();
        foreach (var (id,m) in cfg.MapOverrides)
        {
            if (m is null || !all.ContainsKey(Key(id)) || !overrides.TryAdd(Key(id),m))
                throw new InvalidDataException("Unknown, duplicate or null map override "+id);
            ValidateMap(id,m);
        }
        var lootKeys = config.LooseLootMultiplier.Keys.ToDictionary(Key);
        var staticKeys = config.StaticLootMultiplier.Keys.ToDictionary(Key);
        foreach (var (key,map) in all)
        {
            var local = overrides.GetValueOrDefault(key);
            edits.Add(()=>map.BotStop=BotStopSeconds);
            if ((local?.RaidTimeMinutes ?? cfg.RaidTimeMinutes) is int minutes)
                edits.Add(()=>{map.EscapeTimeLimit=minutes; map.EscapeTimeLimitCoop=minutes;
                    map.EscapeTimeLimitPVE=minutes; map.AveragePlayTime=minutes;});
            Scale(config.LooseLootMultiplier,lootKeys,local?.LooseLootFactor ?? cfg.LooseLootFactor);
            Scale(config.StaticLootMultiplier,staticKeys,local?.StaticLootFactor ?? cfg.StaticLootFactor);
            MapCount++;
            void Scale(Dictionary<string,double> values, Dictionary<string,string> keys, double factor)
            {
                if (factor==1) return;
                if (!keys.TryGetValue(key,out var id)) throw new InvalidDataException("Missing loot multiplier for "+key);
                var value=values[id]*factor;
                Require(double.IsFinite(value) && value>=0, "Invalid loot multiplier for "+key);
                edits.Add(()=>values[id]=value);
            }
        }

        var loot=cfg.BossLoot;
        foreach (var (name,rule) in new[]{("LegaMedal",loot.LegaMedal),("GPCoin",loot.GPCoin),("TarCoin",loot.TarCoin)})
        {
            Require(Chance(rule.Chance) && rule.MinCount>=1 && rule.MaxCount>=rule.MinCount && rule.MaxCount<=10000,
                "Invalid BossLoot."+name+" (chance 0..100, counts 1..10000, min <= max)");
            if (loot.Enabled && rule.Enabled && rule.Chance>0) Rewards.Add((name,rule));
        }
        if (!cfg.EnableBossSpawnOverrides) return;
        var seen = new HashSet<string>();
        foreach (var (name,roles) in chances)
        {
            var id=Key(name);
            if (!seen.Add(id) || !all.TryGetValue(id,out var map) || roles is null)
                throw new InvalidDataException("Unknown, duplicate or empty boss map "+name);
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Collect(IEnumerable<BossLocationSpawn>? rows)
            {
                if (rows is null) return;
                foreach (var row in rows) if (row?.BossName is string role && Bosses.Contains(role)) known.Add(role);
            }
            Collect(map.BossLocationSpawn);
            foreach (var (alias,groups) in config.RolledBossWaves)
                if (Key(alias)==id) foreach (var group in groups) Collect(group);
            var chosen = new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
            foreach (var (role,value) in roles)
            {
                Require(known.Remove(role), "Unknown, unsupported or duplicate boss "+name+"/"+role);
                if (value is null) continue;
                Require(Chance(value.Value), "Chance outside 0..100 for "+name+"/"+role);
                chosen.Add(role,value.Value);
            }
            if (chosen.Count>0) Spawns.Add(id,chosen);
        }
    }
    internal void Apply()
    {
        if (applied) return;
        foreach (var edit in edits) edit();
        applied=true;
    }
    internal void UpdateWaves(string? map, IEnumerable<BossLocationSpawn>? waves)
    {
        if (waves is null || !Spawns.TryGetValue(Key(map),out var overrides)) return;
        foreach (var wave in waves)
            if (wave?.BossName is string role && overrides.TryGetValue(role,out var chance))
                wave.BossChance=chance;
    }
    internal static int Roll(Reward rule, Random rng) =>
        !rule.Enabled || rng.NextDouble()*100>=rule.Chance ? 0 : rng.Next(rule.MinCount,rule.MaxCount+1);
    internal static int Place(int total, int limit, Func<int,bool> tryAdd)
    {
        if (limit < 1) throw new ArgumentOutOfRangeException(nameof(limit));
        var done=0;
        while (done<total)
        {
            int amount=Math.Min(total-done,limit);
            if (!tryAdd(amount)) break;
            done+=amount;
        }
        return done;
    }
}
