using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Transactions;

namespace BankingApp.Models
{
    public class Transaction
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        [StringLength(50)]
        public string TransactionReference { get; set; } = string.Empty;

        [Required]
        public TransactionType Type { get; set; }

        [Required]
        public TransactionStatus Status { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(3)]
        public string Currency { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public DateTime TransactionDate { get; set; }

        // Foreign Keys
        public Guid? SourceAccountId { get; set; }
        public Guid? DestinationAccountId { get; set; }
        public Guid? UserId { get; set; } // Pour tracer qui a initié la transaction

        // Navigation properties
        [ForeignKey("SourceAccountId")]
        public virtual Account? SourceAccount { get; set; }

        [ForeignKey("DestinationAccountId")]
        public virtual Account? DestinationAccount { get; set; }

        [ForeignKey("UserId")]
        public virtual User? User { get; set; }

        // Balance after transaction (pour avoir un snapshot)
        [Column(TypeName = "decimal(18,2)")]
        public decimal? SourceBalanceAfter { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DestinationBalanceAfter { get; set; }

        // Métadonnées
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? FailureReason { get; set; }
    }
    public enum TransactionType
    {
        Transfer = 1,
        Deposit = 2,
        Withdrawal = 3
    }

    public enum TransactionStatus
    {
        Pending = 1,
        Completed = 2,
        Failed = 3,
        Cancelled = 4
    }
}
