using System.Security.Claims;
using ClaimsLab.Models;
using Microsoft.AspNetCore.Authorization;

namespace ClaimsLab.Authorization;

public class DocumentOwnerHandler: AuthorizationHandler<DocumentOwnerRequirement, Document>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocumentOwnerRequirement requirement, 
        Document resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if(context.User.Identity?.IsAuthenticated == true &&
        !string.IsNullOrEmpty(userId) &&
        resource.OwnerId == userId)
        {
            context.Succeed(requirement);
        }

        return  Task.CompletedTask;
    }
}