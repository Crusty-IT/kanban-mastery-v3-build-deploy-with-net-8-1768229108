using Microsoft.AspNetCore.Authorization;

namespace KanbanApp.Backend.Authorization;

public record BoardAccessRequirement(bool OwnerOnly) : IAuthorizationRequirement;
