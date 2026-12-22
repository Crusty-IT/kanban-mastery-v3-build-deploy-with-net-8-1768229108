using System.Security.Claims;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace KanbanApp.Backend.Endpoints;

public static class ProjectEndpoints
{
    public static void MapProjectEndpoints(this WebApplication app)
    {
        var projects = app.MapGroup("/api/projects").RequireAuthorization();

        projects.MapGet("/", async (ClaimsPrincipal user, IProjectService projectService) =>
            Results.Ok(await projectService.GetAllByUserAsync(user.GetUserId())));

        projects.MapPost("/", async (CreateProjectDto dto, ClaimsPrincipal user, IProjectService projectService) =>
        {
            var nameError = ValidateName(dto.Name);
            if (nameError != null) return Results.BadRequest(nameError);

            var project = await projectService.CreateAsync(dto, user.GetUserId());
            return Results.Created($"/api/projects/{project.Id}", project);
        });

        projects.MapGet("/{projectId}", async (int projectId, ClaimsPrincipal user, IProjectService projectService) =>
        {
            var project = await projectService.GetByIdAsync(projectId, user.GetUserId());
            return project == null ? Results.NotFound() : Results.Ok(project);
        });

        projects.MapPut("/{projectId}", async (int projectId, UpdateProjectDto dto, ClaimsPrincipal user,
            IProjectService projectService) =>
        {
            var nameError = ValidateName(dto.Name);
            if (nameError != null) return Results.BadRequest(nameError);

            var project = await projectService.UpdateAsync(projectId, dto, user.GetUserId());
            return project == null ? Results.NotFound() : Results.Ok(project);
        });

        projects.MapDelete("/{projectId}", async (int projectId, ClaimsPrincipal user, IProjectService projectService) =>
            await projectService.DeleteAsync(projectId, user.GetUserId()) ? Results.NoContent() : Results.NotFound());

        projects.MapPost("/{projectId}/cover", async (int projectId, IFormFile file, [FromQuery] string? position,
            ClaimsPrincipal user, IProjectService projectService) =>
        {
            var imageError = ImageUpload.Validate(file, position);
            if (imageError != null) return Results.BadRequest(imageError);

            var cover = await projectService.UpdateCoverAsync(
                projectId, user.GetUserId(), file, ImageUpload.PositionOrDefault(position));
            return cover == null ? Results.NotFound() : Results.Ok(cover);
        }).DisableAntiforgery();

        projects.MapDelete("/{projectId}/cover", async (int projectId, ClaimsPrincipal user, IProjectService projectService) =>
        {
            var cover = await projectService.UpdateCoverAsync(projectId, user.GetUserId(), null, null);
            return cover == null ? Results.NotFound() : Results.NoContent();
        });

        projects.MapGet("/{projectId}/members", async (int projectId, ClaimsPrincipal user, IProjectService projectService) =>
        {
            var members = await projectService.GetMembersAsync(projectId, user.GetUserId());
            return members == null ? Results.NotFound() : Results.Ok(members);
        });

        projects.MapPost("/{projectId}/members", async (int projectId, InviteMemberDto dto, ClaimsPrincipal user,
            IProjectService projectService) =>
            await projectService.AddMemberAsync(projectId, dto.Email, user.GetUserId()) switch
            {
                InviteResult.NotFound => Results.NotFound(),
                InviteResult.UserNotFound => Results.BadRequest(new { message = "User not found" }),
                InviteResult.SelfInvite => Results.BadRequest(new { message = "Cannot invite yourself" }),
                InviteResult.AlreadyMember => Results.BadRequest(new { message = "User is already a member" }),
                _ => Results.Ok(new { message = "Member invited successfully" })
            });

        projects.MapDelete("/{projectId}/members/{memberId}", async (int projectId, string memberId, ClaimsPrincipal user,
            IProjectService projectService) =>
            await projectService.RemoveMemberAsync(projectId, memberId, user.GetUserId())
                ? Results.NoContent()
                : Results.NotFound());
    }

    private static string? ValidateName(string? name) => RequestValidation.RequiredText(name, "Project name", 100);
}
