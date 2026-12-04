using SmartBank.Application.Features.User.Account.Commands.AddAccount;
using SmartBank.Application.Features.User.Account.Commands.UpdateAccount;
using SmartBank.Shared.Dtos;

namespace SmartBank.Application.Tests.Accounts;

public class AccountValidatorTests
{
    private static AccountDto Dto(decimal balance = 100m, string currency = "EUR") =>
        new() { AccountType = AccountTypeDto.CURRENT, Balance = balance, Currency = currency };

    [Fact]
    public void AddAccount_accepts_valid_input() =>
        Assert.True(new AddAccountCommandValidator().Validate(new AddAccountCommand(Dto(), Guid.NewGuid())).IsValid);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void AddAccount_rejects_non_positive_balance(decimal balance) =>
        Assert.False(new AddAccountCommandValidator().Validate(new AddAccountCommand(Dto(balance), Guid.NewGuid())).IsValid);

    [Fact]
    public void AddAccount_rejects_currency_longer_than_10_chars() =>
        Assert.False(new AddAccountCommandValidator().Validate(new AddAccountCommand(Dto(currency: "TOOLONGCURRENCY"), Guid.NewGuid())).IsValid);

    [Fact]
    public void UpdateAccount_accepts_valid_input() =>
        Assert.True(new UpdateAccountCommandValidator().Validate(new UpdateAccountCommand(Dto())).IsValid);

    [Fact]
    public void UpdateAccount_rejects_non_positive_balance() =>
        Assert.False(new UpdateAccountCommandValidator().Validate(new UpdateAccountCommand(Dto(0))).IsValid);
}
