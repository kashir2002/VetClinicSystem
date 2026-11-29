using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace VetClinic.Mcp
{
    public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpToken";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserClaimsPrincipalFactory<ApplicationUser> _principalFactory;

        public McpTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager,
            IUserClaimsPrincipalFactory<ApplicationUser> principalFactory)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
            _principalFactory = principalFactory;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // Expect: Authorization: Bearer <token>
            string header = Request.Headers.Authorization.ToString();
            if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult();

            var token = header.Substring("Bearer ".Length).Trim();
            if (string.IsNullOrEmpty(token))
                return AuthenticateResult.Fail("Missing token.");

            // Compare fingerprints, never the raw token
            var hash = McpTokenHelper.Hash(token);
            var user = await _userManager.Users.FirstOrDefaultAsync(u => u.McpTokenHash == hash);
            if (user == null)
                return AuthenticateResult.Fail("Invalid MCP token.");

            // Build the same identity a normal login would have (Id, name, roles)
            var principal = await _principalFactory.CreateAsync(user);
            return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
        }
    }
}