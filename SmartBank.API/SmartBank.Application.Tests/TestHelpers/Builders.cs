using SmartBank.Domain.Entities;
using SmartBank.Domain.Enums;
using SmartBank.Shared.Models;

namespace SmartBank.Application.Tests.TestHelpers;

public static class Builders
{
    public static Account Account(
        Guid? userId = null,
        decimal balance = 1000m,
        AccountStatus status = AccountStatus.ACTIVE,
        string? actionName = null) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId ?? Guid.NewGuid(),
        Balance = balance,
        Currency = "EUR",
        AccountType = AccountType.CURRENT,
        Status = status,
        ActionName = actionName,
    };

    public static Transaction Transaction(
        Account from,
        Account to,
        decimal amount,
        TransactionStatus status = TransactionStatus.PENDING) => new()
    {
        Id = Guid.NewGuid(),
        FromAccountId = from.Id,
        ToAccountId = to.Id,
        Amount = amount,
        Currency = "EUR",
        Status = status,
        TransactionType = TransactionType.TRANSFER,
        TransactionDate = DateTime.UtcNow,
    };

    public static ApplicationUser User(Guid id) => new()
    {
        Id = id,
        FirstName = "Jane",
        LastName = "Doe",
        Address = "1 Main St",
        PhoneNumber = "000",
    };
}
