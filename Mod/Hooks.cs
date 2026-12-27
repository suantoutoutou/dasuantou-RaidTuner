using System.Reflection;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Generators.Loot;
using SPTarkov.Server.Core.Helpers.Bot;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Bots;
using SPTarkov.Server.Core.Services.InRaid;

namespace Suantou.RaidTuner;

internal sealed record Prize(string Name, Reward Rule, MongoId Template, int Limit);
internal sealed record Runtime(Rules Plan, BotGeneratorHelper Bots, Prize[] Prizes, Action<string> Warn);

[IgnoreAutoPatch]
public sealed class WavesPatch() : AbstractPatch("com.suantou.raidtuner.waves")
{
    protected override MethodBase? GetTargetMethod() =>
        typeof(LocationLifecycleService).GetMethod("GenerateLocationAndLoot", [typeof(MongoId),typeof(string),typeof(bool)]);

    // Run after SPT's wave selection, including rolled groups. Never append or force a wave.
    [PatchPostfix]
    public static void Update(string name, LocationBase __result) =>
        Server.Active?.Plan.UpdateWaves(name,__result?.BossLocationSpawn);
}

[IgnoreAutoPatch]
public sealed class RewardsPatch() : AbstractPatch("com.suantou.raidtuner.rewards")
{
    protected override MethodBase? GetTargetMethod() =>
        typeof(BotLootGenerator).GetMethod("GenerateLoot", [typeof(MongoId), typeof(MongoId), typeof(BotType),
            typeof(BotGenerationDetails), typeof(BotBaseInventory)]);

    [PatchPrefix]
    public static void Insert(MongoId botId, BotGenerationDetails botGenerationDetails, BotBaseInventory botInventory)
    {
        var rt = Server.Active;
        var bot = botGenerationDetails;
        if (rt is null || bot is null || botInventory is null ||
            !Rules.Eligible(bot.RoleLowercase,bot.IsPmc,bot.IsPlayerScav)) return;
        foreach (var prize in rt.Prizes)
        {
            try
            {
                int count=Rules.Roll(prize.Rule,Random.Shared);
                if (count==0) continue;
                int placed=Rules.Place(count,prize.Limit,amount=>
                {
                    foreach (var slot in new[]{EquipmentSlots.Backpack, EquipmentSlots.TacticalVest, EquipmentSlots.Pockets})
                    {
                        var id=new MongoId();
                        var item=new Item { Id=id, Template=prize.Template,
                            Upd=new Upd {StackObjectsCount=amount,SpawnedInSession=true} };
                        if (rt.Bots.AddItemWithChildrenToEquipmentSlot(botId,[slot],id,prize.Template,[item],botInventory)
                            ==ItemAddedResult.SUCCESS) return true;
                    }
                    return false;
                });
                if (placed<count) rt.Warn($"{bot.RoleLowercase} {prize.Name} placed {placed}/{count}. No more space.");
            }
            catch (Exception e) { rt.Warn($"Skipped {prize.Name} for {bot.RoleLowercase}. {e.Message}"); }
        }
    }
}
