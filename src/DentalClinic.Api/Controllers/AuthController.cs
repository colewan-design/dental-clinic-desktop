using DentalClinic.Api.Data;
using DentalClinic.Api.Services;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(ClinicDbContext db, TokenService tokenService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Username == request.Username);
        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid username or password" });
        if (!user.IsActive)
            return Unauthorized(new { message = "This account has been deactivated" });

        return new LoginResponse(tokenService.CreateToken(user), user.Id, user.FullName, user.Role);
    }
}
