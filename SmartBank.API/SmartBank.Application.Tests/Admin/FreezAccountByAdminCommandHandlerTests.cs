using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.Admin.Accounts.FreezAccount;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Tests.Admin;

public class FreezAccountByAdminCommandHandlerTests
{
    [Fact]
    public async Task Freezes_account_with_pending_freeze_request()
    {
        var account = Builders.Account(balance: 0m, status: AccountStatus.PENDING, actionName: "FREEZ");
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        var dto = await new FreezAccountByAdminCommandHandler(repo)
            .Handle(new FreezAccountByAdminCommand(account.Id), CancellationToken.None);

        Assert.Equal(AccountStatusDto.FREEZED, dto.Status);
        Assert.Null(dto.ActionName);
        await repo.Received(1).UpdateAsync(Arg.Is<Account>(a => a.Id == account.Id && a.Status == AccountStatus.FREEZED));
    }

    [Fact]
    public async Task Does_nothing_when_no_freeze_was_requested()
    {
        var account = Builders.Account(status: AccountStatus.ACTIVE);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        var dto = await new FreezAccountByAdminCommandHandler(repo)
            .Handle(new FreezAccountByAdminCommand(account.Id), CancellationToken.None);

        Assert.Equal(AccountStatusDto.ACTIVE, dto.Status);
        await repo.DidNotReceiveWithAnyArgs().UpdateAsync(default!);
    }

    [Fact]
    public async Task Throws_BadRequest_when_already_frozen()
    {
        var account = Builders.Account(status: AccountStatus.FREEZED);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        await Assert.ThrowsAsync<BadRequestException>(() => new FreezAccountByAdminCommandHandler(repo)
            .Handle(new FreezAccountByAdminCommand(account.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Throws_NotFound_when_account_is_missing()
    {
        var repo = Substitute.For<IAccountRepository>().WithData<IAccountRepository, Account>();

        await Assert.ThrowsAsync<NotFoundException>(() => new FreezAccountByAdminCommandHandler(repo)
            .Handle(new FreezAccountByAdminCommand(Guid.NewGuid()), CancellationToken.None));
    }
}
