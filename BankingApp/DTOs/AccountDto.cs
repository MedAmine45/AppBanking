using BankingApp.Models;
using System.ComponentModel.DataAnnotations;

namespace BankingApp.DTOs
{
    public class AccountDto
    {
        public Guid Id { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public Guid UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
    }

    public class CreateAccountDto
    {
        [Required(ErrorMessage = "Le nom du compte est requis")]
        [StringLength(50, ErrorMessage = "Le nom du compte ne peut pas dépasser 50 caractères")]
        public string AccountName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le type de compte est requis")]
        public AccountType Type { get; set; }

        [StringLength(3, ErrorMessage = "La devise doit être sur 3 caractères")]
        public string Currency { get; set; } = "EUR";

        [Range(0, double.MaxValue, ErrorMessage = "Le solde initial doit être positif")]
        public decimal InitialBalance { get; set; } = 0;

        [Required(ErrorMessage = "L'ID utilisateur est requis")]
        public Guid UserId { get; set; }
    }

    public class UpdateAccountDto
    {
        [StringLength(50)]
        public string? AccountName { get; set; }

        public AccountType? Type { get; set; }

        public bool? IsActive { get; set; }
    }

    public class AccountBalanceDto
    {
        [Required]
        public Guid AccountId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le montant doit être supérieur à 0")]
        public decimal Amount { get; set; }

        public string Description { get; set; } = string.Empty;
    }
}
