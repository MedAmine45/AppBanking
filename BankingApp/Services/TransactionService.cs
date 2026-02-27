using Microsoft.EntityFrameworkCore;
using BankingApp.Models;
using BankingApp.DTOs;
using BankingApp.Data;
using BankingApp.Interfaces;

namespace BankingApp.Services
{
    public class TransactionService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<TransactionService> _logger;
        private readonly INotificationService _notificationService;


        public TransactionService(AppDbContext context, ILogger<TransactionService> logger , INotificationService notificationService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
        }

        // Générer une référence de transaction unique
        private async Task<string> GenerateTransactionReferenceAsync()
        {
            string reference;
            bool exists;

            do
            {
                var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                var random = new Random().Next(1000, 9999).ToString();
                reference = $"TXN{timestamp}{random}";

                exists = await _context.Transactions.AnyAsync(t => t.TransactionReference == reference);
            }
            while (exists);

            return reference;
        }

        // Valider les comptes pour un transfert
        private async Task<(Account? source, Account? destination, string? error)> ValidateTransferAccountsAsync(
            Guid sourceAccountId,
            Guid destinationAccountId,
            decimal amount)
        {
            // Vérifier que les comptes ne sont pas les mêmes
            if (sourceAccountId == destinationAccountId)
            {
                return (null, null, "Les comptes source et destination doivent être différents");
            }

            var sourceAccount = await _context.Accounts.FindAsync(sourceAccountId);
            if (sourceAccount == null)
            {
                return (null, null, "Compte source non trouvé");
            }

            var destinationAccount = await _context.Accounts.FindAsync(destinationAccountId);
            if (destinationAccount == null)
            {
                return (null, null, "Compte destination non trouvé");
            }

            // Vérifier que les comptes sont actifs
            if (!sourceAccount.IsActive)
            {
                return (null, null, "Le compte source est inactif");
            }

            if (!destinationAccount.IsActive)
            {
                return (null, null, "Le compte destination est inactif");
            }

            // Vérifier que les devises correspondent
            if (sourceAccount.Currency != destinationAccount.Currency)
            {
                return (null, null, "Les devises des comptes ne correspondent pas");
            }

            // Vérifier le solde suffisant
            if (sourceAccount.Balance < amount)
            {
                return (null, null, $"Solde insuffisant. Solde disponible: {sourceAccount.Balance} {sourceAccount.Currency}");
            }

            return (sourceAccount, destinationAccount, null);
        }

        // Effectuer un transfert avec notifications
        public async Task<TransactionDto?> TransferAsync(CreateTransferDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Charger les comptes avec leurs utilisateurs
                var sourceAccount = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == dto.SourceAccountId);

                var destinationAccount = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == dto.DestinationAccountId);

                // Valider les comptes
                if (sourceAccount == null || destinationAccount == null)
                {
                    _logger.LogWarning("Comptes non trouvés pour le transfert");
                    return null;
                }

                if (!sourceAccount.IsActive || !destinationAccount.IsActive)
                {
                    _logger.LogWarning("Un des comptes est inactif");
                    return null;
                }

                if (sourceAccount.Currency != destinationAccount.Currency)
                {
                    _logger.LogWarning("Les devises ne correspondent pas");
                    return null;
                }

                if (sourceAccount.Balance < dto.Amount)
                {
                    _logger.LogWarning("Solde insuffisant");
                    return null;
                }

                // Créer la transaction
                var transactionRecord = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionReference = await GenerateTransactionReferenceAsync(),
                    Type = TransactionType.Transfer,
                    Status = TransactionStatus.Completed,
                    Amount = dto.Amount,
                    Currency = sourceAccount.Currency,
                    Description = dto.Description,
                    TransactionDate = DateTime.UtcNow,
                    SourceAccountId = sourceAccount.Id,
                    DestinationAccountId = destinationAccount.Id,
                    UserId = dto.UserId,
                    SourceBalanceAfter = sourceAccount.Balance - dto.Amount,
                    DestinationBalanceAfter = destinationAccount.Balance + dto.Amount,
                    CompletedAt = DateTime.UtcNow
                };

                // Mettre à jour les soldes
                sourceAccount.Balance -= dto.Amount;
                destinationAccount.Balance += dto.Amount;
                sourceAccount.UpdatedAt = DateTime.UtcNow;
                destinationAccount.UpdatedAt = DateTime.UtcNow;

                // Sauvegarder
                _context.Transactions.Add(transactionRecord);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation(
                    "Transfert réussi: {Amount} {Currency} du compte {Source} vers {Destination}. Réf: {Ref}",
                    dto.Amount, sourceAccount.Currency, sourceAccount.AccountNumber,
                    destinationAccount.AccountNumber, transactionRecord.TransactionReference);

                // ENVOI DES NOTIFICATIONS
                await SendTransferNotifications(sourceAccount, destinationAccount,
                    dto.Amount, transactionRecord);

                return await GetTransactionByIdAsync(transactionRecord.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Erreur lors du transfert");
                throw;
            }
        }

        // Méthode privée pour envoyer les notifications de transfert
        private async Task SendTransferNotifications(
            Account sourceAccount,
            Account destinationAccount,
            decimal amount,
            Transaction transactionRecord)
        {
            // Notification pour le compte source (débit)
            if (sourceAccount.User != null)
            {
                await _notificationService.NotifyTransferAsync(
                    userEmail: sourceAccount.User.Email,
                    userPhone: sourceAccount.User.PhoneNumber,
                    userName: $"{sourceAccount.User.FirstName} {sourceAccount.User.LastName}",
                    amount: amount,
                    sourceAccount: sourceAccount.AccountNumber,
                    destinationAccount: destinationAccount.AccountNumber,
                    newBalance: sourceAccount.Balance,
                    transactionReference: transactionRecord.TransactionReference
                );
            }

            // Notification pour le compte destination (crédit)
            if (destinationAccount.User != null)
            {
                await _notificationService.NotifyDepositAsync(
                    userEmail: destinationAccount.User.Email,
                    userPhone: destinationAccount.User.PhoneNumber,
                    userName: $"{destinationAccount.User.FirstName} {destinationAccount.User.LastName}",
                    amount: amount,
                    accountNumber: destinationAccount.AccountNumber,
                    newBalance: destinationAccount.Balance,
                    transactionReference: transactionRecord.TransactionReference
                );
            }

            // Log spécial pour les notifications
            _logger.LogInformation(
                "Notifications envoyées pour le transfert {Reference} - Source: {SourceEmail}, Destination: {DestEmail}",
                transactionRecord.TransactionReference,
                sourceAccount.User?.Email ?? "N/A",
                destinationAccount.User?.Email ?? "N/A"
            );
        }

        // Effectuer un dépôt avec notifications
        public async Task<TransactionDto?> DepositAsync(CreateDepositDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var destinationAccount = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == dto.DestinationAccountId);

                if (destinationAccount == null || !destinationAccount.IsActive)
                {
                    _logger.LogWarning("Compte destination non trouvé ou inactif");
                    return null;
                }

                var transactionRecord = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionReference = await GenerateTransactionReferenceAsync(),
                    Type = TransactionType.Deposit,
                    Status = TransactionStatus.Completed,
                    Amount = dto.Amount,
                    Currency = destinationAccount.Currency,
                    Description = dto.Description,
                    TransactionDate = DateTime.UtcNow,
                    DestinationAccountId = destinationAccount.Id,
                    UserId = dto.UserId,
                    DestinationBalanceAfter = destinationAccount.Balance + dto.Amount,
                    CompletedAt = DateTime.UtcNow
                };

                destinationAccount.Balance += dto.Amount;
                destinationAccount.UpdatedAt = DateTime.UtcNow;

                _context.Transactions.Add(transactionRecord);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // NOTIFICATION DE DÉPÔT
                await _notificationService.NotifyDepositAsync(
                    userEmail: destinationAccount.User?.Email ?? "inconnu@email.com",
                    userPhone: destinationAccount.User?.PhoneNumber ?? "inconnu",
                    userName: $"{destinationAccount.User?.FirstName} {destinationAccount.User?.LastName}",
                    amount: dto.Amount,
                    accountNumber: destinationAccount.AccountNumber,
                    newBalance: destinationAccount.Balance,
                    transactionReference: transactionRecord.TransactionReference
                );

                return await GetTransactionByIdAsync(transactionRecord.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Erreur lors du dépôt");
                throw;
            }
        }

        // Effectuer un retrait avec notifications
        public async Task<TransactionDto?> WithdrawAsync(CreateWithdrawalDto dto)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var sourceAccount = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == dto.SourceAccountId);

                if (sourceAccount == null || !sourceAccount.IsActive)
                {
                    _logger.LogWarning("Compte source non trouvé ou inactif");
                    return null;
                }

                if (sourceAccount.Balance < dto.Amount)
                {
                    _logger.LogWarning("Solde insuffisant pour retrait");
                    return null;
                }

                var transactionRecord = new Transaction
                {
                    Id = Guid.NewGuid(),
                    TransactionReference = await GenerateTransactionReferenceAsync(),
                    Type = TransactionType.Withdrawal,
                    Status = TransactionStatus.Completed,
                    Amount = dto.Amount,
                    Currency = sourceAccount.Currency,
                    Description = dto.Description,
                    TransactionDate = DateTime.UtcNow,
                    SourceAccountId = sourceAccount.Id,
                    UserId = dto.UserId,
                    SourceBalanceAfter = sourceAccount.Balance - dto.Amount,
                    CompletedAt = DateTime.UtcNow
                };

                sourceAccount.Balance -= dto.Amount;
                sourceAccount.UpdatedAt = DateTime.UtcNow;

                _context.Transactions.Add(transactionRecord);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // NOTIFICATION DE RETRAIT
                await _notificationService.NotifyWithdrawalAsync(
                    userEmail: sourceAccount.User?.Email ?? "inconnu@email.com",
                    userPhone: sourceAccount.User?.PhoneNumber ?? "inconnu",
                    userName: $"{sourceAccount.User?.FirstName} {sourceAccount.User?.LastName}",
                    amount: dto.Amount,
                    accountNumber: sourceAccount.AccountNumber,
                    newBalance: sourceAccount.Balance,
                    transactionReference: transactionRecord.TransactionReference
                );

                return await GetTransactionByIdAsync(transactionRecord.Id);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Erreur lors du retrait");
                throw;
            }
        }

        // Récupérer une transaction par ID
        public async Task<TransactionDto?> GetTransactionByIdAsync(Guid id)
        {
            try
            {
                var transaction = await _context.Transactions
                    .Include(t => t.SourceAccount)
                    .Include(t => t.DestinationAccount)
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.Id == id);

                return transaction == null ? null : MapToDto(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la transaction {TransactionId}", id);
                throw;
            }
        }

        // Récupérer une transaction par référence
        public async Task<TransactionDto?> GetTransactionByReferenceAsync(string reference)
        {
            try
            {
                var transaction = await _context.Transactions
                    .Include(t => t.SourceAccount)
                    .Include(t => t.DestinationAccount)
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.TransactionReference == reference);

                return transaction == null ? null : MapToDto(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la transaction {Reference}", reference);
                throw;
            }
        }

        // Récupérer les transactions d'un compte
        public async Task<List<TransactionDto>> GetAccountTransactionsAsync(
            Guid accountId,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                var query = _context.Transactions
                    .Include(t => t.SourceAccount)
                    .Include(t => t.DestinationAccount)
                    .Include(t => t.User)
                    .Where(t => t.SourceAccountId == accountId || t.DestinationAccountId == accountId);

                if (fromDate.HasValue)
                    query = query.Where(t => t.TransactionDate >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(t => t.TransactionDate <= toDate.Value);

                return await query
                    .OrderByDescending(t => t.TransactionDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(t => MapToDto(t))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des transactions du compte {AccountId}", accountId);
                throw;
            }
        }

        // Récupérer les transactions d'un utilisateur
        public async Task<List<TransactionDto>> GetUserTransactionsAsync(
            Guid userId,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                var query = _context.Transactions
                    .Include(t => t.SourceAccount)
                    .Include(t => t.DestinationAccount)
                    .Include(t => t.User)
                    .Where(t => t.UserId == userId);

                if (fromDate.HasValue)
                    query = query.Where(t => t.TransactionDate >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(t => t.TransactionDate <= toDate.Value);

                return await query
                    .OrderByDescending(t => t.TransactionDate)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(t => MapToDto(t))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des transactions de l'utilisateur {UserId}", userId);
                throw;
            }
        }

        // Obtenir un résumé des transactions
        public async Task<TransactionSummaryDto> GetTransactionSummaryAsync(TransactionFilterDto filter)
        {
            try
            {
                var query = _context.Transactions.AsQueryable();

                if (filter.AccountId.HasValue)
                {
                    query = query.Where(t =>
                        t.SourceAccountId == filter.AccountId ||
                        t.DestinationAccountId == filter.AccountId);
                }

                if (filter.UserId.HasValue)
                    query = query.Where(t => t.UserId == filter.UserId);

                if (filter.Type.HasValue)
                    query = query.Where(t => t.Type == filter.Type);

                if (filter.Status.HasValue)
                    query = query.Where(t => t.Status == filter.Status);

                if (filter.FromDate.HasValue)
                    query = query.Where(t => t.TransactionDate >= filter.FromDate);

                if (filter.ToDate.HasValue)
                    query = query.Where(t => t.TransactionDate <= filter.ToDate);

                var transactions = await query.ToListAsync();

                return new TransactionSummaryDto
                {
                    TotalTransactions = transactions.Count,
                    TotalTransferred = transactions
                        .Where(t => t.Type == TransactionType.Transfer)
                        .Sum(t => t.Amount),
                    TotalDeposits = transactions
                        .Where(t => t.Type == TransactionType.Deposit)
                        .Sum(t => t.Amount),
                    TotalWithdrawals = transactions
                        .Where(t => t.Type == TransactionType.Withdrawal)
                        .Sum(t => t.Amount),
                    TransactionsByType = transactions
                        .GroupBy(t => t.Type.ToString())
                        .ToDictionary(g => g.Key, g => g.Count()),
                    TransactionsByStatus = transactions
                        .GroupBy(t => t.Status.ToString())
                        .ToDictionary(g => g.Key, g => g.Count())
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération du résumé des transactions");
                throw;
            }
        }

        // Annuler une transaction (si nécessaire)
        public async Task<bool> CancelTransactionAsync(Guid transactionId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var trans = await _context.Transactions
                    .Include(t => t.SourceAccount)
                    .Include(t => t.DestinationAccount)
                    .FirstOrDefaultAsync(t => t.Id == transactionId);

                if (trans == null)
                {
                    _logger.LogWarning("Transaction non trouvée pour annulation: {TransactionId}", transactionId);
                    return false;
                }

                if (trans.Status != TransactionStatus.Completed)
                {
                    _logger.LogWarning("Seules les transactions complétées peuvent être annulées");
                    return false;
                }

                // Inverser la transaction
                if (trans.Type == TransactionType.Transfer)
                {
                    if (trans.SourceAccount != null && trans.DestinationAccount != null)
                    {
                        trans.SourceAccount.Balance += trans.Amount;
                        trans.DestinationAccount.Balance -= trans.Amount;
                    }
                }
                else if (trans.Type == TransactionType.Deposit)
                {
                    if (trans.DestinationAccount != null)
                    {
                        trans.DestinationAccount.Balance -= trans.Amount;
                    }
                }
                else if (trans.Type == TransactionType.Withdrawal)
                {
                    if (trans.SourceAccount != null)
                    {
                        trans.SourceAccount.Balance += trans.Amount;
                    }
                }

                trans.Status = TransactionStatus.Cancelled;
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation("Transaction annulée: {TransactionId}", transactionId);
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Erreur lors de l'annulation de la transaction {TransactionId}", transactionId);
                throw;
            }
        }

        private static TransactionDto MapToDto(Transaction transaction)
        {
            return new TransactionDto
            {
                Id = transaction.Id,
                TransactionReference = transaction.TransactionReference,
                Type = transaction.Type.ToString(),
                Status = transaction.Status.ToString(),
                Amount = transaction.Amount,
                Currency = transaction.Currency,
                Description = transaction.Description,
                TransactionDate = transaction.TransactionDate,
                SourceAccountId = transaction.SourceAccountId,
                SourceAccountNumber = transaction.SourceAccount?.AccountNumber,
                DestinationAccountId = transaction.DestinationAccountId,
                DestinationAccountNumber = transaction.DestinationAccount?.AccountNumber,
                UserId = transaction.UserId,
                UserName = transaction.User != null
                    ? $"{transaction.User.FirstName} {transaction.User.LastName}"
                    : null,
                SourceBalanceAfter = transaction.SourceBalanceAfter,
                DestinationBalanceAfter = transaction.DestinationBalanceAfter,
                CreatedAt = transaction.CreatedAt,
                CompletedAt = transaction.CompletedAt,
                FailureReason = transaction.FailureReason
            };
        }
    }
}
