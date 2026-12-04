using MediatR;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Persistence;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;


namespace SmartBank.Application.Features.User.Account.Commands.FreezAccount
{
    public class FreezAccountCommandHandler : IRequestHandler<FreezAccountCommand,Boolean>
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IAuditLogRepository _auditRepository;

        public FreezAccountCommandHandler(IAccountRepository accountRepository, IAuditLogRepository auditRepository)
        {
            _accountRepository = accountRepository;
            _auditRepository = auditRepository;
        }

        public async Task<Boolean> Handle(FreezAccountCommand request, CancellationToken cancellationToken)
        {
            var account = (await _accountRepository.FindByCreterieAsync(a => a.Id == request.accountId && a.UserId == request.userId))
                .FirstOrDefault();
            if (account == null)
            {
                throw new NotFoundException("Account", request.accountId);
            }

            if (account.Status == AccountStatus.FREEZED)
            {
                throw new BadRequestException("Account is already frozen");
            }

            if (account.Balance > 0)
            {
                throw new BadRequestException("Account balance must be zero to freeze the account");
            }

            account.Status = AccountStatus.PENDING;
            account.ActionName = "FREEZ";
            await _accountRepository.UpdateAsync(account);
            await _auditRepository.AddAsync(new Domain.Entities.AuditLog
            {
                Action = "UPDATE",
                EntityType = nameof(SmartBank.Domain.Entities.Account),
                IsRead = true,
                UserId = request.userId,
                OldValue = $"Account {account.Id} status: {AccountStatusDto.ACTIVE}",
                NewValue = $"Account {account.Id} status: {AccountStatusDto.PENDING}"
            });
            return true;

        }
    }
}
