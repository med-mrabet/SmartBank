using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.User.Transactions.GetTransactions;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;

namespace SmartBank.Application.Tests.Transactions;

public class GetTransactionCommandHandlerTests
{
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly ITransactionRepository _transactions = Substitute.For<ITransactionRepository>();

    [Fact]
    public async Task Returns_transactions_for_existing_account()
    {
        var from = Builders.Account();
        var to = Builders.Account();
        _accounts.WithData(from, to);
        _transactions.GetUserTransactionsByAccountIdAsync(from.Id).Returns(new[]
        {
            Builders.Transaction(from, to, 10m),
            Builders.Transaction(from, to, 20m),
        });

        var result = await new GetTransactionCommandHandler(_transactions, _accounts)
            .Handle(new GetTransactionCommand(from.Id), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.All(result, t => Assert.Equal(from.Id, t.FromAccountId));
    }

    [Fact]
    public async Task Throws_NotFound_when_account_is_missing()
    {
        _accounts.WithData<IAccountRepository, Account>();

        await Assert.ThrowsAsync<NotFoundException>(() => new GetTransactionCommandHandler(_transactions, _accounts)
            .Handle(new GetTransactionCommand(Guid.NewGuid()), CancellationToken.None));

        await _transactions.DidNotReceiveWithAnyArgs().GetUserTransactionsByAccountIdAsync(default);
    }
}
