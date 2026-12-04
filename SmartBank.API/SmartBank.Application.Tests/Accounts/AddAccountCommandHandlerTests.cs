using NSubstitute;
using SmartBank.Application.Exceptions;
using SmartBank.Application.Features.User.Account.Commands.AddAccount;
using SmartBank.Application.Identity;
using SmartBank.Application.Persistence;
using SmartBank.Application.Tests.TestHelpers;
using SmartBank.Domain.Entities;
using SmartBank.Shared.Dtos;
using SmartBank.Shared.Models;

namespace SmartBank.Application.Tests.Accounts;

public class AddAccountCommandHandlerTests
{
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly IUserService _users = Substitute.For<IUserService>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();
    private readonly AddAccountCommandHandler _sut;

    public AddAccountCommandHandlerTests()
    {
        _sut = new AddAccountCommandHandler(new AddAccountCommandValidator(), _accounts, _users, _audit);
    }

    private static AccountDto ValidDto() => new()
    {
        AccountType = AccountTypeDto.SAVING,
        Balance = 250m,
        Currency = "EUR",
    };

    [Fact]
    public async Task Creates_account_for_user_and_writes_audit_log()
    {
        var userId = Guid.NewGuid();
        _users.ExistByIdAsync(userId).Returns(Builders.User(userId));

        var result = await _sut.Handle(new AddAccountCommand(ValidDto(), userId), CancellationToken.None);

        Assert.True(result);
        await _accounts.Received(1).AddAsync(Arg.Is<Account>(a =>
            a.UserId == userId && a.Balance == 250m && a.Currency == "EUR"));
        await _audit.Received(1).AddAsync(Arg.Is<AuditLog>(l =>
            l.UserId == userId && l.EntityType == nameof(Account) && l.NewValue.Contains("Jane Doe")));
    }

    [Fact]
    public async Task Throws_BadRequest_when_input_is_invalid()
    {
        var dto = ValidDto();
        dto.Balance = 0;

        await Assert.ThrowsAsync<BadRequestException>(() =>
            _sut.Handle(new AddAccountCommand(dto, Guid.NewGuid()), CancellationToken.None));

        await _accounts.DidNotReceiveWithAnyArgs().AddAsync(default!);
    }

    [Fact]
    public async Task Throws_NotFound_when_user_does_not_exist()
    {
        _users.ExistByIdAsync(Arg.Any<Guid>()).Returns((ApplicationUser?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.Handle(new AddAccountCommand(ValidDto(), Guid.NewGuid()), CancellationToken.None));

        await _accounts.DidNotReceiveWithAnyArgs().AddAsync(default!);
        await _audit.DidNotReceiveWithAnyArgs().AddAsync(default!);
    }
}
