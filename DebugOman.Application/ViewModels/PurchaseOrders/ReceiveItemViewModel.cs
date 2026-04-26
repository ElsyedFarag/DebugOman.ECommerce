namespace DebugOman.Application.ViewModels.PurchaseOrders
{
    public class ReceiveItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int OrderedQuantity { get; set; }
        public int ReceivedSoFar { get; set; }
        public int RemainingQuantity { get; set; }
        public decimal UnitCost { get; set; }
        public int QuantityToReceive { get; set; }
    }
}
