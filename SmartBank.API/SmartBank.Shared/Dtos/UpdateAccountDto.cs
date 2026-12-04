namespace SmartBank.Shared.Dtos
{
    /// <summary>
    /// Fields a user may change on one of their own accounts.
    /// Balance and status are not editable here: balance moves through transactions,
    /// status through the freeze workflow.
    /// </summary>
    public class UpdateAccountDto
    {
        public AccountTypeDto AccountType { get; set; }
        public string Currency { get; set; } = string.Empty;
    }
}
