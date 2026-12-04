using SmartBank.Application.Persistence;
using SmartBank.Domain.Entities;
using SmartBank.Infrastructure.Context;

namespace SmartBank.Infrastructure.Repositories
{
    public class NotificationRepository : GenericRepository<Notification>, INotificationRepository
    {
        public NotificationRepository(BankSmartContext bankSmartContext) : base(bankSmartContext)
        {
        }
    }
}
