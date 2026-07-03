using Asp.Versioning;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.Controllers
{
    [ApiVersionNeutral]
    [ApiController]
    [Route("api/dev/successfactors")]
    public class SuccessFactorsDevController : ControllerBase
    {
        private readonly ITokenService tokenService;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly IWebHostEnvironment env;

        public SuccessFactorsDevController(ITokenService tokenService, IHttpClientFactory httpClientFactory, IWebHostEnvironment env)
        {
            this.tokenService = tokenService;
            this.httpClientFactory = httpClientFactory;
            this.env = env;
        }


        /// <summary>
        /// This is used to get the OAuth bearer token when running locally.
        /// It is used in conjunction with Postman so we can sign requests in Postman.
        /// </summary>
        /// <returns>OAuth token</returns>
        [HttpGet("token")]
        public async Task<IActionResult> GetLocalDevToken()
        {
            // SECURITY: Ensure this endpoint strictly only works in Development
            if (!env.IsDevelopment())
            {
                return NotFound("This endpoint is only available in the Development environment.");
            }

            var httpClient = httpClientFactory.CreateClient("SuccessFactorsIntegrationCheck");
            var token = await tokenService.GetAuthToken(httpClient);

            if (token != null && token.IsValid)
            {
                return Ok(new
                {
                    access_token = token.Token,
                    expires = token.Expires,
                    source = "Local .NET App"
                });
            }

            return StatusCode(500, new { error = "Failed to retrieve token from SAP. Check your .NET logs." });
        }
    }
}