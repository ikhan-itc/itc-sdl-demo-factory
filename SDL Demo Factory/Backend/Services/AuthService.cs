using System.Security.Cryptography;
using DemoFactory.Functions.Models;
using Microsoft.Extensions.Logging;

namespace DemoFactory.Functions.Services;

public class AuthService(UserStore store, EmailService email, TokenService tokens, ILogger<AuthService> logger)
{
    private static readonly TimeSpan CodeTtl = TimeSpan.FromMinutes(15);
    private const int MaxVerifyAttempts = 5;

    public async Task<AuthResult> RegisterAsync(RegisterRequest req)
    {
        if (!IsValidEmail(req.Email))
            return Fail("Please enter a valid email address.");
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 8)
            return Fail("Password must be at least 8 characters.");

        var existing = await store.GetUserAsync(req.Email);
        if (existing is { EmailVerified: true })
            return Fail("An account with this email already exists. Please sign in.");

        var user = existing ?? new UserEntity { UserId = Guid.NewGuid().ToString("N") };
        user.Email = req.Email.Trim();
        user.DisplayName = string.IsNullOrWhiteSpace(req.DisplayName) ? req.Email.Split('@')[0] : req.DisplayName!.Trim();
        user.PasswordHash = PasswordHasher.Hash(req.Password);
        user.EmailVerified = false;
        await store.UpsertUserAsync(user);

        var code = GenerateCode();
        await store.SetVerificationAsync(user.Email, code, CodeTtl);
        await email.SendVerificationCodeAsync(user.Email, code);

        logger.LogInformation("Registered (pending verification): {Email}", user.Email);
        return new AuthResult
        {
            Success = true,
            RequiresVerification = true,
            Email = user.Email,
            Message = "We sent a 6-digit verification code to your email. Enter it to activate your account."
        };
    }

    public async Task<AuthResult> VerifyAsync(VerifyRequest req)
    {
        if (!IsValidEmail(req.Email)) return Fail("Invalid email.");
        var user = await store.GetUserAsync(req.Email);
        if (user == null) return Fail("No pending registration found for this email.");
        if (user.EmailVerified) return Fail("This account is already verified. Please sign in.");

        var verify = await store.GetVerificationAsync(req.Email);
        if (verify == null || verify.ExpiresAt < DateTimeOffset.UtcNow)
            return Fail("Your verification code has expired. Please request a new one.");
        if (verify.Attempts >= MaxVerifyAttempts)
            return Fail("Too many incorrect attempts. Please request a new code.");

        if (!string.Equals(verify.Code, req.Code?.Trim(), StringComparison.Ordinal))
        {
            verify.Attempts++;
            await store.UpdateVerificationAsync(verify);
            return Fail("Incorrect code. Please try again.");
        }

        user.EmailVerified = true;
        await store.UpsertUserAsync(user);
        await store.DeleteVerificationAsync(req.Email);

        logger.LogInformation("Verified: {Email}", user.Email);
        return Success(user, "Email verified. You're all set!");
    }

    public async Task<AuthResult> ResendAsync(string emailAddress)
    {
        if (!IsValidEmail(emailAddress)) return Fail("Invalid email.");
        var user = await store.GetUserAsync(emailAddress);
        if (user == null || user.EmailVerified)
            return new AuthResult { Success = true, Message = "If an account is pending, a new code has been sent." };

        var code = GenerateCode();
        await store.SetVerificationAsync(user.Email, code, CodeTtl);
        await email.SendVerificationCodeAsync(user.Email, code);
        return new AuthResult { Success = true, RequiresVerification = true, Email = user.Email, Message = "A new verification code has been sent." };
    }

    public async Task<AuthResult> LoginAsync(LoginRequest req)
    {
        if (!IsValidEmail(req.Email)) return Fail("Invalid email or password.");
        var user = await store.GetUserAsync(req.Email);
        if (user == null || !PasswordHasher.Verify(req.Password, user.PasswordHash))
            return Fail("Invalid email or password.");
        if (!user.EmailVerified)
            return new AuthResult { Success = false, RequiresVerification = true, Email = user.Email, Message = "Please verify your email before signing in." };

        logger.LogInformation("Login: {Email}", user.Email);
        return Success(user, "Signed in.");
    }

    private AuthResult Success(UserEntity user, string message) => new()
    {
        Success = true,
        Message = message,
        Token = tokens.Issue(user.UserId, user.Email, user.DisplayName),
        UserId = user.UserId,
        Email = user.Email,
        DisplayName = user.DisplayName
    };

    private static AuthResult Fail(string message) => new() { Success = false, Message = message };

    private static string GenerateCode() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try { var a = new System.Net.Mail.MailAddress(email.Trim()); return a.Address == email.Trim(); }
        catch { return false; }
    }
}
