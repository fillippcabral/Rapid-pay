using RapidPay.Domain.Queue;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RapidPay.Domain.Services
{
    public sealed class UniversalFeesExchange
    {
        private static readonly Lazy<UniversalFeesExchange> _instance =
            new Lazy<UniversalFeesExchange>(() => new UniversalFeesExchange(),
                LazyThreadSafetyMode.ExecutionAndPublication);

        private readonly Random _random;
        private readonly object _feeLock = new object();
        private readonly Timer _updateTimer;
        private readonly ConcurrentQueue<FeeHistoryEntry> _feeHistory;

        private decimal _currentFee;
        private DateTime _lastUpdate;
        private const int MaxHistorySize = 168;

        public static UniversalFeesExchange Instance => _instance.Value;

        private UniversalFeesExchange()
        {
            _random = new Random(Guid.NewGuid().GetHashCode());
            _feeHistory = new ConcurrentQueue<FeeHistoryEntry>();

            _currentFee = 1.0m;
            _lastUpdate = DateTime.UtcNow;

            RecordFeeHistory(_currentFee);

            _updateTimer = new Timer(UpdateFee, null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
        }
        public decimal GetCurrentFee()
        {
            lock (_feeLock)
            {
                return _currentFee;
            }
        }

        public FeeInfo GetCurrentFeeInfo()
        {
            lock (_feeLock)
            {
                return new FeeInfo
                {
                    Fee = _currentFee,
                    LastUpdated = _lastUpdate,
                    NextUpdate = _lastUpdate.AddHours(1)
                };
            }
        }

        public IReadOnlyList<FeeHistoryEntry> GetFeeHistory()
        {
            return _feeHistory.ToArray();
        }

        private void UpdateFee(object? state)
        {
            lock (_feeLock)
            {
                var randomMultiplier = GenerateRandomDecimal();

                var oldFee = _currentFee;
                _currentFee = _currentFee * randomMultiplier;

                if (_currentFee < 0.01m) _currentFee = 0.01m;
                if (_currentFee > 1000m) _currentFee = 1000m;

                _lastUpdate = DateTime.UtcNow;

                RecordFeeHistory(_currentFee);

                Console.WriteLine($"[UFE] Fee updated: {oldFee:F4} -> {_currentFee:F4} (multiplier: {randomMultiplier:F4})");
            }
        }
        private decimal GenerateRandomDecimal()
        {
            lock (_random)
            {
                var randomDouble = _random.NextDouble() * 2.0;
                return (decimal)randomDouble;
            }
        }

        private void RecordFeeHistory(decimal fee)
        {
            _feeHistory.Enqueue(new FeeHistoryEntry
            {
                Fee = fee,
                Timestamp = DateTime.UtcNow
            });

            while (_feeHistory.Count > MaxHistorySize)
            {
                _feeHistory.TryDequeue(out _);
            }
        }

        public void ForceUpdate()
        {
            UpdateFee(null);
        }

        ~UniversalFeesExchange()
        {
            _updateTimer?.Dispose();
        }
    }
}
