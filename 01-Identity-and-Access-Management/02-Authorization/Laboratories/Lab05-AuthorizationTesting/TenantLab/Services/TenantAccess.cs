using System.Security.Claims;
using ClaimsLab.Data;
using Microsoft.EntityFrameworkCore;

namespace ClaimsLab.Services;

public static class TenantAccess
{
    public static async Task<bool> IsMemberAsync(
        ClaimsPrincipal user,
        int tenantId,
        ApplicationDbContext db)
    {
        var userId = user.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (user.Identity?.IsAuthenticated != true ||
            string.IsNullOrEmpty(userId))
        {
            return false;
        }

        return await db.TenantMemberships.AnyAsync(m =>
            m.TenantId == tenantId &&
            m.UserId == userId);
    }
}