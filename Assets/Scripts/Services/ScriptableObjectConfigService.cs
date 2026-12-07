
public class ScriptableObjectConfigService : IConfigService
{
    public EconomyConfig Economy { get; }
    public CombatConfig Combat { get; }
    public FriendlyConfig Friendly { get; }
    public ScriptableObjectConfigService(EconomyConfig economyConfig, CombatConfig combatConfig, FriendlyConfig friendlyConfig) => (Economy, Combat, Friendly) = (economyConfig, combatConfig, friendlyConfig);
}
