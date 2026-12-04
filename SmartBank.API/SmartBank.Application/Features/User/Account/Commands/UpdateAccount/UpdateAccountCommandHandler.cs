using FluentValidation;
using Mapster;
using MediatR;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Persistence;
using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Features.User.Account.Commands.UpdateAccount
{
    public class UpdateAccountCommandHandler : IRequestHandler<UpdateAccountCommand, AccountDto>
    {
        private readonly IValidator<UpdateAccountCommand> _validator;
        private readonly IAccountRepository _accountRepository;
        private readonly IAuditLogRepository _auditRepository;

        public UpdateAccountCommandHandler(IValidator<UpdateAccountCommand> validator, IAccountRepository accountRepository, IAuditLogRepository auditRepository)
        {
            _validator = validator;
            _accountRepository = accountRepository;
            _auditRepository = auditRepository;
        }

        public async Task<AccountDto> Handle(UpdateAccountCommand request, CancellationToken cancellationToken)
        {
            var validation = await _validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                throw new BadRequestException(string.Join("; ", validation.Errors.Select(e => e.ErrorMessage)));
            }

            // Only the owner may edit the account; treat someone else's account as not found.
            var account = (await _accountRepository.FindByCreterieAsync(a => a.Id == request.accountId && a.UserId == request.userId))
                .FirstOrDefault();
            if (account == null)
            {
                throw new NotFoundException("Account", request.accountId);
            }

            if (account.Status != AccountStatus.ACTIVE)
            {
                throw new BadRequestException($"Only active accounts can be edited (current status: {account.Status})");
            }

            var newType = (AccountType)request.account.AccountType;
            var newCurrency = request.account.Currency.Trim().ToUpperInvariant();

            if (account.Currency != newCurrency && account.Balance != 0)
            {
                throw new BadRequestException("Account balance must be zero to change the currency");
            }

            if (account.AccountType == newType && account.Currency == newCurrency)
            {
                return account.Adapt<AccountDto>();
            }

            var oldValue = $"Account {account.Id} type: {account.AccountType}, currency: {account.Currency}";
            account.AccountType = newType;
            account.Currency = newCurrency;
            account.UpdatedAt = DateTime.UtcNow;
            await _accountRepository.UpdateAsync(account);

            await _auditRepository.AddAsync(new AuditLog
            {
                Action = "UPDATE",
                EntityType = nameof(SmartBank.Domain.Entities.Account),
                IsRead = true,
                UserId = request.userId,
                OldValue = oldValue,
                NewValue = $"Account {account.Id} type: {account.AccountType}, currency: {account.Currency}"
            });

            return account.Adapt<AccountDto>();
        }
    }
}
