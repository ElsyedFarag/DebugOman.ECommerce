namespace DebugOman.Application.ViewModels.Customers
{
    public class CustomerActivityViewModel
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string ActivityType { get; set; } = string.Empty;
        public DateTime ActivityDate { get; set; }
        public string? Description { get; set; }
        public string FormattedDate => ActivityDate.ToString("yyyy-MM-dd HH:mm");
    }
}