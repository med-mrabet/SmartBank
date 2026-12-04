using Mapster;
using MediatR;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Identity;
using SmartBank.Application.Notifications;
using SmartBank.Application.Persistence;
using SmartBank.Domain.Entities;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Features.User.Transactions.AddTransaction
{
    public class AddTransactionCommandHandler : IRequestHandler<AddTransactionCommand, AddTransactionDto>
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly IAccountRepository _accountRepository;
        private readonly IUserService _userService;
        private readonly INotificationService _notificationService;

        public AddTransactionCommandHandler(ITransactionRepository transactionRepository, IUserService userService, IAccountRepository accountRepository, INotificationService notificationService)
        {
            _transactionRepository = transactionRepository;
            _userService = userService;
            _accountRepository = accountRepository;
            _notificationService = notificationService;
        }

        public async Task<AddTransactionDto> Handle(AddTransactionCommand request, CancellationToken cancellationToken)
        {
            var user = await _userService.ExistByIdAsync(request.userId);
            if(user == null)
            {
                throw new NotFoundException("User", request.userId);
            }
            var fromAccount = await _accountRepository.GetByIdAsync(request.transaction.FromAccountId);
            var toAccount = await _accountRepository.GetByIdAsync(request.transaction.ToAccountId);
            if (fromAccount.Balance < request.transaction.Amount)
            {
                throw new BadRequestException("Insufficient balance");
            }
            var isInternalTransaction = await _accountRepository.ExistByCreterieAsync(p=>p.Id == request.transaction.ToAccountId && p.UserId == request.userId);
            var trans = request.transaction.Adapt<Transaction>();
            trans.TransactionDate = DateTime.UtcNow;
            if (isInternalTransaction)
            {
                
                trans.Status = Domain.Enums.TransactionStatus.COMPLETED;
                 await _transactionRepository.AddAsync(trans);
                fromAccount.Balance -= request.transaction.Amount;
                await _accountRepository.UpdateAsync(fromAccount);
                toAccount.Balance += request.transaction.Amount;
                await _accountRepository.UpdateAsync(toAccount);
                await _notificationService.NotifyUserAsync(request.userId, "Transfer completed",
                    $"{trans.Amount} {trans.Currency} moved between your accounts.", cancellationToken);
                return (trans.Adapt<AddTransactionDto>());
            }
            // External transaction 
            if(request.transaction.Amount > 2000)
            {
                // Large external transfers wait for an admin; balances move on approval.
                trans.Status = Domain.Enums.TransactionStatus.PENDING;
                await _transactionRepository.AddAsync(trans);
                await _notificationService.NotifyUserAsync(request.userId, "Transfer pending approval",
                    $"Your transfer of {trans.Amount} {trans.Currency} is waiting for approval.", cancellationToken);
                return (trans.Adapt<AddTransactionDto>());
            }
            trans.Status = Domain.Enums.TransactionStatus.COMPLETED;
            await _transactionRepository.AddAsync(trans);
            fromAccount.Balance -= request.transaction.Amount;
            await _accountRepository.UpdateAsync(fromAccount);
            toAccount.Balance += request.transaction.Amount;
            await _accountRepository.UpdateAsync(toAccount);
            await _notificationService.NotifyUserAsync(request.userId, "Transfer sent",
                $"You sent {trans.Amount} {trans.Currency}.", cancellationToken);
            await _notificationService.NotifyUserAsync(toAccount.UserId, "Money received",
                $"You received {trans.Amount} {trans.Currency}.", cancellationToken);
            return (trans.Adapt<AddTransactionDto>());



        }
    }
}
