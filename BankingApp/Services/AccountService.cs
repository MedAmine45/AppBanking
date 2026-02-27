using Microsoft.EntityFrameworkCore;
using BankingApp.Models;
using BankingApp.DTOs;
using BankingApp.Data;

namespace BankingApp.Services
{
    public class AccountService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AccountService> _logger;

        public AccountService(AppDbContext context, ILogger<AccountService> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // Générer un numéro de compte unique
        private async Task<string> GenerateAccountNumberAsync()
        {
            string accountNumber;
            bool exists;

            do
            {
                // Format: FR + 2 chiffres + 5 lettres aléatoires + 5 chiffres
                var random = new Random();
                var letters = new string(Enumerable.Repeat("ABCDEFGHIJKLMNOPQRSTUVWXYZ", 5)
                    .Select(s => s[random.Next(s.Length)]).ToArray());
                var numbers = random.Next(10000, 99999).ToString();

                accountNumber = $"FR{random.Next(10, 99)}{letters}{numbers}";

                exists = await _context.Accounts.AnyAsync(a => a.AccountNumber == accountNumber);
            }
            while (exists);

            return accountNumber;
        }

        // Récupérer tous les comptes d'un utilisateur
        public async Task<List<AccountDto>> GetUserAccountsAsync(Guid userId)
        {
            try
            {
                return await _context.Accounts
                    .Include(a => a.User)
                    .Where(a => a.UserId == userId)
                    .Select(a => MapToDto(a))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des comptes de l'utilisateur {UserId}", userId);
                throw;
            }
        }

        // Récupérer un compte par son ID
        public async Task<AccountDto?> GetAccountByIdAsync(Guid accountId)
        {
            try
            {
                var account = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.Id == accountId);

                return account == null ? null : MapToDto(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte {AccountId}", accountId);
                throw;
            }
        }

        // Récupérer un compte par son numéro
        public async Task<AccountDto?> GetAccountByNumberAsync(string accountNumber)
        {
            try
            {
                var account = await _context.Accounts
                    .Include(a => a.User)
                    .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber);

                return account == null ? null : MapToDto(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte {AccountNumber}", accountNumber);
                throw;
            }
        }

        // Créer un nouveau compte
        public async Task<AccountDto?> CreateAccountAsync(CreateAccountDto dto)
        {
            try
            {
                // Vérifier si l'utilisateur existe
                var user = await _context.Users.FindAsync(dto.UserId);
                if (user == null)
                {
                    _logger.LogWarning("Tentative de création de compte pour un utilisateur inexistant: {UserId}", dto.UserId);
                    return null;
                }

                var account = new Account
                {
                    Id = Guid.NewGuid(),
                    AccountNumber = await GenerateAccountNumberAsync(),
                    AccountName = dto.AccountName.Trim(),
                    Type = dto.Type,
                    Balance = dto.InitialBalance,
                    Currency = dto.Currency.ToUpper(),
                    UserId = dto.UserId,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _context.Accounts.Add(account);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Compte créé avec succès: {AccountNumber} pour l'utilisateur {UserId}",
                    account.AccountNumber, account.UserId);

                return await GetAccountByIdAsync(account.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du compte");
                throw;
            }
        }

        // Mettre à jour un compte
        public async Task<AccountDto?> UpdateAccountAsync(Guid accountId, UpdateAccountDto dto)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(accountId);
                if (account == null)
                {
                    _logger.LogWarning("Compte non trouvé pour la mise à jour: {AccountId}", accountId);
                    return null;
                }

                if (!string.IsNullOrWhiteSpace(dto.AccountName))
                    account.AccountName = dto.AccountName.Trim();

                if (dto.Type.HasValue)
                    account.Type = dto.Type.Value;

                if (dto.IsActive.HasValue)
                    account.IsActive = dto.IsActive.Value;

                account.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Compte mis à jour avec succès: {AccountId}", accountId);
                return await GetAccountByIdAsync(accountId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour du compte {AccountId}", accountId);
                throw;
            }
        }

        // Dépôt d'argent
        public async Task<AccountDto?> DepositAsync(AccountBalanceDto dto)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(dto.AccountId);
                if (account == null)
                {
                    _logger.LogWarning("Compte non trouvé pour le dépôt: {AccountId}", dto.AccountId);
                    return null;
                }

                if (!account.IsActive)
                {
                    _logger.LogWarning("Tentative de dépôt sur un compte inactif: {AccountId}", dto.AccountId);
                    return null;
                }

                account.Balance += dto.Amount;
                account.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Dépôt de {Amount} effectué sur le compte {AccountId}",
                    dto.Amount, dto.AccountId);

                return await GetAccountByIdAsync(account.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du dépôt sur le compte {AccountId}", dto.AccountId);
                throw;
            }
        }

        // Retrait d'argent
        public async Task<AccountDto?> WithdrawAsync(AccountBalanceDto dto)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(dto.AccountId);
                if (account == null)
                {
                    _logger.LogWarning("Compte non trouvé pour le retrait: {AccountId}", dto.AccountId);
                    return null;
                }

                if (!account.IsActive)
                {
                    _logger.LogWarning("Tentative de retrait sur un compte inactif: {AccountId}", dto.AccountId);
                    return null;
                }

                if (account.Balance < dto.Amount)
                {
                    _logger.LogWarning("Solde insuffisant pour le retrait sur le compte {AccountId}", dto.AccountId);
                    return null;
                }

                account.Balance -= dto.Amount;
                account.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Retrait de {Amount} effectué sur le compte {AccountId}",
                    dto.Amount, dto.AccountId);

                return await GetAccountByIdAsync(account.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du retrait sur le compte {AccountId}", dto.AccountId);
                throw;
            }
        }

        // Supprimer un compte (soft delete ou hard delete)
        public async Task<bool> DeleteAccountAsync(Guid accountId, bool permanent = false)
        {
            try
            {
                var account = await _context.Accounts.FindAsync(accountId);
                if (account == null)
                {
                    _logger.LogWarning("Compte non trouvé pour la suppression: {AccountId}", accountId);
                    return false;
                }

                if (permanent)
                {
                    _context.Accounts.Remove(account);
                }
                else
                {
                    account.IsActive = false;
                    account.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Compte {Action} avec succès: {AccountId}",
                    permanent ? "supprimé définitivement" : "désactivé", accountId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du compte {AccountId}", accountId);
                throw;
            }
        }

        // Vérifier si un utilisateur a au moins un compte
        public async Task<bool> UserHasAccountsAsync(Guid userId)
        {
            return await _context.Accounts.AnyAsync(a => a.UserId == userId && a.IsActive);
        }

        // Obtenir le solde total de tous les comptes d'un utilisateur
        public async Task<decimal> GetUserTotalBalanceAsync(Guid userId)
        {
            return await _context.Accounts
                .Where(a => a.UserId == userId && a.IsActive)
                .SumAsync(a => a.Balance);
        }

        private static AccountDto MapToDto(Account account)
        {
            return new AccountDto
            {
                Id = account.Id,
                AccountNumber = account.AccountNumber,
                AccountName = account.AccountName,
                Type = account.Type.ToString(),
                Balance = account.Balance,
                Currency = account.Currency,
                CreatedAt = account.CreatedAt,
                IsActive = account.IsActive,
                UserId = account.UserId,
                UserName = account.User != null ? $"{account.User.FirstName} {account.User.LastName}" : string.Empty
            };
        }
    }
}
