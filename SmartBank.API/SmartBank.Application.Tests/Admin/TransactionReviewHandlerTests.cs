using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.Admin.Transactions.ApproveTransaction;
using SmartBank.Application.Features.Admin.Transactions.RejectTransaction;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Tests.Admin;

public class ApproveTransactionCommandHandlerTests
{
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly ITransactionRepository _transactions = Substitute.For<ITransactionRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();

    private ApproveTransactionCommandHandler Sut => new(_transactions, _accounts, _audit);

    [Fact]
    public async Task Completes_pending_transaction_and_moves_money()
    {
        var from = Builders.Account(balance: 5000m);
        var to = Builders.Account(balance: 100m);
        var tx = Builders.Transaction(from, to, 3000m);
        _accounts.WithData(from, to);
        _transactions.WithData(tx);

        var dto = await Sut.Handle(new ApproveTransactionCommand(tx.Id), CancellationToken.None);

        Assert.Equal(TransactionStatusDto.COMPLETED, dto.Status);
        Assert.Equal(2000m, from.Balance);
        Assert.Equal(3100m, to.Balance);
        await _transactions.Received(1).UpdateAsync(tx);
        await _accounts.Received(1).BulkUpdateAsync(Arg.Is<List<Account>>(l => l.Count == 2));
        await _audit.Received(1).AddAsync(Arg.Any<AuditLog>());
        await _audit.Received(1).BulkAddAsync(Arg.Is<List<AuditLog>>(l => l.Count == 2));
    }

    [Theory]
    [InlineData(TransactionStatus.COMPLETED)]
    [InlineData(TransactionStatus.REJECTED)]
    public async Task Throws_BadRequest_when_transaction_is_not_pending(TransactionStatus status)
    {
        var from = Builders.Account();
        var to = Builders.Account();
        var tx = Builders.Transaction(from, to, 10m, status);
        _accounts.WithData(from, to);
        _transactions.WithData(tx);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            Sut.Handle(new ApproveTransactionCommand(tx.Id), CancellationToken.None));

        await _accounts.DidNotReceiveWithAnyArgs().BulkUpdateAsync(default!);
    }

    [Fact]
    public async Task Throws_NotFound_when_transaction_is_missing()
    {
        _transactions.WithData<ITransactionRepository, Transaction>();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Sut.Handle(new ApproveTransactionCommand(Guid.NewGuid()), CancellationToken.None));
    }
}

public class RejectTransactionCommandHandlerTests
{
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly ITransactionRepository _transactions = Substitute.For<ITransactionRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();

    private RejectTransactionCommandHandler Sut => new(_transactions, _accounts, _audit);

    [Fact]
    public async Task Rejects_pending_transaction_without_moving_money()
    {
        var from = Builders.Account(balance: 5000m);
        var to = Builders.Account(balance: 100m);
        var tx = Builders.Transaction(from, to, 3000m);
        _accounts.WithData(from, to);
        _transactions.WithData(tx);

        await Sut.Handle(new RejectTransactionCommand(tx.Id), CancellationToken.None);

        Assert.Equal(TransactionStatus.REJECTED, tx.Status);
        Assert.Equal(5000m, from.Balance);
        Assert.Equal(100m, to.Balance);
        await _transactions.Received(1).UpdateAsync(tx);
        await _audit.Received(1).AddAsync(Arg.Is<AuditLog>(l => l.NewValue.Contains("REJECTED")));
    }

    [Fact]
    public async Task Throws_BadRequest_when_transaction_is_not_pending()
    {
        var tx = Builders.Transaction(Builders.Account(), Builders.Account(), 10m, TransactionStatus.COMPLETED);
        _transactions.WithData(tx);

        await Assert.ThrowsAsync<BadRequestException>(() =>
            Sut.Handle(new RejectTransactionCommand(tx.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Throws_NotFound_when_transaction_is_missing()
    {
        _transactions.WithData<ITransactionRepository, Transaction>();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Sut.Handle(new RejectTransactionCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
