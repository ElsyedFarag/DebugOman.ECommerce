namespace DebugOman.Application.ViewModels.Settings
{
    public class ShippingSettingsModel
    {
        public bool EnableTax { get; set; }
        public decimal DefaultTaxRate { get; set; }
        public string TaxLabel { get; set; }
        public bool EnableFreeShipping { get; set; }
        public decimal FreeShippingMinimumAmount { get; set; }
        public decimal DefaultShippingCost { get; set; }
        public bool EnableLocalPickup { get; set; }
    }
}
