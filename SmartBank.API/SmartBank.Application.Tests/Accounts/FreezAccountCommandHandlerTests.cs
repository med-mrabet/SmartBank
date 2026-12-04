using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.User.Account.Commands.FreezAccount;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;

namespace SmartBank.Application.Tests.Accounts;

public class FreezAccountCommandHandlerTests
{
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();

    [Fact]
    public async Task Marks_empty_account_as_pending_freeze_and_audits()
    {
        var account = Builders.Account(balance: 0m);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        var result = await new FreezAccountCommandHandler(repo, _audit)
            .Handle(new FreezAccountCommand(account.UserId, account.Id), CancellationToken.None);

        Assert.True(result);
        await repo.Received(1).UpdateAsync(Arg.Is<Account>(a =>
            a.Id == account.Id && a.Status == AccountStatus.PENDING && a.ActionName == "FREEZ"));
        await _audit.Received(1).AddAsync(Arg.Is<AuditLog>(l => l.UserId == account.UserId));
    }

    [Fact]
    public async Task Throws_BadRequest_when_balance_is_not_zero()
    {
        var account = Builders.Account(balance: 10m);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        await Assert.ThrowsAsync<BadRequestException>(() => new FreezAccountCommandHandler(repo, _audit)
            .Handle(new FreezAccountCommand(account.UserId, account.Id), CancellationToken.None));

        await repo.DidNotReceiveWithAnyArgs().UpdateAsync(default!);
    }

    [Fact]
    public async Task Throws_BadRequest_when_already_frozen()
    {
        var account = Builders.Account(balance: 0m, status: AccountStatus.FREEZED);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        await Assert.ThrowsAsync<BadRequestException>(() => new FreezAccountCommandHandler(repo, _audit)
            .Handle(new FreezAccountCommand(account.UserId, account.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Throws_NotFound_when_account_belongs_to_another_user()
    {
        var account = Builders.Account(balance: 0m);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        await Assert.ThrowsAsync<NotFoundException>(() => new FreezAccountCommandHandler(repo, _audit)
            .Handle(new FreezAccountCommand(Guid.NewGuid(), account.Id), CancellationToken.None));

        await repo.DidNotReceiveWithAnyArgs().UpdateAsync(default!);
    }
}
