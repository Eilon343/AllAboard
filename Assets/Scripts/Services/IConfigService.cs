
public interface IConfigService
{
    EconomyConfig Economy { get; }
    CombatConfig Combat { get; }
    RunConfig Run { get; }
    
    // Indicates where the active configuration comes from.
    string Source { get; }
}
