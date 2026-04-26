using System;
using System.Linq;

namespace DebugOman.Application.ViewModels.PurchaseOrders
{
    public class ReturnItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int ReceivedQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public int MaxReturnQuantity { get; set; }
        public int QuantityToReturn { get; set; }
    }
}
