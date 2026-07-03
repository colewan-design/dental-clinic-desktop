using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Api.Services;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Staff directory: create/edit users and toggle their active status.</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/staff")]
public class StaffController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StaffDto>>> List([FromQuery] bool includeInactive = false)
    {
        var query = db.Users.AsNoTracking();
        if (!includeInactive) query = query.Where(u => u.IsActive);
        return await query.OrderBy(u => u.FullName).Select(ToDto).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StaffDto>> Get(int id)
    {
        var s = await db.Users.AsNoTracking().Where(u => u.Id == id).Select(ToDto).SingleOrDefaultAsync();
        return s is null ? NotFound() : s;
    }

    [HttpPost]
    public async Task<ActionResult<StaffDto>> Create(CreateStaffRequest request)
    {
        if (await db.Users.AnyAsync(u => u.Username == request.Username))
            return BadRequest(new { message = "That username is already taken" });
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            return BadRequest(new { message = "Password must be at least 6 characters" });

        var user = new User
        {
            Username = request.Username.Trim(),
            PasswordHash = PasswordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Role = request.Role,
            IsActive = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = user.Id }, await Get(user.Id));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<StaffDto>> Update(int id, UpdateStaffRequest request)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        user.FullName = request.FullName.Trim();
        user.Role = request.Role;
        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            if (request.NewPassword.Length < 6)
                return BadRequest(new { message = "Password must be at least 6 characters" });
            user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        }
        await db.SaveChangesAsync();
        return await Get(id);
    }

    [HttpPut("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id) => await SetActive(id, true);

    [HttpPut("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id) => await SetActive(id, false);

    private async Task<IActionResult> SetActive(int id, bool active)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return NotFound();
        user.IsActive = active;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static readonly System.Linq.Expressions.Expression<Func<User, StaffDto>> ToDto =
        u => new StaffDto { Id = u.Id, Username = u.Username, FullName = u.FullName, Role = u.Role, IsActive = u.IsActive };
}
