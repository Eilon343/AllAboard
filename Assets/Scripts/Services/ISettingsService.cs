
/// <summary>
/// Defines the contract for accessing and changing game settings.
/// </summary>
public interface ISettingsService
{
    bool SoundOn { get; set; } 
    bool VibrationOn { get; set; }
    
    
    // Future additions:
    // float SteeringSensitivity { get; set; }
    // bool LeftHandedMode { get; set; }
}
