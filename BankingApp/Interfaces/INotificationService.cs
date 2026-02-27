namespace BankingApp.Interfaces
{
    public interface INotificationService
    {
        Task SendEmailAsync(string to, string subject, string body);
        Task SendSmsAsync(string phoneNumber, string message);
        Task NotifyTransferAsync(string userEmail, string userPhone, string userName,
            decimal amount, string sourceAccount, string destinationAccount,
            decimal newBalance, string transactionReference);
        Task NotifyDepositAsync(string userEmail, string userPhone, string userName,
            decimal amount, string accountNumber, decimal newBalance,
            string transactionReference);
        Task NotifyWithdrawalAsync(string userEmail, string userPhone, string userName,
            decimal amount, string accountNumber, decimal newBalance,
            string transactionReference);
    }
}
