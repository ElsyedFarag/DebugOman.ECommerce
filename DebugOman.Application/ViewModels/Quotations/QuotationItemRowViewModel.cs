using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DebugOman.Application.ViewModels.Quotations
{
    public class QuotationItemRowViewModel
    {
        public int Index { get; set; }
        public QuotationItemViewModel? Item { get; set; }
        public SelectList? Products { get; set; }
        public QuotationType Type { get; set; }

        public bool IsStandard => Type == QuotationType.Standard;
        public bool IsManual => Type == QuotationType.Manual;

        public string GetFieldPrefix => $"Items[{Index}]";
    }
}
