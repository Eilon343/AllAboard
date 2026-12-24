
public class ScriptableObjectConfigService : IConfigService
{
    public EconomyConfig Economy { get; }
    public CombatConfig Combat { get; }
    public RunConfig Run { get; }
    public ScriptableObjectConfigService(EconomyConfig economyConfig, CombatConfig combatConfig, RunConfig runConfig) => (Economy, Combat, Run) = (economyConfig, combatConfig, runConfig);
    
    // Configuration currently comes from local ScriptableObjects.
    public string Source => "Local SO";
}
