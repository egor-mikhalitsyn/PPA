using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Organizations;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Organizations;

public sealed class OrganizationService(PortalDbContext db, IOrganizationContext organization, ICurrentActor actor,
    IUserPasswordService passwords, IServiceScopeFactory scopes, TimeProvider clock) : IOrganizationService
{
    public async Task<RegisteredOrganizationDto> RegisterAsync(RegisterOrganizationRequest request, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<OrganizationContext>();
        var registrationDb = scope.ServiceProvider.GetRequiredService<PortalDbContext>();
        await using var transaction = await registrationDb.Database.BeginTransactionAsync(ct);
        var company = new Organization { Slug = request.Slug, Name = request.CompanyName.Trim(), CreatedAt = clock.GetUtcNow().UtcDateTime };
        registrationDb.Organizations.Add(company);
        try { await registrationDb.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new PortalConflictException("Этот адрес компании уже занят."); }
        // Only the global organization row has been read/written in this fresh scope.
        context.Select(company.Id);
        var owner = new User { Login = request.Login.Trim().ToLowerInvariant(), Role = UserRole.Admin };
        owner.PasswordHash = passwords.Hash(owner, request.Password);
        registrationDb.Users.Add(owner);
        registrationDb.ProgramSettings.Add(new() { Id = 1, CompanyName = company.Name, Name = (company.Name.Length > 65 ? company.Name[..65] : company.Name) + " — партнёрам" });
        await registrationDb.SaveChangesAsync(ct);
        company.OwnerUserId = owner.Id;
        registrationDb.AdminAudits.Add(new() { ActorUserId = owner.Id, Action = "Organization.Registered", TargetType = "Organization", TargetId = company.Id, OccurredAt = clock.GetUtcNow().UtcDateTime });
        await registrationDb.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return new(company.Slug);
    }
    public async Task<OrganizationDto> CurrentAsync(CancellationToken ct)
    {
        var company = await db.Organizations.AsNoTracking().SingleAsync(o => o.Id == organization.Id, ct);
        return new(company.Id, company.Slug, company.Name, company.OwnerUserId == actor.UserId);
    }
    private async Task<Organization> RequireOwnerAsync(CancellationToken ct)
    {
        var company = await db.Organizations.SingleAsync(o => o.Id == organization.Id, ct);
        if (company.OwnerUserId != actor.UserId) throw new PortalForbiddenException("Управлять сотрудниками может владелец компании.");
        return company;
    }
    public async Task<OrganizationMemberDto[]> MembersAsync(CancellationToken ct)
    {
        var company = await CurrentAsync(ct);
        return await db.Users.AsNoTracking().Where(u => u.Role == UserRole.Admin).OrderBy(u => u.Login)
            .Select(u => new OrganizationMemberDto(u.Id, u.Login, u.IsActive, u.Id == (db.Organizations.Where(o => o.Id == organization.Id).Select(o => o.OwnerUserId).FirstOrDefault()))).ToArrayAsync(ct);
    }
    public async Task<CreatedInvitationDto> InviteAsync(CancellationToken ct)
    {
        await RequireOwnerAsync(ct);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var expiresAt = clock.GetUtcNow().AddDays(2).UtcDateTime;
        db.OrganizationInvitations.Add(new() { TokenHash = Hash(token), ExpiresAt = expiresAt, CreatedByUserId = actor.UserId!.Value });
        await db.SaveChangesAsync(ct); return new(token, expiresAt);
    }
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public async Task AcceptAsync(AcceptInvitationRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({748301}, {organization.Id})", ct);
        var hash = Hash(request.Token);
        var invite = await db.OrganizationInvitations.SingleOrDefaultAsync(i => i.TokenHash == hash && i.UsedAt == null && i.ExpiresAt > clock.GetUtcNow().UtcDateTime, ct)
            ?? throw new PortalNotFoundException("Приглашение недействительно, уже использовано или истекло.");
        var login = request.Login.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Login == login, ct)) throw new PortalConflictException("Этот логин уже используется в компании.");
        if (invite.PartnerId is { } partnerId && !await db.Partners.AnyAsync(p => p.Id == partnerId && p.IsActive, ct))
            throw new PortalNotFoundException("Партнёр недоступен.");
        var member = new User { Login = login, Role = invite.PartnerId.HasValue ? UserRole.Partner : UserRole.Admin, PartnerId = invite.PartnerId };
        member.PasswordHash = passwords.Hash(member, request.Password);
        db.Users.Add(member); invite.UsedAt = clock.GetUtcNow().UtcDateTime;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new PortalConflictException("Этот логин уже используется в компании."); }
        db.AdminAudits.Add(new() { ActorUserId = member.Id, Action = "Organization.MemberJoined", TargetId = member.Id, TargetType = "User", OccurredAt = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
    }
    public async Task SetMemberActiveAsync(int id, bool active, CancellationToken ct)
    {
        var company = await RequireOwnerAsync(ct);
        if (company.OwnerUserId == id) throw new PortalConflictException("Владелец компании сохраняет активный доступ.");
        var member = await db.Users.SingleOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Admin, ct)
            ?? throw new PortalNotFoundException("Сотрудник не найден.");
        if (member.IsActive == active) return;
        member.IsActive = active; member.SessionVersion++;
        db.AdminAudits.Add(new() { ActorUserId = actor.UserId, Action = active ? "Organization.MemberActivated" : "Organization.MemberDeactivated", TargetId = id, TargetType = "User", OccurredAt = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct);
    }
}
