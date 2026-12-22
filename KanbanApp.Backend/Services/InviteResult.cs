namespace KanbanApp.Backend.Services;

public enum InviteResult
{
    Invited,
    NotFound,
    UserNotFound,
    SelfInvite,
    AlreadyMember
}
