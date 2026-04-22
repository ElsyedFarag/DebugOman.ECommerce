namespace DebugOman.Application.Interfaces
{
    public class SalaryBreakdown
    {
        public decimal BaseSalary { get; set; }
        public decimal Commissions { get; set; }
        public decimal Bonuses { get; set; }
        public decimal Overtime { get; set; }
        public decimal TotalEarnings { get; set; }
        public decimal Deductions { get; set; }
        public decimal Tax { get; set; }
        public decimal SocialSecurity { get; set; }
        public decimal HealthInsurance { get; set; }
        public decimal NetSalary { get; set; }
    }
}