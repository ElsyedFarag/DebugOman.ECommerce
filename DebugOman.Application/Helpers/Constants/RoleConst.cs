namespace DebugOman.Application.Helpers.Constants
{
    public static class RoleConst
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Employee = "Employee";
        public const string Customer = "Customer";
        public const string Supplier = "Supplier";

        // Inventory & Purchasing
        public const string InventoryManager = "InventoryManager";
        public const string PurchaseManager = "PurchaseManager";

        // POS / Sales
        public const string Cashier = "Cashier";
        public const string SalesManager = "SalesManager";

        // System
        public const string SuperAdmin = "SuperAdmin";

        // 🔥 Helper: كل الرولز
        public static readonly string[] AllRoles =
        {
            Admin,
            Manager,
            Employee,
            Customer,
            InventoryManager,
            PurchaseManager,
            Cashier,
            SalesManager,
            SuperAdmin
        };
    }
}