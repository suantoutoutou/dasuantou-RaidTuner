using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Bot;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Suantou.RaidTuner;

[Injectable(TypePriority = OnLoadOrder.PostLoad + 3)]
public sealed class Server(ISptLogger<Server> log, LocationTable table, LocationConfig locationConfig,
    BotGeneratorHelper bots, ItemHelper items) : IOnLoad
{
    internal static volatile Runtime? Active;
    private const string Tag = "[Suantou.RaidTuner] ";
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (Active != null) return Task.CompletedTask;
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a=>string.Equals(a.GetName().Name,
                "Suantou.SpecialServer",StringComparison.OrdinalIgnoreCase)))
            {
                Warn("Skipped. SpecialServer is loaded. Use only one raid rules mod.");
                return Task.CompletedTask;
            }
            var root=Path.GetDirectoryName(typeof(Server).Assembly.Location)
                ?? throw new InvalidDataException("Mod folder unavailable.");
            var cfg=Rules.Load<Settings>(Path.Combine(root,"config.json"));
            if (!cfg.Enabled) { log.Info(Tag+"Disabled."); return Task.CompletedTask; }
            var rules=new Rules(cfg,table.GetDictionary().Values.Select(l=>l?.Base).OfType<SPTarkov.Server.Core.Models.Eft.Common.LocationBase>(),
                locationConfig, cfg.EnableBossSpawnOverrides
                    ? Rules.Load<Dictionary<string,Dictionary<string,double?>>>(Path.Combine(root,"boss-spawns.json")) : []);
            var prizes=new List<Prize>();
            foreach (var (key,rule) in rules.Rewards)
            {
                var id=new MongoId(Rules.Items[key]);
                var (found,item)=items.GetItem(id);
                if (!found || item?.Properties is not {StackMaxSize: > 0} props)
                    throw new InvalidDataException("Missing item or stack size for "+key);
                prizes.Add(new Prize(key,rule,id,props.StackMaxSize));
            }

            // Hooks read Active only after both targets and every configuration value passed validation.
            if (rules.OverrideCount>0)
            {
                var patch=new WavesPatch();
                patch.Enable();
                if (!patch.IsActive) throw new InvalidOperationException("Cannot activate wave overrides.");
            }
            if (prizes.Count>0)
            {
                var patch=new RewardsPatch();
                patch.Enable();
                if (!patch.IsActive) throw new InvalidOperationException("Cannot activate boss loot.");
            }
            rules.Apply();
            Active=new Runtime(rules,bots,prizes.ToArray(),Warn);
            log.Success(Tag+$"Active. Maps={rules.MapCount}, boss rules={rules.OverrideCount}, rewards={prizes.Count}.");
            log.Info(Tag+$"Defaults: minutes={cfg.RaidTimeMinutes?.ToString() ?? "native"}, loose={cfg.LooseLootFactor}, static={cfg.StaticLootFactor}, map overrides={cfg.MapOverrides.Count}, BotStop={Rules.BotStopSeconds}s.");
            foreach (var p in prizes)
                log.Info(Tag+$"{p.Name} {p.Rule.Chance}% x{p.Rule.MinCount}..{p.Rule.MaxCount} (stack {p.Limit})");
        }
        catch (Exception e) { Warn("Not activated. "+e.Message); }
        return Task.CompletedTask;
    }
    private void Warn(string text) => log.Warning(Tag+text);
}
