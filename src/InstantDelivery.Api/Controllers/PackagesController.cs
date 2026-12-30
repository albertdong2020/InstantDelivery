using InstantDelivery.Api.Pricing;
using InstantDelivery.Model.Packages;
using Microsoft.AspNetCore.Mvc;

namespace InstantDelivery.Api.Controllers
{
    /// <summary>
    /// 只迁了 Cost（匿名可调，没有 [Authorize]）。其他 Packages 端点在以后各批。
    /// </summary>
    [Route("Packages")]
    public class PackagesController : ControllerBase
    {
        private readonly IPricingStrategy _pricingStrategy;

        public PackagesController(IPricingStrategy pricingStrategy)
        {
            _pricingStrategy = pricingStrategy;
        }

        [HttpGet("Cost")]
        public IActionResult GetPackageCost([FromQuery] PackageDto package)
        {
            return Ok(_pricingStrategy.GetCost(package));
        }
    }
}
