using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Json;
using Suantou.RaidTuner;
using Spawns=System.Collections.Generic.Dictionary<string,System.Collections.Generic.Dictionary<string,double?>>;

// Guard against accidentally requiring only the original patch release.
var releaseMetadata = new Suantou.RaidTuner.Metadata();
foreach (var target in new[] { "5.0.0", "5.0.1" })
    if (!releaseMetadata.SptVersion.IsSatisfied(new SemanticVersioning.Version(target), true))
        throw new InvalidDataException($"Expected SPT {target} to be supported");
foreach (var target in new[] { "4.1.7", "5.1.0" })
    if (releaseMetadata.SptVersion.IsSatisfied(new SemanticVersioning.Version(target), true))
        throw new InvalidDataException($"Unexpected SPT {target} compatibility");


static void Check(bool ok,string label)
{
    if (!ok) throw new InvalidDataException(label);
}
static void Reject(Action action)
{
    try { action(); } catch (InvalidDataException) { return; }
    throw new Exception("Accepted an invalid rule");
}
try
{
    Run(args);
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine("RaidTuner test failed. " + error.Message);
    return 1;
}
static void Run(string[] args)
{
    if (args.Length!=2) throw new ArgumentException("Pass SPT_Data and Defaults paths.");
    var json=new JsonUtil([new SptJsonConverterRegistrator()]);
    var cfg=Rules.Load<Settings>(Path.Combine(args[1],"config.json"));
    var waves=Rules.Load<Spawns>(Path.Combine(args[1],"boss-spawns.json"));
    // Only per-map files contain LocationBase. The parent base.json is an index.
    var paths=Directory.GetDirectories(Path.Combine(args[0],"database","locations"))
        .Select(dir=>Path.Combine(dir,"base.json")).Where(File.Exists);
    var maps=paths.Select(p=>json.DeserializeFromFile<LocationBase>(p)!).ToArray();
    var config=json.DeserializeFromFile<LocationConfig>(Path.Combine(args[0],"configs","location.json"))!;
    var before=maps.ToDictionary(m=>m.Id,m=>(m.EscapeTimeLimit,m.BotStop,m.MaxPlayers));
    var baseline=(config.LooseLootMultiplier["bigmap"], config.StaticLootMultiplier["bigmap"]);
    var rules=new Rules(cfg,maps,config,waves);
    Check(rules.MapCount==21 && rules.OverrideCount==40 && rules.Rewards.Count==3, "Preset shape");
    Check(waves.Values.SelectMany(x=>x.Values).All(v=>v==100),"Preset chance");
    Reject(()=>new Rules(cfg with {LooseLootFactor=5.1},maps,config,waves));
    Reject(()=>new Rules(cfg with {RaidTimeMinutes=0},maps,config,waves));
    Reject(()=>new Rules(cfg with {MapOverrides=new(){["typo"]=new(42)}},maps,config,waves));
    Reject(()=>new Rules(cfg with {BossLoot=cfg.BossLoot with {TarCoin=new(true,100,3,1)}},maps,config,waves));
    Reject(()=>new Rules(cfg,maps,config,new() {["bigmap"]=new(){["bossBully"]=101}}));
    Reject(()=>new Rules(cfg,maps,config,new() {["bigmap"]=new(){["assault"]=50}}));
    var off=new Rules(cfg with { Enabled=false },maps,config,waves);
    off.Apply();
    Check(off.Rewards.Count==0 && off.OverrideCount==0 && maps.All(m=>m.EscapeTimeLimit==before[m.Id].EscapeTimeLimit && m.BotStop==before[m.Id].BotStop),"Changes before validation");
    rules.Apply();
    Check(baseline==(config.LooseLootMultiplier["bigmap"],config.StaticLootMultiplier["bigmap"]),"Default loot changed");
    foreach(var m in maps)
    {
        var old=before[m.Id];
        Check(m.MaxPlayers==old.MaxPlayers,"Player limit changed");
        Check(m.BotStop==(Rules.Playable(m) ? 5400 : old.BotStop),"Unexpected BotStop for "+m.Id);
        if (Rules.Playable(m))
            Check(m.EscapeTimeLimit==180 && m.EscapeTimeLimitCoop==180 && m.EscapeTimeLimitPVE==180 && m.AveragePlayTime==180,m.Id);
        else Check(m.EscapeTimeLimit==old.EscapeTimeLimit,"Non-raid changed");
    }
    // Start with a different value, so a previous Apply cannot hide a missing assignment.
    foreach (var m in maps.Where(Rules.Playable)) m.BotStop=1234;
    var variant=cfg with { RaidTimeMinutes=null, LooseLootFactor=2, StaticLootFactor=.5,
        MapOverrides=new(){["BigMap"]=new(77,1.5,3)}, BossLoot=cfg.BossLoot with {Enabled=false} };
    var modified=new Rules(variant,maps,config,new() {["bigmap"]=new(){["bossBully"]=0,["bossKnight"]=null,["bossPartisan"]=32.5}});
    var woods=config.LooseLootMultiplier["woods"];
    var hidden=config.StaticLootMultiplier["town"];
    modified.Apply(); modified.Apply();
    Check(maps.All(m=>m.BotStop==(Rules.Playable(m) ? 5400 : before[m.Id].BotStop)),
        "BotStop must stay fixed for short raids and null timers");
    var longRaid=cfg with {RaidTimeMinutes=240,EnableBossSpawnOverrides=false};
    var separate=paths.Select(p=>json.DeserializeFromFile<LocationBase>(p)!).ToArray();
    new Rules(longRaid,separate,config,new()).Apply();
    Check(separate.Where(Rules.Playable).All(m=>m.BotStop==5400 && m.EscapeTimeLimit==240),
        "BotStop changed with long timer or disabled boss overrides");
    Check(maps.Single(m=>m.Id=="bigmap").EscapeTimeLimitPVE==77 && maps.Single(m=>m.Id=="Woods").EscapeTimeLimit==180 &&
        config.LooseLootMultiplier["bigmap"]==baseline.Item1*1.5 && config.StaticLootMultiplier["bigmap"]==baseline.Item2*3 &&
        config.LooseLootMultiplier["woods"]==woods*2 && config.StaticLootMultiplier["town"]==hidden &&
        modified.Rewards.Count==0,"Map overrides or multiplier applied twice");
    var all=maps.Single(m=>m.Id=="bigmap").BossLocationSpawn!.ToList();
    var original=all.Select(w=>w.BossChance).ToArray();
    modified.UpdateWaves("BIGMAP",all);
    for(int i=0;i<all.Count;i++)
        Check(all[i].BossChance==(all[i].BossName switch { "bossBully"=>0, "bossPartisan"=>32.5, _=>original[i]}),"Wave filtering");
    int hits=0;
    void TestWaves(string id, IEnumerable<BossLocationSpawn>? list)
    {
        if (list==null) return;
        var rows=list.ToList();
        var old=rows.Select(w=>(w.BossChance,w.BossName,w.Time,w.TriggerId,w.BossZone)).ToArray();
        rules.UpdateWaves(id,rows);
        for (int i=0;i<rows.Count;i++)
        {
            var w=rows[i];
            var o=old[i];
            Check((w.BossName,w.Time,w.TriggerId,w.BossZone)==(o.BossName,o.Time,o.TriggerId,o.BossZone),"Wave identity changed");
            bool match=waves[id.ToLowerInvariant()].ContainsKey(w.BossName!);
            if (match) hits++;
            Check(w.BossChance==(match ? 100 : o.BossChance),"Incorrect chance");
        }
    }
    foreach (var m in maps.Where(Rules.Playable)) TestWaves(m.Id,m.BossLocationSpawn);
    foreach (var (id,groups) in config.RolledBossWaves) foreach (var group in groups) TestWaves(id,group);
    Check(hits>=40,"Incomplete wave coverage");
    Check(Rules.Eligible("bossBully",false,false) && Rules.Eligible("SECTANTPRIEST",false,false) &&
        !new[]{"assault","followerBully","pmcBEAR","sectantWarrior","marksman"}.Any(r=>Rules.Eligible(r,false,false))
        && !Rules.Eligible("bossBully",true,false) && !Rules.Eligible("bossBully",false,true),"Role filter");
    var rng=new Random(12);
    int medals=0;
    for(int i=0;i<10000;i++)
    {
        Check(Rules.Roll(cfg.BossLoot.TarCoin,rng)==100 && Rules.Roll(cfg.BossLoot.GPCoin,rng) is >=10 and <=30,"Coin count");
        medals+=Rules.Roll(cfg.BossLoot.LegaMedal,rng);
    }
    Check(medals is >4700 and <5300 && Rules.Roll(new(true,0,1,10),rng)==0,"Drop chance");
    var stacks=new List<int>();
    Check(Rules.Place(205,100,n=>{stacks.Add(n);return true;})==205 && stacks.SequenceEqual([100,100,5]),"Split stacks");
    Check(Rules.Place(100,100,n=>false)==0,"Full inventory");
    Check(!typeof(Metadata).Assembly.GetReferencedAssemblies().Any(x=>x.Name!.Contains("Fika")||x.Name.Contains("SpecialServer")),"Dependency");
    Console.WriteLine($"PASS: {maps.Length} locations screened, {rules.MapCount} raids (BotStop=5400s), {rules.OverrideCount} role rules, {hits} matching waves. Medals {medals}/10000. Validation, scope, slots and factors passed.");
}
