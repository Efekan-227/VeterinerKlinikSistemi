using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Security;

public class McpTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";
    public const string ProtectorPurpose = "VeterinerKlinik.McpToken.v1";

    private readonly IDataProtector _protector;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public McpTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IDataProtectionProvider dataProtectionProvider,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
        : base(options, logger, encoder)
    {
        _protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
        _userManager = userManager;
        _signInManager = signInManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            return AuthenticateResult.NoResult();
        }

        var headerValue = authHeader.ToString();
        if (!headerValue.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = headerValue["Bearer ".Length..].Trim();
        if (string.IsNullOrEmpty(token))
        {
            return AuthenticateResult.Fail("Boş MCP token.");
        }

        string userId;
        try
        {
            var unprotected = _protector.Unprotect(token);
            var parts = unprotected.Split('|');
            if (parts.Length < 1 || string.IsNullOrEmpty(parts[0]))
            {
                return AuthenticateResult.Fail("Geçersiz MCP token formatı.");
            }
            userId = parts[0];
        }
        catch
        {
            return AuthenticateResult.Fail("MCP token doğrulanamadı.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return AuthenticateResult.Fail("Kullanıcı bulunamadı.");
        }

        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return AuthenticateResult.Success(ticket);
    }
}
