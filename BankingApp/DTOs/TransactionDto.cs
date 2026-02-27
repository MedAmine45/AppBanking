using BankingApp.Models;
using System.ComponentModel.DataAnnotations;

namespace BankingApp.DTOs
{
    public class TransactionDto
    {
        public Guid Id { get; set; }
        public string TransactionReference { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime TransactionDate { get; set; }
        public Guid? SourceAccountId { get; set; }
        public string? SourceAccountNumber { get; set; }
        public Guid? DestinationAccountId { get; set; }
        public string? DestinationAccountNumber { get; set; }
        public Guid? UserId { get; set; }
        public string? UserName { get; set; }
        public decimal? SourceBalanceAfter { get; set; }
        public decimal? DestinationBalanceAfter { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? FailureReason { get; set; }
    }
    public class CreateTransferDto
    {
        [Required(ErrorMessage = "Le compte source est requis")]
        public Guid SourceAccountId { get; set; }

        [Required(ErrorMessage = "Le compte destination est requis")]
        public Guid DestinationAccountId { get; set; }

        [Required(ErrorMessage = "Le montant est requis")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le montant doit être supérieur à 0")]
        public decimal Amount { get; set; }

        [StringLength(500, ErrorMessage = "La description ne peut pas dépasser 500 caractères")]
        public string? Description { get; set; }

        public Guid? UserId { get; set; } // Optionnel: qui initie le transfert
    }

    public class CreateDepositDto
    {
        [Required(ErrorMessage = "Le compte destination est requis")]
        public Guid DestinationAccountId { get; set; }

        [Required(ErrorMessage = "Le montant est requis")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le montant doit être supérieur à 0")]
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public Guid? UserId { get; set; }
    }

    public class CreateWithdrawalDto
    {
        [Required(ErrorMessage = "Le compte source est requis")]
        public Guid SourceAccountId { get; set; }

        [Required(ErrorMessage = "Le montant est requis")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Le montant doit être supérieur à 0")]
        public decimal Amount { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public Guid? UserId { get; set; }
    }

    public class TransactionFilterDto
    {
        public Guid? AccountId { get; set; }
        public Guid? UserId { get; set; }
        public TransactionType? Type { get; set; }
        public TransactionStatus? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class TransactionSummaryDto
    {
        public int TotalTransactions { get; set; }
        public decimal TotalTransferred { get; set; }
        public decimal TotalDeposits { get; set; }
        public decimal TotalWithdrawals { get; set; }
        public Dictionary<string, int> TransactionsByType { get; set; } = new();
        public Dictionary<string, int> TransactionsByStatus { get; set; } = new();
    }
}
