using BankingApp.DTOs;
using BankingApp.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BankingApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly AccountService _accountService;
        private readonly UserService _userService;
        private readonly ILogger<AccountsController> _logger;

        public AccountsController(
            AccountService accountService,
            UserService userService,
            ILogger<AccountsController> logger)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        // GET: api/accounts/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<List<AccountDto>>> GetUserAccounts(Guid userId)
        {
            try
            {
                var user = await _userService.GetByIdAsync(userId);
                if (user == null)
                    return NotFound(new { message = "Utilisateur non trouvé" });

                var accounts = await _accountService.GetUserAccountsAsync(userId);
                return Ok(accounts);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération des comptes de l'utilisateur {UserId}", userId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/accounts/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<AccountDto>> GetAccountById(Guid id)
        {
            try
            {
                var account = await _accountService.GetAccountByIdAsync(id);
                if (account == null)
                    return NotFound(new { message = "Compte non trouvé" });

                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte {AccountId}", id);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/accounts/number/{accountNumber}
        [HttpGet("number/{accountNumber}")]
        public async Task<ActionResult<AccountDto>> GetAccountByNumber(string accountNumber)
        {
            try
            {
                var account = await _accountService.GetAccountByNumberAsync(accountNumber);
                if (account == null)
                    return NotFound(new { message = "Compte non trouvé" });

                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la récupération du compte {AccountNumber}", accountNumber);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/accounts
        [HttpPost]
        public async Task<ActionResult<AccountDto>> CreateAccount([FromBody] CreateAccountDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.CreateAccountAsync(dto);
                if (account == null)
                    return BadRequest(new { message = "Impossible de créer le compte. Vérifiez que l'utilisateur existe." });

                return CreatedAtAction(nameof(GetAccountById), new { id = account.Id }, account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du compte");
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // PUT: api/accounts/{id}
        [HttpPut("{id}")]
        public async Task<ActionResult<AccountDto>> UpdateAccount(Guid id, [FromBody] UpdateAccountDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.UpdateAccountAsync(id, dto);
                if (account == null)
                    return NotFound(new { message = "Compte non trouvé" });

                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la mise à jour du compte {AccountId}", id);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/accounts/deposit
        [HttpPost("deposit")]
        public async Task<ActionResult<AccountDto>> Deposit([FromBody] AccountBalanceDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.DepositAsync(dto);
                if (account == null)
                    return NotFound(new { message = "Compte non trouvé ou inactif" });

                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du dépôt sur le compte {AccountId}", dto.AccountId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // POST: api/accounts/withdraw
        [HttpPost("withdraw")]
        public async Task<ActionResult<AccountDto>> Withdraw([FromBody] AccountBalanceDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var account = await _accountService.WithdrawAsync(dto);
                if (account == null)
                    return BadRequest(new { message = "Retrait impossible : solde insuffisant ou compte inactif" });

                return Ok(account);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du retrait sur le compte {AccountId}", dto.AccountId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // DELETE: api/accounts/{id}
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteAccount(Guid id, [FromQuery] bool permanent = false)
        {
            try
            {
                var deleted = await _accountService.DeleteAccountAsync(id, permanent);
                if (!deleted)
                    return NotFound(new { message = "Compte non trouvé" });

                var message = permanent ? "Compte supprimé définitivement" : "Compte désactivé avec succès";
                return Ok(new { message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la suppression du compte {AccountId}", id);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }

        // GET: api/accounts/{userId}/total-balance
        [HttpGet("{userId}/total-balance")]
        public async Task<ActionResult<decimal>> GetUserTotalBalance(Guid userId)
        {
            try
            {
                var user = await _userService.GetByIdAsync(userId);
                if (user == null)
                    return NotFound(new { message = "Utilisateur non trouvé" });

                var totalBalance = await _accountService.GetUserTotalBalanceAsync(userId);
                return Ok(new { userId, totalBalance });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors du calcul du solde total de l'utilisateur {UserId}", userId);
                return StatusCode(500, new { message = "Erreur interne du serveur" });
            }
        }
    }
}
