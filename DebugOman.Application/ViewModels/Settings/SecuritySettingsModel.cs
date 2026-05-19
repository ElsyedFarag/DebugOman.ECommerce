namespace DebugOman.Application.ViewModels.Settings
{
    public class SecuritySettingsModel
    {
        public bool EnableHttps { get; set; }
        public bool EnableRegistration { get; set; }
        public bool RequireEmailConfirmation { get; set; }
        public bool EnableSocialLogin { get; set; }
        public string FacebookAppId { get; set; }
        public string GoogleClientId { get; set; }
    }
}
