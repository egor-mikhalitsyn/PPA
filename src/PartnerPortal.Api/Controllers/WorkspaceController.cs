using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartnerPortal.Api.Authentication;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Workspace;

namespace PartnerPortal.Api.Controllers;

[ApiController, Authorize(Policy = "Partner"), Route("api/workspace")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class WorkspaceController(IWorkspaceService workspace) : ControllerBase
{
    private CurrentUserDto Account => (CurrentUserDto)HttpContext.Items[PortalCookieEvents.AccountItem]!;
    private int PartnerId => Account.PartnerId!.Value;
    [HttpGet("manager")] public Task<ManagerDto?> Manager(CancellationToken ct) => workspace.ManagerAsync(PartnerId, ct);
    [HttpGet("questions")] public Task<QuestionDto[]> Questions(CancellationToken ct) => workspace.QuestionsAsync(PartnerId, ct);
    [HttpPost("questions")] public Task<QuestionDto> Question(QuestionRequest request, CancellationToken ct) => workspace.QuestionAsync(PartnerId, request, ct);
    [HttpGet("rewards")] public Task<FinanceDto> Finance(CancellationToken ct) => workspace.FinanceAsync(PartnerId, ct);
    [HttpGet("history/{leadId:long:min(1)}")] public Task<HistoryDto[]> History(long leadId, CancellationToken ct) => workspace.HistoryAsync(PartnerId, leadId, ct);
    [HttpGet("notifications")] public Task<NotificationsDto> Notifications(CancellationToken ct) => workspace.NotificationsAsync(PartnerId, ct);
    [HttpPut("notifications/{id:long:min(1)}/read")] public async Task<IActionResult> Read(long id, CancellationToken ct) { await workspace.ReadNotificationAsync(PartnerId, id, ct); return NoContent(); }
    [HttpGet("progress")] public Task<ProgressDto[]> Progress(CancellationToken ct) => workspace.ProgressAsync(Account.Id, ct);
    [HttpPut("progress/{id:int:min(1)}")] public async Task<IActionResult> Mark(int id, CancellationToken ct) { await workspace.MarkReadAsync(Account.Id, id, true, ct); return NoContent(); }
    [HttpDelete("progress/{id:int:min(1)}")] public async Task<IActionResult> Unmark(int id, CancellationToken ct) { await workspace.MarkReadAsync(Account.Id, id, false, ct); return NoContent(); }
    [HttpGet("resources")] public Task<ResourceDto[]> Resources(CancellationToken ct) => workspace.ResourcesAsync(false, ct);
}

[ApiController, Authorize(Policy = "Admin"), Route("api/admin/workspace")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminWorkspaceController(IWorkspaceService workspace) : ControllerBase
{
    [HttpPost("resources/seed")] public async Task<object> SeedResources([FromServices] PartnerPortal.Infrastructure.Persistence.PortalDbContext db, CancellationToken ct) =>
        new { added = await PartnerPortal.Infrastructure.Workspace.ClientResourceSeed.ApplyAsync(db, ct) };
    [HttpGet("{partnerId:int:min(1)}/manager")] public Task<ManagerDto?> Manager(int partnerId, CancellationToken ct) => workspace.ManagerAsync(partnerId, ct);
    [HttpPut("{partnerId:int:min(1)}/manager")] public Task<ManagerDto> SaveManager(int partnerId, ManagerRequest request, CancellationToken ct) => workspace.SaveManagerAsync(partnerId, request, ct);
    [HttpGet("questions")] public Task<QuestionDto[]> Questions([FromQuery] int? partnerId, CancellationToken ct) => workspace.QuestionsAsync(partnerId, ct);
    [HttpPut("questions/{id:int:min(1)}")] public Task<QuestionDto> Answer(int id, AnswerRequest request, CancellationToken ct) => workspace.AnswerAsync(id, request, ct);
    [HttpGet("{partnerId:int:min(1)}/rewards")] public Task<FinanceDto> Finance(int partnerId, CancellationToken ct) => workspace.FinanceAsync(partnerId, ct);
    [HttpPost("{partnerId:int:min(1)}/terms")] public Task<TermsDto> Terms(int partnerId, TermsRequest request, CancellationToken ct) => workspace.AddTermsAsync(partnerId, request, ct);
    [HttpPut("{partnerId:int:min(1)}/rewards/{id:int:min(1)}")] public async Task<IActionResult> Transition(int partnerId, int id, RewardTransitionRequest request, CancellationToken ct) { await workspace.TransitionRewardAsync(partnerId, id, request, ct); return NoContent(); }
    [HttpGet("{partnerId:int:min(1)}/history/{leadId:long:min(1)}")] public Task<HistoryDto[]> History(int partnerId, long leadId, CancellationToken ct) => workspace.HistoryAsync(partnerId, leadId, ct);
    [HttpGet("resources")] public Task<ResourceDto[]> Resources(CancellationToken ct) => workspace.ResourcesAsync(true, ct);
    [HttpPost("resources")] public Task<ResourceDto> CreateResource(ResourceRequest request, CancellationToken ct) => workspace.SaveResourceAsync(null, request, ct);
    [HttpPut("resources/{id:int:min(1)}")] public Task<ResourceDto> UpdateResource(int id, ResourceRequest request, CancellationToken ct) => workspace.SaveResourceAsync(id, request, ct);
}

[ApiController, AllowAnonymous, Route("api/public/materials")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PublicResourcesController(IWorkspaceService workspace) : ControllerBase
{
    [HttpGet("{key:length(32)}")] public async Task<object> Get(string key, CancellationToken ct)
    { var r = await workspace.ResourceAsync(key, ct); return new { r.Title, r.Summary, r.Body, r.Service, r.SourceUrl, r.UpdatedAt }; }
}
