using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RapidPay.Base;
using RapidPay.Domain.Services;
using RapidPay.DTOs.Card;

namespace RapidPay.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public class CardsController : ControllerBase
    {
        private readonly CardService _cardService;
        private readonly ILogger<CardsController> _logger;

        public CardsController(CardService cardService, ILogger<CardsController> logger)
        {
            _cardService = cardService;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new payment card
        /// </summary>
        /// <param name="request">Card creation details (15-digit card number and optional initial balance)</param>
        /// <returns>The created card information</returns>
        /// <response code="200">Card created successfully</response>
        /// <response code="400">Invalid card number format or card already exists</response>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<CreateCardResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateCard([FromBody] CreateCardRequest request)
        {
            var (success, card, message) = await _cardService.CreateCardAsync(
                request.CardNumber,
                request.InitialBalance);

            if (!success || card == null)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = message
                });
            }

            return Ok(new ApiResponse<CreateCardResponse>
            {
                Success = true,
                Data = new CreateCardResponse
                {
                    Id = card.Id,
                    CardNumber = card.CardNumber,
                    Balance = card.Balance,
                    CreatedAt = card.CreatedAt
                },
                Message = message
            });
        }

        /// <summary>
        /// Processes a payment using a card
        /// Applies the current UFE fee to the payment amount
        /// </summary>
        /// <param name="request">Payment details (card number and amount)</param>
        /// <returns>Transaction details including applied fee</returns>
        /// <response code="200">Payment processed successfully</response>
        /// <response code="400">Invalid payment amount, card not found, or insufficient balance</response>
        [HttpPost("pay")]
        [ProducesResponseType(typeof(ApiResponse<PaymentResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Pay([FromBody] PaymentRequest request)
        {
            var (success, transaction, message) = await _cardService.ProcessPaymentAsync(
                request.CardNumber,
                request.Amount);

            if (!success || transaction == null)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = message
                });
            }

            return Ok(new ApiResponse<PaymentResponse>
            {
                Success = true,
                Data = new PaymentResponse
                {
                    TransactionId = transaction.Id,
                    Amount = transaction.Amount,
                    Fee = transaction.Fee,
                    TotalCharge = transaction.TotalCharge,
                    BalanceAfter = transaction.BalanceAfter,
                    TransactionDate = transaction.TransactionDate,
                    Message = "Payment processed successfully"
                },
                Message = message
            });
        }

        /// <summary>
        /// Gets the current balance for a card
        /// </summary>
        /// <param name="cardNumber">15-digit card number</param>
        /// <returns>Current card balance</returns>
        /// <response code="200">Balance retrieved successfully</response>
        /// <response code="404">Card not found</response>
        [HttpGet("{cardNumber}/balance")]
        [ProducesResponseType(typeof(ApiResponse<BalanceResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetBalance(string cardNumber)
        {
            var (success, balance, message) = await _cardService.GetCardBalanceAsync(cardNumber);

            if (!success)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = message
                });
            }

            return Ok(new ApiResponse<BalanceResponse>
            {
                Success = true,
                Data = new BalanceResponse
                {
                    CardNumber = cardNumber,
                    Balance = balance,
                    RetrievedAt = DateTime.UtcNow
                },
                Message = message
            });
        }

        /// <summary>
        /// Gets detailed card information including recent transactions
        /// </summary>
        /// <param name="cardNumber">15-digit card number</param>
        /// <param name="transactionLimit">Number of recent transactions to include (default: 10)</param>
        /// <returns>Card details with transaction history</returns>
        /// <response code="200">Card details retrieved successfully</response>
        /// <response code="404">Card not found</response>
        [HttpGet("{cardNumber}/details")]
        [ProducesResponseType(typeof(ApiResponse<CardDetailsResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCardDetails(string cardNumber, [FromQuery] int transactionLimit = 10)
        {
            var card = await _cardService.GetCardWithTransactionsAsync(cardNumber, transactionLimit);

            if (card == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Card not found"
                });
            }

            return Ok(new ApiResponse<CardDetailsResponse>
            {
                Success = true,
                Data = new CardDetailsResponse
                {
                    Id = card.Id,
                    CardNumber = card.CardNumber,
                    Balance = card.Balance,
                    CreatedAt = card.CreatedAt,
                    UpdatedAt = card.UpdatedAt,
                    RecentTransactions = card.Transactions.Select(t => new TransactionDto
                    {
                        Id = t.Id,
                        Amount = t.Amount,
                        Fee = t.Fee,
                        TotalCharge = t.TotalCharge,
                        BalanceAfter = t.BalanceAfter,
                        TransactionDate = t.TransactionDate
                    }).ToList()
                },
                Message = "Card details retrieved successfully"
            });
        }
    }
}
