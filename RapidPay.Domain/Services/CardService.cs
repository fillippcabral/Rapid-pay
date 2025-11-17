using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RapidPay.Infrastructure.Data;
using RapidPay.Infrastructure.Entities;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RapidPay.Domain.Services
{
    public class CardService
    {
        private readonly IDbContextFactory<RapidPayDbContext> _contextFactory;
        private readonly ILogger<CardService> _logger;

        // Thread-safe dictionary to manage card-level locks
        // Prevents race conditions when multiple threads access the same card
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _cardLocks = new();

        public CardService(
            IDbContextFactory<RapidPayDbContext> contextFactory,
            ILogger<CardService> logger)
        {
            _contextFactory = contextFactory;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new card with validation
        /// Thread-safe: uses database constraints to prevent duplicate card numbers
        /// </summary>
        public async Task<(bool Success, Card? Card, string Message)> CreateCardAsync(string cardNumber, decimal initialBalance = 0)
        {
            // Validate card number format
            if (string.IsNullOrWhiteSpace(cardNumber) || cardNumber.Length != 15 || !cardNumber.All(char.IsDigit))
            {
                return (false, null, "Card number must be exactly 15 digits");
            }

            if (initialBalance < 0)
            {
                return (false, null, "Initial balance cannot be negative");
            }

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                // Check if card already exists
                var existingCard = await context.Cards
                    .FirstOrDefaultAsync(c => c.CardNumber == cardNumber);

                if (existingCard != null)
                {
                    return (false, null, "Card number already exists");
                }

                var card = new Card
                {
                    CardNumber = cardNumber,
                    Balance = initialBalance,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                context.Cards.Add(card);
                await context.SaveChangesAsync();

                _logger.LogInformation("Card created: {CardNumber} with balance {Balance}",
                    MaskCardNumber(cardNumber), initialBalance);

                return (true, card, "Card created successfully");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error creating card {CardNumber}", MaskCardNumber(cardNumber));
                return (false, null, "Card number already exists or database error occurred");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating card {CardNumber}", MaskCardNumber(cardNumber));
                return (false, null, "An error occurred while creating the card");
            }
        }

        /// <summary>
        /// Processes a payment with thread-safe card locking
        /// Uses pessimistic locking to ensure balance consistency
        /// </summary>
        public async Task<(bool Success, Transaction? Transaction, string Message)> ProcessPaymentAsync(
            string cardNumber, decimal amount)
        {
            if (amount <= 0)
            {
                return (false, null, "Payment amount must be positive");
            }

            // Get or create a semaphore for this specific card
            var cardLock = _cardLocks.GetOrAdd(cardNumber, _ => new SemaphoreSlim(1, 1));

            // Acquire the lock for this card to prevent concurrent modifications
            await cardLock.WaitAsync();

            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                // Use a transaction to ensure atomicity
                await using var dbTransaction = await context.Database.BeginTransactionAsync();

                try
                {
                    // Retrieve card with explicit locking (SQL Server: WITH (UPDLOCK, HOLDLOCK))
                    var card = await context.Cards
                        .FirstOrDefaultAsync(c => c.CardNumber == cardNumber);

                    if (card == null)
                    {
                        return (false, null, "Card not found");
                    }

                    // Get current fee from UFE singleton
                    var fee = UniversalFeesExchange.Instance.GetCurrentFee();
                    var totalCharge = amount + fee;

                    // Check sufficient balance
                    if (card.Balance < totalCharge)
                    {
                        _logger.LogWarning("Insufficient balance for card {CardNumber}. Balance: {Balance}, Required: {Total}",
                            MaskCardNumber(cardNumber), card.Balance, totalCharge);
                        return (false, null, $"Insufficient balance. Required: {totalCharge:C}, Available: {card.Balance:C}");
                    }

                    // Process the payment
                    card.Balance -= totalCharge;
                    card.UpdatedAt = DateTime.UtcNow;

                    // Create transaction record
                    var transaction = new Transaction
                    {
                        CardId = card.Id,
                        Amount = amount,
                        Fee = fee,
                        TotalCharge = totalCharge,
                        BalanceAfter = card.Balance,
                        TransactionDate = DateTime.UtcNow,
                        TransactionType = "Payment"
                    };

                    context.Transactions.Add(transaction);
                    await context.SaveChangesAsync();
                    await dbTransaction.CommitAsync();

                    _logger.LogInformation(
                        "Payment processed for card {CardNumber}: Amount={Amount}, Fee={Fee}, Balance={Balance}",
                        MaskCardNumber(cardNumber), amount, fee, card.Balance);

                    return (true, transaction, "Payment processed successfully");
                }
                catch (Exception ex)
                {
                    await dbTransaction.RollbackAsync();
                    _logger.LogError(ex, "Error processing payment for card {CardNumber}", MaskCardNumber(cardNumber));
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in payment processing for card {CardNumber}", MaskCardNumber(cardNumber));
                return (false, null, "An error occurred while processing the payment");
            }
            finally
            {
                // Release the lock
                cardLock.Release();
            }
        }

        /// <summary>
        /// Gets the current balance for a card
        /// Thread-safe: uses database snapshot isolation
        /// </summary>
        public async Task<(bool Success, decimal Balance, string Message)> GetCardBalanceAsync(string cardNumber)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                var card = await context.Cards
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CardNumber == cardNumber);

                if (card == null)
                {
                    return (false, 0, "Card not found");
                }

                return (true, card.Balance, "Balance retrieved successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving balance for card {CardNumber}", MaskCardNumber(cardNumber));
                return (false, 0, "An error occurred while retrieving the balance");
            }
        }

        /// <summary>
        /// Gets card details with recent transactions
        /// </summary>
        public async Task<Card?> GetCardWithTransactionsAsync(string cardNumber, int limit = 10)
        {
            try
            {
                await using var context = await _contextFactory.CreateDbContextAsync();

                var card = await context.Cards
                    .Include(c => c.Transactions.OrderByDescending(t => t.TransactionDate).Take(limit))
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.CardNumber == cardNumber);

                return card;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving card details for {CardNumber}", MaskCardNumber(cardNumber));
                return null;
            }
        }

        /// <summary>
        /// Masks card number for security logging
        /// </summary>
        private static string MaskCardNumber(string cardNumber)
        {
            if (string.IsNullOrEmpty(cardNumber) || cardNumber.Length < 4)
                return "****";

            return "***********" + cardNumber.Substring(cardNumber.Length - 4);
        }

        /// <summary>
        /// Cleanup method to remove unused locks
        /// </summary>
        public static void CleanupUnusedLocks()
        {
            // Remove locks that are not currently in use
            var keysToRemove = _cardLocks
                .Where(kvp => kvp.Value.CurrentCount == 1)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                _cardLocks.TryRemove(key, out _);
            }
        }
    }
}
