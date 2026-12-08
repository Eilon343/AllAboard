
public class ScriptableObjectConfigService : IConfigService
{
    public EconomyConfig Economy { get; }
    public CombatConfig Combat { get; }
    public ScriptableObjectConfigService(EconomyConfig economyConfig, CombatConfig combatConfig) => (Economy, Combat) = (economyConfig, combatConfig);
    
    // Configuration currently comes from local ScriptableObjects.
    public string Source => "Local SO";
}
