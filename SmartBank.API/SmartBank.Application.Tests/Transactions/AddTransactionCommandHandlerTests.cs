using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.User.Transactions.AddTransaction;
using SmartBank.Application.Identity;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;
using SmartBank.Shared.Models;

namespace SmartBank.Application.Tests.Transactions;

public class AddTransactionCommandHandlerTests
{
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly ITransactionRepository _transactions = Substitute.For<ITransactionRepository>();
    private readonly IUserService _users = Substitute.For<IUserService>();
    private readonly Guid _userId = Guid.NewGuid();

    public AddTransactionCommandHandlerTests()
    {
        _users.ExistByIdAsync(_userId).Returns(Builders.User(_userId));
    }

    private AddTransactionCommandHandler Sut => new(_transactions, _users, _accounts);

    private static AddTransactionDto Transfer(Account from, Account to, decimal amount) => new()
    {
        FromAccountId = from.Id,
        ToAccountId = to.Id,
        Amount = amount,
        Currency = "EUR",
        TransactionType = TransactionTypeDto.TRANSFER,
        Status = TransactionStatusDto.COMPLETED,
    };

    [Fact]
    public async Task Internal_transfer_is_completed_immediately()
    {
        var from = Builders.Account(_userId, 500m);
        var to = Builders.Account(_userId, 0m);
        _accounts.WithData(from, to);

        var dto = await Sut.Handle(new AddTransactionCommand(Transfer(from, to, 200m), _userId), CancellationToken.None);

        Assert.Equal(TransactionStatusDto.COMPLETED, dto.Status);
        Assert.Equal(300m, from.Balance);
        Assert.Equal(200m, to.Balance);
        await _transactions.Received(1).AddAsync(Arg.Is<Transaction>(t => t.Status == TransactionStatus.COMPLETED));
    }

    [Fact]
    public async Task External_transfer_up_to_2000_moves_money()
    {
        var from = Builders.Account(_userId, 3000m);
        var to = Builders.Account(Guid.NewGuid(), 0m);
        _accounts.WithData(from, to);

        await Sut.Handle(new AddTransactionCommand(Transfer(from, to, 2000m), _userId), CancellationToken.None);

        Assert.Equal(1000m, from.Balance);
        Assert.Equal(2000m, to.Balance);
        await _transactions.Received(1).AddAsync(Arg.Any<Transaction>());
    }

    [Fact]
    public async Task External_transfer_over_2000_is_marked_pending()
    {
        var from = Builders.Account(_userId, 5000m);
        var to = Builders.Account(Guid.NewGuid(), 0m);
        _accounts.WithData(from, to);

        var dto = await Sut.Handle(new AddTransactionCommand(Transfer(from, to, 2500m), _userId), CancellationToken.None);

        Assert.Equal(TransactionStatusDto.PENDING, dto.Status);
    }

    [Fact]
    public async Task Throws_BadRequest_when_balance_is_insufficient()
    {
        var from = Builders.Account(_userId, 50m);
        var to = Builders.Account(_userId, 0m);
        _accounts.WithData(from, to);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            Sut.Handle(new AddTransactionCommand(Transfer(from, to, 100m), _userId), CancellationToken.None));

        Assert.Equal(50m, from.Balance);
        await _transactions.DidNotReceiveWithAnyArgs().AddAsync(default!);
    }

    [Fact]
    public async Task Throws_NotFound_when_user_does_not_exist()
    {
        _users.ExistByIdAsync(Arg.Any<Guid>()).Returns((ApplicationUser?)null);
        var from = Builders.Account();
        var to = Builders.Account();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Sut.Handle(new AddTransactionCommand(Transfer(from, to, 1m), Guid.NewGuid()), CancellationToken.None));
    }
}
