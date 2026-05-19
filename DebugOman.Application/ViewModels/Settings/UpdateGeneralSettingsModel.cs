namespace DebugOman.Application.ViewModels.Settings
{
    public class UpdateGeneralSettingsModel
    {
        public string SiteName { get; set; }
        public string SiteEmail { get; set; }
        public string SiteDescription { get; set; }
        public string SiteLogo { get; set; }
        public string SiteFavicon { get; set; }
        public string SitePhone { get; set; }
        public string SitePhone2 { get; set; }
        public string SiteAddress { get; set; }
        public bool IsStoreEnabled { get; set; }
    }
}
