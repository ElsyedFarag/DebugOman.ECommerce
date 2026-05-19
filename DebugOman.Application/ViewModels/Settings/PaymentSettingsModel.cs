namespace DebugOman.Application.ViewModels.Settings
{

    public class PaymentSettingsModel
    {
        public bool EnableCashOnDelivery { get; set; }
        public bool EnableBankTransfer { get; set; }
        public string BankTransferDetails { get; set; }
        public bool EnableCreditCard { get; set; }
        public string StripePublicKey { get; set; }
        public string StripeSecretKey { get; set; }
    }
}
