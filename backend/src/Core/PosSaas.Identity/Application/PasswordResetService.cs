// "Forgot password" (Phase 2 stub): validates the request and logs it. Sending the reset email needs the mail
// service of a later phase. The answer never reveals whether an account exists.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Application;

public sealed record ForgotPasswordRequest(string Email);

public sealed class PasswordResetService(AppDbContext db, ILogger<PasswordResetService> logger)
{
    public async Task<Result> RequestResetAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        var email = AuthService.Normalize(request.Email);
        if (new ValidationErrors().AddIf(!AuthService.IsEmail(email), "email", "validation.email").ToError() is { } invalid)
            return invalid;

        var exists = await db.Set<User>().AnyAsync(u => u.Email == email && u.Status == UserStatus.Active, ct);
        // TODO(later phase): issue a single-use reset token and email a link once the mail service exists.
        logger.LogInformation("Password reset requested; account found: {Found}", exists);
        return Result.Success();
    }
}
