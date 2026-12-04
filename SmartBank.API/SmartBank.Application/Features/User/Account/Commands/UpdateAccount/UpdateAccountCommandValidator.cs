using FluentValidation;

namespace SmartBank.Application.Features.User.Account.Commands.UpdateAccount
{
    public class UpdateAccountCommandValidator : AbstractValidator<UpdateAccountCommand>
    {
        public UpdateAccountCommandValidator()
        {
            RuleFor(p => p.account)
                .NotNull().WithMessage("Account data must be provided");
            RuleFor(p => p.account.AccountType)
                .IsInEnum().WithMessage("Account type is not valid")
                .When(p => p.account != null);
            RuleFor(p => p.account.Currency)
                .NotEmpty().WithMessage("Currency must be not empty")
                .MaximumLength(10)
                .When(p => p.account != null);
        }
    }
}
