using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;

namespace DebugOman.Application.Services
{
    public class PaymentMethodService : IPaymentMethodService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PaymentMethodService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }
        // ========================
        // Payment Methods Management
        // ========================

        public async Task<IEnumerable<PaymentMethod>> GetAllPaymentMethodsAsync()
        {
            return await _unitOfWork.Repository<PaymentMethod>().GetAllAsync(
                predicate: pm => pm.IsActive,
                orderBy: q => q.OrderBy(pm => pm.DisplayOrder),
                asNoTracking: true);
        }

        public async Task<PaymentMethod?> GetPaymentMethodByIdAsync(int id)
        {
            return await _unitOfWork.Repository<PaymentMethod>().GetByIdAsync(id);
        }

        public async Task<PaymentMethod> CreatePaymentMethodAsync(PaymentMethod paymentMethod)
        {
            var existing = await _unitOfWork.Repository<PaymentMethod>().FirstOrDefaultAsync(
                predicate: pm => pm.Name.ToLower() == paymentMethod.Name.ToLower(),
                asNoTracking: true);

            if (existing != null)
                throw new Exception($"Payment method '{paymentMethod.Name}' already exists");

            paymentMethod.CreatedAt = DateTime.UtcNow;
            await _unitOfWork.Repository<PaymentMethod>().AddAsync(paymentMethod);
            await _unitOfWork.SaveChangesAsync();

            return paymentMethod;
        }

        public async Task<PaymentMethod> UpdatePaymentMethodAsync(PaymentMethod paymentMethod)
        {
            var existing = await _unitOfWork.Repository<PaymentMethod>().GetByIdAsync(paymentMethod.Id);
            if (existing == null)
                throw new Exception("Payment method not found");

            existing.Name = paymentMethod.Name;
            existing.Description = paymentMethod.Description;
            existing.IsActive = paymentMethod.IsActive;
            existing.Gateway = paymentMethod.Gateway;
            existing.DisplayOrder = paymentMethod.DisplayOrder;

            _unitOfWork.Repository<PaymentMethod>().Update(existing);
            await _unitOfWork.SaveChangesAsync();

            return existing;
        }

        public async Task<bool> DeletePaymentMethodAsync(int id)
        {
            var paymentMethod = await _unitOfWork.Repository<PaymentMethod>().GetByIdAsync(id);
            if (paymentMethod == null)
                return false;

            // Check if payment method has any payments
            var hasPayments = await _unitOfWork.Repository<Payment>().FirstOrDefaultAsync(
                predicate: p => p.PaymentMethodId == id,
                asNoTracking: true);

            if (hasPayments != null)
                throw new Exception("Cannot delete payment method with existing payments");

            _unitOfWork.Repository<PaymentMethod>().Delete(paymentMethod);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }



    }
}
