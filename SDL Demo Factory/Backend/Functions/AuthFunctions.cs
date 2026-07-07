using DemoFactory.Functions.Models;
using DemoFactory.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;

namespace DemoFactory.Functions;

public static class AuthHelper
{
    public static string? GetUserId(HttpRequest req, TokenService tokens)
    {
        var header = req.Headers["Authorization"].ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;
        return tokens.ValidateAndGetUserId(header["Bearer ".Length..].Trim());
    }
}

public class AuthFunctions(AuthService auth, TokenService tokens)
{
    [Function("AuthRegister")]
    public async Task<IActionResult> Register(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/register")] HttpRequest req)
    {
        var body = await req.ReadFromJsonAsync<RegisterRequest>();
        if (body == null) return new BadRequestObjectResult(new { message = "Invalid request." });
        var result = await auth.RegisterAsync(body);
        return result.Success ? new OkObjectResult(result) : new BadRequestObjectResult(result);
    }

    [Function("AuthVerify")]
    public async Task<IActionResult> Verify(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/verify")] HttpRequest req)
    {
        var body = await req.ReadFromJsonAsync<VerifyRequest>();
        if (body == null) return new BadRequestObjectResult(new { message = "Invalid request." });
        var result = await auth.VerifyAsync(body);
        return result.Success ? new OkObjectResult(result) : new BadRequestObjectResult(result);
    }

    [Function("AuthResend")]
    public async Task<IActionResult> Resend(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/resend")] HttpRequest req)
    {
        var body = await req.ReadFromJsonAsync<ResendRequest>();
        if (body == null) return new BadRequestObjectResult(new { message = "Invalid request." });
        var result = await auth.ResendAsync(body.Email);
        return new OkObjectResult(result);
    }

    [Function("AuthLogin")]
    public async Task<IActionResult> Login(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "auth/login")] HttpRequest req)
    {
        var body = await req.ReadFromJsonAsync<LoginRequest>();
        if (body == null) return new BadRequestObjectResult(new { message = "Invalid request." });
        var result = await auth.LoginAsync(body);
        return result.Success ? new OkObjectResult(result) : new UnauthorizedObjectResult(result);
    }

    [Function("AuthMe")]
    public IActionResult Me(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "auth/me")] HttpRequest req)
    {
        var userId = AuthHelper.GetUserId(req, tokens);
        if (userId == null) return new UnauthorizedResult();
        return new OkObjectResult(new { userId });
    }
}
