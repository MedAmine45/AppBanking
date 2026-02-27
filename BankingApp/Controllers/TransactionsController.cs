using BankingApp.DTOs;
using BankingApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BankingApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TransactionsController : ControllerBase
    {
        private readonly TransactionService _transactionService;
        private readonly AccountService _accountService;
        private readonly ILogger<TransactionsController> _logger;

        public TransactionsController(
            TransactionService transactionService,
            AccountService accountService,
            ILogger<TransactionsController> logger)
        {
            _transactionService = transactionService ?? throw new ArgumentNullException(nameof(transactionService));
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // POST: api/transactions/transfer
        [HttpPost("transfer")]
        public async Task<ActionResult<TransactionDto>> Transfer([FromBody] CreateTransferDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                // Vérifier que les comptes existent
                var sourceAccount = await _accountService.GetAccountByIdAsync(dto.SourceAccountId);
                if (sourceAccount == null)
                    return BadRequest(new { message = "Compte source non trouvé" });

                var destAccount = await _accountService.GetAccountByIdAsync(dto.DestinationAccountId);
                if (destAccount == null)
                    return BadRequest(new { message = "Compte destination non trouvé" });

                var transaction = await _transactionService.TransferAsync(dto);
                if (transaction == null)
                    return BadRequest(new { message = "Transfert échoué. Vérifiez le solde et les comptes." });

                return Ok(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du transfert");
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/transactions/deposit
        [HttpPost("deposit")]
        public async Task<ActionResult<TransactionDto>> Deposit([FromBody] CreateDepositDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.GetAccountByIdAsync(dto.DestinationAccountId);
                if (account == null)
                    return BadRequest(new { message = "Compte destination non trouvé" });

                var transaction = await _transactionService.DepositAsync(dto);
                if (transaction == null)
                    return BadRequest(new { message = "Dépôt échoué" });

                return Ok(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du dépôt");
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/transactions/withdraw
        [HttpPost("withdraw")]
        public async Task<ActionResult<TransactionDto>> Withdraw([FromBody] CreateWithdrawalDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.GetAccountByIdAsync(dto.SourceAccountId);
                if (account == null)
                    return BadRequest(new { message = "Compte source non trouvé" });

                var transaction = await _transactionService.WithdrawAsync(dto);
                if (transaction == null)
                    return BadRequest(new { message = "Retrait échoué. Vérifiez le solde." });

                return Ok(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du retrait");
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/transactions/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<TransactionDto>> GetTransactionById(Guid id)
        {
            try
            {
                var transaction = await _transactionService.GetTransactionByIdAsync(id);
                if (transaction == null)
                    return NotFound(new { message = "Transaction non trouvée" });

                return Ok(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la transaction {TransactionId}", id);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/transactions/reference/{reference}
        [HttpGet("reference/{reference}")]
        public async Task<ActionResult<TransactionDto>> GetTransactionByReference(string reference)
        {
            try
            {
                var transaction = await _transactionService.GetTransactionByReferenceAsync(reference);
                if (transaction == null)
                    return NotFound(new { message = "Transaction non trouvée" });

                return Ok(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération de la transaction {Reference}", reference);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/transactions/account/{accountId}
        [HttpGet("account/{accountId}")]
        public async Task<ActionResult<List<TransactionDto>>> GetAccountTransactions(
            Guid accountId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var account = await _accountService.GetAccountByIdAsync(accountId);
                if (account == null)
                    return NotFound(new { message = "Compte non trouvé" });

                var transactions = await _transactionService.GetAccountTransactionsAsync(
                    accountId, fromDate, toDate, page, pageSize);

                return Ok(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des transactions du compte {AccountId}", accountId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/transactions/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<List<TransactionDto>>> GetUserTransactions(
            Guid userId,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var transactions = await _transactionService.GetUserTransactionsAsync(
                    userId, fromDate, toDate, page, pageSize);

                return Ok(transactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des transactions de l'utilisateur {UserId}", userId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/transactions/summary
        [HttpPost("summary")]
        public async Task<ActionResult<TransactionSummaryDto>> GetTransactionSummary([FromBody] TransactionFilterDto filter)
        {
            try
            {
                var summary = await _transactionService.GetTransactionSummaryAsync(filter);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération du résumé des transactions");
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/transactions/{id}/cancel
        [HttpPost("{id}/cancel")]
        public async Task<ActionResult> CancelTransaction(Guid id)
        {
            try
            {
                var cancelled = await _transactionService.CancelTransactionAsync(id);
                if (!cancelled)
                    return BadRequest(new { message = "Impossible d'annuler la transaction" });

                return Ok(new { message = "Transaction annulée avec succès" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'annulation de la transaction {TransactionId}", id);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }
    }
}
