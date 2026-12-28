using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Suantou.RaidTuner;

public record Metadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.suantou.raidtuner";
    public string Name { get; init; } = "Suantou.RaidTuner";
    public string Author { get; init; } = "suantoutoutou";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.1");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "Suantou.RaidTuner License 1.0";
}

