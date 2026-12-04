using MediatR;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Features.User.Account.Commands.UpdateAccount
{
    public record UpdateAccountCommand(Guid userId, Guid accountId, UpdateAccountDto account) : IRequest<AccountDto>
    {
    }
}
