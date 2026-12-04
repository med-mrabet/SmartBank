using System.Linq.Expressions;
using NSubstitute;
using SmartBank.Application.Persistence;
using SmartBank.Domain.Entities.BaseEntity;

namespace SmartBank.Application.Tests.TestHelpers;

/// <summary>
/// Wires an NSubstitute repository to an in-memory list so that the
/// expression-based query methods behave like a real store.
/// </summary>
public static class RepositoryFakes
{
    public static TRepo WithData<TRepo, T>(this TRepo repo, params T[] items)
        where TRepo : class, IGenericRepository<T>
        where T : BaseEntity
    {
        var store = items.ToList();

        repo.GetAllAsync().Returns(_ => store.ToList());
        repo.GetByIdAsync(Arg.Any<Guid?>())
            .Returns(ci => store.FirstOrDefault(e => e.Id == ci.Arg<Guid?>()));
        repo.ExistByCreterieAsync(Arg.Any<Expression<Func<T, bool>>>())
            .Returns(ci => store.Any(ci.Arg<Expression<Func<T, bool>>>().Compile()));
        repo.FindByCreterieAsync(Arg.Any<Expression<Func<T, bool>>>())
            .Returns(ci => store.Where(ci.Arg<Expression<Func<T, bool>>>().Compile()).Cast<T?>().ToList());

        return repo;
    }
}
