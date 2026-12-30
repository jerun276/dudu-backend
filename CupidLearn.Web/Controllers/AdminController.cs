using System.Net.Http.Json;
using CupidLearn.Web.Models;
using CupidLearn.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CupidLearn.Web.Controllers;

[Authorize(Roles = "ADMIN")]
public class AdminController(ApiClient apiClient) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var vm = new AdminDashboardViewModel();

        try
        {
            var client = apiClient.CreateAuthenticatedClient();

            var usersTask = client.GetAsync("/api/admin/users?limit=5", ct);
            var levelsTask = client.GetAsync("/api/content/levels", ct);
            var typesTask = client.GetAsync("/api/content/activity-types", ct);

            await Task.WhenAll(usersTask, levelsTask, typesTask);

            using var usersResp = await usersTask;
            if (usersResp.IsSuccessStatusCode)
            {
                var usersPayload = await usersResp.Content.ReadFromJsonAsync<AdminUsersPayload>(cancellationToken: ct);
                if (usersPayload != null)
                {
                    vm.TotalUsers = usersPayload.Total;
                    vm.RecentUsers = usersPayload.Items.Select(u => new DashboardUserRow
                    {
                        UserId = u.UserId,
                        Email = u.Email,
                        FullName = u.FullName,
                        Role = u.Role.Trim().ToUpperInvariant(),
                        CreatedAt = u.CreatedAt
                    }).ToList();
                }
            }

            using var levelsResp = await levelsTask;
            if (levelsResp.IsSuccessStatusCode)
            {
                var levels = await levelsResp.Content.ReadFromJsonAsync<List<LevelItem>>(cancellationToken: ct) ?? [];
                vm.TotalLevels = levels.Count;
                vm.Languages = levels
                    .Select(l => l.Language?.Trim().ToLowerInvariant())
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .Distinct()
                    .OrderBy(l => l)
                    .Cast<string>()
                    .ToList();
            }

            using var typesResp = await typesTask;
            if (typesResp.IsSuccessStatusCode)
            {
                var types = await typesResp.Content.ReadFromJsonAsync<List<ActivityTypeItem>>(cancellationToken: ct) ?? [];
                vm.TotalActivityTypes = types.Count;
            }
        }
        catch (Exception ex)
        {
            vm.Error = $"Unable to load live dashboard metrics: {ex.Message}";
        }

        return View(vm);
    }

    private sealed record AdminUsersPayload(int Total, List<AdminUserItem> Items);
    private sealed record AdminUserItem(Guid UserId, string Email, string? PhoneNumber, string Role, string? FullName, DateTimeOffset CreatedAt);
    private sealed record LevelItem(Guid Id, string? Language, string Name);
    private sealed record ActivityTypeItem(Guid Id, string Key, string DisplayName);
}
