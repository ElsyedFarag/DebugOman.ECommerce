namespace DebugOman.Application.ViewModels.Quotations
{
    public class EditQuotationViewModel : CreateQuotationViewModel
    {
        public int Id { get; set; }
        public string QuotationNumber { get; set; } = string.Empty;
    }
}
