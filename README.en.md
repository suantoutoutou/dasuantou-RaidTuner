# Raid Tuner 1.0.1 · SPT 5.0.x

**1.0.1** supports SPT 5.0.0 and 5.0.1. This patch changes the version check only. Stop the server and replace the old DLL. Keep any existing custom settings. Gameplay and defaults are unchanged.

**[Download v1.0.1](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1.zip)** · [Release notes](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/tag/v1.0.1) · [SHA-256](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/SHA256.txt)

[中文说明](README.md) · [Matching source ZIP](https://github.com/suantoutoutou/dasuantou-RaidTuner/releases/download/v1.0.1/dasuantou-RaidTuner-1.0.1-Source.zip) · [Build instructions](BUILD.md) · [License](LICENSE.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)

Set the clock and loot density for each raid map. Adjust the chance of existing boss waves and give eligible bosses additional loot. Install on the SPT server only. No Fika, client or headless installation is required for this mod.

## Preset

| Setting | Default |
| --- | --- |
| Regular, co-op and PvE timers, including map display | 180 minutes across 21 location entries including variants |
| Bot spawn cutoff (`BotStop`) | Fixed at 5400 seconds (90 minutes) on every raid map, independent of the raid timer |
| Loose loot and static container factors | 1× each, leaving existing values intact |
| Boss waves | 40 configured map and role pairs at 100% |
| Extra TarCoin | 100% roll for 100 |
| Extra GP coins | 100% roll for 10–30 inclusive |
| Extra Lega Medal | Independent 50% roll for 1 |

The preset only changes matching waves selected for a raid. Conditions such as events, triggers, time, wave selection and boss settings still apply. A 100% chance does not guarantee an encounter. Bonus items are attempted on newly generated supported bosses only, including the cultist priest. Followers, ordinary Scavs, player Scavs and PMCs receive no bonuses. Stacks must fit in a backpack, tactical vest or pockets. Unplaced items are skipped and existing native loot may add to the totals.

## Installation

1. Stop the game and server. Back up SPT_Runtime/user/profiles and any current settings outside the installation. Use a clean test profile first.
2. Extract dasuantou-RaidTuner-1.0.1.zip at the game root containing SPT_Runtime. Confirm that SPT_Runtime/user/mods/Suantou.RaidTuner/ contains Suantou.RaidTuner.dll, config.json and boss-spawns.json.
3. Start the server. With the shipped preset look for `[Suantou.RaidTuner] Active. Maps=21, boss rules=40, rewards=3.` Counts can differ for custom rules.
4. To uninstall, stop the server and move the mod directory out of user/mods. Restart. Items already extracted and saved stay in the profile.

If you use Fika, only the SPT host installs this mod. Raid Tuner skips activation when Suantou.SpecialServer is loaded, even when its configuration is disabled. Test in a separate installation. Avoid other mods that rewrite the same timers, loot, waves or bot inventories. The mod leaves insurance, exits, group size, starting profiles and quests unchanged.

Raid Tuner sets `BotStop=5400` even with a custom or null raid timer. A 30-minute raid ends before the cutoff. In a three-hour raid the cutoff is at 90 minutes. This setting does not guarantee continuous spawns, remove existing bots or force boss waves. It is built into the mod and needs no JSON field.

## Host settings

Stop the server and back up both JSON files before editing. Keep the field names and case, save in UTF-8 and restart. Check the log for “Not activated” if a setting is invalid.

In config.json, Enabled toggles the mod. Set RaidTimeMinutes to 1–1440 or use null globally to keep stock timers. LooseLootFactor and StaticLootFactor each accept 0–5 and scale the existing multipliers. A factor of 2 does not guarantee twice the items in each container or change the weight of a specific item.

MapOverrides replaces individual global settings for a map. Missing or null fields inherit the global value. Replace the empty object with this example for 90 minutes and 1.5× loose loot on Customs, plus 30 minutes and 2× container loot on daytime Factory.

~~~json
{
  "bigmap": { "RaidTimeMinutes": 90, "LooseLootFactor": 1.5 },
  "factory4_day": { "RaidTimeMinutes": 30, "StaticLootFactor": 2 }
}
~~~

BossLoot.Enabled toggles all bonus items. TarCoin, GPCoin and LegaMedal each accept Enabled, Chance (0–100) and integer MinCount and MaxCount (1–10000, minimum no greater than maximum). Use sensible amounts for the available inventory space.

EnableBossSpawnOverrides toggles boss-spawns.json. That file lists the supported map keys and roles. For example, set bigmap → bossBully to 35 for a 35% chance on matching Customs waves. Use 0 for zero chance or null for the original value. Leave empty maps empty. To keep the original loot and boss settings, disable both boss features and keep the loot factors at 1.

See [test coverage](TESTING.md) for checks and remaining in-game tests.

## License

Original work by suantoutoutou (Suantou), under [Suantou.RaidTuner License 1.0](LICENSE.md). The Chinese text governs. Private use and free private sharing of modifications among personal friends require no source publication. Public modifications must include the corresponding complete source under the same license at release, freely accessible without registration or approval. Retain credit, notices, license and source links. No paid access, paid bundles, paid updates, early access fees or paid unlocks. The complete license controls.

