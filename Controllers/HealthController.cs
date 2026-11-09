using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPlanner.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HealthController : ControllerBase
    {
        [HttpGet]
        [EndpointSummary("Get the health status of the API.")]
        public IActionResult Get()
        {
            return Ok(new { status = "Healthy" });
        }
    }
}
