namespace DebugOman.Domain.Enums
{
    public enum OrderStatus
    {
        Draft = 0,            // تم إنشاء الطلب مؤقتًا
        Pending = 1,          // في انتظار الدفع / التأكيد
        Confirmed = 2,        // تم تأكيد الطلب
        Processing = 3,       // يتم التجهيز
        ReadyToShip = 4,      // جاهز للشحن
        Shipped = 5,          // تم الشحن
        Delivered = 6,        // تم التسليم
        Completed = 7,        // انتهى بالكامل
        Cancelled = 8         // تم الإلغاء
    }
}
