using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RapidPay.Base;
using RapidPay.Domain.Queue;
using RapidPay.Domain.Services;
using RapidPay.DTOs.Fee;

namespace RapidPay.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces("application/json")]
    public class FeesController : ControllerBase
    {
        private readonly ILogger<FeesController> _logger;

        public FeesController(ILogger<FeesController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Gets the current payment fee from UFE
        /// </summary>
        /// <returns>Current fee information including last update time</returns>
        /// <response code="200">Fee information retrieved successfully</response>
        [HttpGet("current")]
        [ProducesResponseType(typeof(ApiResponse<FeeInfoResponse>), StatusCodes.Status200OK)]
        public IActionResult GetCurrentFee()
        {
            var feeInfo = UniversalFeesExchange.Instance.GetCurrentFeeInfo();

            return Ok(new ApiResponse<FeeInfoResponse>
            {
                Success = true,
                Data = new FeeInfoResponse
                {
                    CurrentFee = feeInfo.Fee,
                    LastUpdated = feeInfo.LastUpdated,
                    NextUpdate = feeInfo.NextUpdate
                },
                Message = "Current fee retrieved successfully"
            });
        }

        /// <summary>
        /// Gets the fee history from UFE
        /// </summary>
        /// <returns>List of historical fee changes</returns>
        /// <response code="200">Fee history retrieved successfully</response>
        [HttpGet("history")]
        [ProducesResponseType(typeof(ApiResponse<List<FeeHistoryEntry>>), StatusCodes.Status200OK)]
        public IActionResult GetFeeHistory()
        {
            var history = UniversalFeesExchange.Instance.GetFeeHistory();

            return Ok(new ApiResponse<List<FeeHistoryEntry>>
            {
                Success = true,
                Data = history.ToList(),
                Message = "Fee history retrieved successfully"
            });
        }

        /// <summary>
        /// Forces a fee update (for testing purposes)
        /// </summary>
        /// <returns>Updated fee information</returns>
        /// <response code="200">Fee updated successfully</response>
        [HttpPost("force-update")]
        [ProducesResponseType(typeof(ApiResponse<FeeInfoResponse>), StatusCodes.Status200OK)]
        public IActionResult ForceUpdate()
        {
            UniversalFeesExchange.Instance.ForceUpdate();
            var feeInfo = UniversalFeesExchange.Instance.GetCurrentFeeInfo();

            _logger.LogInformation("Manual fee update triggered. New fee: {Fee}", feeInfo.Fee);

            return Ok(new ApiResponse<FeeInfoResponse>
            {
                Success = true,
                Data = new FeeInfoResponse
                {
                    CurrentFee = feeInfo.Fee,
                    LastUpdated = feeInfo.LastUpdated,
                    NextUpdate = feeInfo.NextUpdate
                },
                Message = "Fee updated successfully"
            });
        }
    }
}
