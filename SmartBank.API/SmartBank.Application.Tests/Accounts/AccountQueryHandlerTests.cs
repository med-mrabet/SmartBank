using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.User.Account.Queries.GetAccount;
using SmartBank.Application.Features.User.Account.Queries.GetAccounts;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Tests.Accounts;

public class GetAccountQueryHandlerTests
{
    [Fact]
    public async Task Returns_mapped_account_when_found()
    {
        var account = Builders.Account(balance: 42m);
        var repo = Substitute.For<IAccountRepository>().WithData(account);

        var dto = await new GetAccountQueryHandler(repo)
            .Handle(new GetAccountQuery(account.UserId, account.Id), CancellationToken.None);

        Assert.Equal(42m, dto.Balance);
        Assert.Equal("EUR", dto.Currency);
        Assert.Equal(AccountTypeDto.CURRENT, dto.AccountType);
        Assert.Equal(account.UserId, dto.UserId);
    }

    [Fact]
    public async Task Throws_BadRequest_when_account_is_missing()
    {
        var repo = Substitute.For<IAccountRepository>().WithData<IAccountRepository, Domain.Entities.Account>();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            new GetAccountQueryHandler(repo).Handle(new GetAccountQuery(Guid.NewGuid(), Guid.NewGuid()), CancellationToken.None));
    }
}

public class GetAccountsQueryHandlerTests
{
    [Fact]
    public async Task Returns_only_the_requesting_users_accounts()
    {
        var userId = Guid.NewGuid();
        var repo = Substitute.For<IAccountRepository>().WithData(
            Builders.Account(userId, 10m),
            Builders.Account(userId, 20m),
            Builders.Account(Guid.NewGuid(), 99m));

        var result = await new GetAccountsQueryHandler(repo)
            .Handle(new GetAccountsQuery(userId), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.All(result, a => Assert.Equal(userId, a.UserId));
        Assert.Equal(new[] { 10m, 20m }, result.Select(a => a.Balance).OrderBy(b => b));
    }

    [Fact]
    public async Task Returns_empty_list_when_user_has_no_accounts()
    {
        var repo = Substitute.For<IAccountRepository>().WithData(Builders.Account());

        var result = await new GetAccountsQueryHandler(repo)
            .Handle(new GetAccountsQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Empty(result);
    }
}
