using B2B.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2B.API.Controllers;

[ApiController]
public sealed class RoleAccessTestController(ICurrentUserService currentUser) : ControllerBase
{
    [Authorize(Policy = "AdminOnly")]
    [HttpGet("api/admin/ping")]
    public IActionResult AdminPing() =>
        Ok(new
        {
            scope = "admin",
            userId = currentUser.UserId,
            role = currentUser.Role
        });

    [Authorize(Policy = "DealerOnly")]
    [HttpGet("api/dealer/ping")]
    public IActionResult DealerPing() =>
        Ok(new
        {
            scope = "dealer",
            userId = currentUser.UserId,
            dealerId = currentUser.DealerId,
            role = currentUser.Role
        });
}
