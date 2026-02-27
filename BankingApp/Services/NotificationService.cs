using BankingApp.Interfaces;
using BankingApp.Models;

namespace BankingApp.Services
{
    public class NotificationService : INotificationService
    {
        private readonly ILogger<NotificationService> _logger;
        private readonly IWebHostEnvironment _env;

        public NotificationService(ILogger<NotificationService> logger, IWebHostEnvironment env)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _env = env ?? throw new ArgumentNullException(nameof(env));
        }
        public Task SendEmailAsync(string to, string subject, string body)
        {
            // Simulation d'envoi d'email
            var emailLog = $@"
╔══════════════════════════════════════════════════════════════╗
║                          EMAIL SIMULÉ                         ║
╠══════════════════════════════════════════════════════════════╣
║ À: {to,-50} ║
║ Sujet: {subject,-47} ║
╠══════════════════════════════════════════════════════════════╣
║ CORPS:                                                       ║
{body}
╚══════════════════════════════════════════════════════════════╝";

            _logger.LogInformation(emailLog);

            // Simuler un délai d'envoi
            return Task.CompletedTask;
        }

        public Task SendSmsAsync(string phoneNumber, string message)
        {
            // Simulation d'envoi de SMS
            var smsLog = $@"
╔══════════════════════════════════════════════════════════════╗
║                          SMS SIMULÉ                           ║
╠══════════════════════════════════════════════════════════════╣
║ Téléphone: {phoneNumber,-45} ║
╠══════════════════════════════════════════════════════════════╣
║ MESSAGE: {message,-53} ║
╚══════════════════════════════════════════════════════════════╝";

            _logger.LogInformation(smsLog);

            // Simuler un délai d'envoi
            return Task.CompletedTask;
        }

        public async Task NotifyTransferAsync(
            string userEmail,
            string userPhone,
            string userName,
            decimal amount,
            string sourceAccount,
            string destinationAccount,
            decimal newBalance,
            string transactionReference)
        {
            var timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            var formattedAmount = amount.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));
            var formattedBalance = newBalance.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));

            // Préparer l'email
            var emailSubject = $"Confirmation de transfert - {transactionReference}";
            var emailBody = $@"
╔══════════════════════════════════════════════════════════════╗
║                    CONFIRMATION DE TRANSFERT                 ║
╠══════════════════════════════════════════════════════════════╣
║                                                              ║
║   Bonjour {userName},                                         ║
║                                                              ║
║   Votre transfert a été effectué avec succès.                ║
║                                                              ║
║   Détails de l'opération :                                   ║
║   ───────────────────────────────────────────────────────   ║
║   Date        : {timestamp,-37} ║
║   Référence   : {transactionReference,-37} ║
║   Montant     : {formattedAmount,-37} ║
║   Compte source : {sourceAccount,-36} ║
║   Compte destination : {destinationAccount,-31} ║
║   Nouveau solde : {formattedBalance,-37} ║
║                                                              ║
║   Merci de votre confiance.                                  ║
║                                                              ║
║   Ceci est un message automatique, merci de ne pas répondre. ║
║                                                              ║
╚══════════════════════════════════════════════════════════════╝";

            // Préparer le SMS (version courte)
            var smsMessage = $@"Transfert {formattedAmount} effectué. 
Réf: {transactionReference.Substring(transactionReference.Length - 8)} 
Nouveau solde: {formattedBalance}";

            // Envoyer les notifications en parallèle
            var emailTask = SendEmailAsync(userEmail, emailSubject, emailBody);
            var smsTask = SendSmsAsync(userPhone, smsMessage);

            await Task.WhenAll(emailTask, smsTask);

            // Log supplémentaire pour le suivi
            _logger.LogInformation("Notifications envoyées pour le transfert {Reference} à {Email} et {Phone}",
                transactionReference, userEmail, userPhone);
        }

        public async Task NotifyDepositAsync(
            string userEmail,
            string userPhone,
            string userName,
            decimal amount,
            string accountNumber,
            decimal newBalance,
            string transactionReference)
        {
            var timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            var formattedAmount = amount.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));
            var formattedBalance = newBalance.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));

            var emailSubject = $"Confirmation de dépôt - {transactionReference}";
            var emailBody = $@"
╔══════════════════════════════════════════════════════════════╗
║                     CONFIRMATION DE DÉPÔT                    ║
╠══════════════════════════════════════════════════════════════╣
║                                                              ║
║   Bonjour {userName},                                         ║
║                                                              ║
║   Votre dépôt a été effectué avec succès.                    ║
║                                                              ║
║   Détails de l'opération :                                   ║
║   ───────────────────────────────────────────────────────   ║
║   Date        : {timestamp,-37} ║
║   Référence   : {transactionReference,-37} ║
║   Montant     : {formattedAmount,-37} ║
║   Compte      : {accountNumber,-40} ║
║   Nouveau solde : {formattedBalance,-37} ║
║                                                              ║
║   Merci de votre confiance.                                  ║
║                                                              ║
╚══════════════════════════════════════════════════════════════╝";

            var smsMessage = $@"Dépôt de {formattedAmount} sur le compte {accountNumber.Substring(Math.Max(0, accountNumber.Length - 4))}. Nouveau solde: {formattedBalance}";

            await Task.WhenAll(
                SendEmailAsync(userEmail, emailSubject, emailBody),
                SendSmsAsync(userPhone, smsMessage)
            );
        }

        public async Task NotifyWithdrawalAsync(
            string userEmail,
            string userPhone,
            string userName,
            decimal amount,
            string accountNumber,
            decimal newBalance,
            string transactionReference)
        {
            var timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            var formattedAmount = amount.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));
            var formattedBalance = newBalance.ToString("C2", new System.Globalization.CultureInfo("fr-FR"));

            var emailSubject = $"Confirmation de retrait - {transactionReference}";
            var emailBody = $@"
╔══════════════════════════════════════════════════════════════╗
║                     CONFIRMATION DE RETRAIT                  ║
╠══════════════════════════════════════════════════════════════╣
║                                                              ║
║   Bonjour {userName},                                         ║
║                                                              ║
║   Votre retrait a été effectué avec succès.                  ║
║                                                              ║
║   Détails de l'opération :                                   ║
║   ───────────────────────────────────────────────────────   ║
║   Date        : {timestamp,-37} ║
║   Référence   : {transactionReference,-37} ║
║   Montant     : {formattedAmount,-37} ║
║   Compte      : {accountNumber,-40} ║
║   Nouveau solde : {formattedBalance,-37} ║
║                                                              ║
║   Merci de votre confiance.                                  ║
║                                                              ║
╚══════════════════════════════════════════════════════════════╝";

            var smsMessage = $@"Retrait de {formattedAmount} sur le compte {accountNumber.Substring(Math.Max(0, accountNumber.Length - 4))}. Nouveau solde: {formattedBalance}";

            await Task.WhenAll(
                SendEmailAsync(userEmail, emailSubject, emailBody),
                SendSmsAsync(userPhone, smsMessage)
            );
        }

        // Méthode utilitaire pour les notifications groupées
        public async Task NotifyBatchAsync(IEnumerable<NotificationRequest> notifications)
        {
            var tasks = notifications.Select(n =>
            {
                if (n.Type == NotificationType.Email)
                    return SendEmailAsync(n.Recipient, n.Subject ?? "Notification bancaire", n.Message);
                else
                    return SendSmsAsync(n.Recipient, n.Message);
            });

            await Task.WhenAll(tasks);

            _logger.LogInformation("Notifications groupées envoyées: {Count}", notifications.Count());
        }
    }
    // Modèle optionnel pour les notifications groupées
    public class NotificationRequest
    {
        public NotificationType Type { get; set; }
        public string Recipient { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Subject { get; set; }
    }

    public enum NotificationType
    {
        Email,
        Sms
    }
}
