// Services.cs: where every script finds the services
public static class Services
{
    public static ISaveService Save { get; set; }
    public static ISettingsService Settings { get; set; }
    public static IConfigService Config { get; set; }
    public static ShipHealth PlayerHealth { get; set; }
    public static IAuthService Auth { get; set; }
    public static IAnalyticsService Analytics { get; set; }
    public static IReminderService Reminders { get; set; }
    public static IHapticsService Haptics { get; set; }
    public static IMusicService Music { get; set; }
    public static IAdsService Ads { get; set; }
}
