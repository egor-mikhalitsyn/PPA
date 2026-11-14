using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Partners;

public sealed partial class PartnerAdminService(
    PortalDbContext db, IUserPasswordService passwords, ILogger<PartnerAdminService> logger, ICurrentActor? actor = null) : IPartnerAdminService
{
    public async Task<PartnerMemberDto[]> MembersAsync(int id, CancellationToken ct)
    {
        var partner = await GetPartnerAsync(id, ct, false);
        return partner.Users.OrderBy(u => u.Id).Select(u => new PartnerMemberDto(u.Id, u.Login, u.IsActive)).ToArray();
    }

    public async Task<PartnerPortal.Application.Organizations.CreatedInvitationDto> InviteAsync(int id, CancellationToken ct)
    {
        var partner = await GetPartnerAsync(id, ct);
        if (!partner.IsActive) throw new PortalConflictException("Сначала активируйте партнёра.");
        var token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var expires = DateTime.UtcNow.AddDays(2);
        db.OrganizationInvitations.Add(new OrganizationInvitation
        {
            PartnerId = id, CreatedByUserId = actor?.UserId ?? throw new PortalConflictException("Пользователь не определён."),
            ExpiresAt = expires,
            TokenHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)))
        });
        Audit("Partner.Invited", id);
        await SaveAsync(ct);
        return new(token, expires);
    }

    public async Task SetMemberActiveAsync(int id, int userId, bool active, CancellationToken ct)
    {
        var partner = await GetPartnerAsync(id, ct);
        var user = partner.Users.SingleOrDefault(u => u.Id == userId && u.Role == UserRole.Partner)
            ?? throw new PortalNotFoundException("Представитель не найден.");
        if (active && !partner.IsActive) throw new PortalConflictException("Сначала активируйте партнёра.");
        if (user.IsActive == active) return;
        user.IsActive = active;
        user.SessionVersion++;
        db.AdminAudits.Add(new AdminAudit { Action = active ? "Partner.MemberActivated" : "Partner.MemberRevoked",
            TargetId = userId, TargetType = "User", ActorUserId = actor?.UserId, OccurredAt = DateTime.UtcNow });
        await SaveAsync(ct);
    }
    public async Task<PagedResult<PartnerAdminDto>> ListAsync(PartnerListQuery query, CancellationToken cancellationToken)
    {
        var partners = db.Partners.AsNoTracking().AsQueryable();
        if (query.IsActive is { } active) partners = partners.Where(p => p.IsActive == active);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            partners = partners.Where(p => p.Name.ToLower().Contains(search)
                || p.AmoPartnerIdentifier.ToLower().Contains(search)
                || p.Users.Any(u => u.Login.Contains(search)));
        }
        var total = await partners.CountAsync(cancellationToken);
        var offset = ((long)query.Page - 1) * query.PageSize;
        // A page beyond the available range is valid and must not overflow SQL Skip(int).
        if (offset >= total) return new PagedResult<PartnerAdminDto>([], total, query.Page, query.PageSize);
        var items = await partners.Include(p => p.Users).OrderBy(p => p.Id)
            .Skip((int)offset).Take(query.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<PartnerAdminDto>(items.Select(ToDto).ToArray(), total, query.Page, query.PageSize);
    }

    public async Task<PartnerAdminDto> GetAsync(int id, CancellationToken cancellationToken) =>
        ToDto(await GetPartnerAsync(id, cancellationToken, tracking: false));

    public async Task<PartnerAdminDto> CreateAsync(CreatePartnerRequest request, CancellationToken cancellationToken)
    {
        ValidateClassification(request);
        var login = NormalizeLogin(request.Login);
        var identifier = request.AmoPartnerIdentifier.Trim();
        var tag = NormalizeTag(request.AmoTag);
        await CheckUniqueAsync(login, identifier, tag, null, null, cancellationToken);
        var partner = new Partner { Name = request.Name.Trim(), AmoPartnerIdentifier = identifier, AmoTag = tag };
        ApplyClassification(partner, request);
        var user = new User { Login = login, Role = UserRole.Partner, Partner = partner };
        user.PasswordHash = passwords.Hash(user, request.Password);
        partner.Users.Add(user);
        db.Partners.Add(partner);
        // EF wraps both inserts in one transaction, including unique/FK checks.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await SaveAsync(cancellationToken);
        Audit("Создание партнёра", partner.Id);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Partner {PartnerId} created with user {UserId}", partner.Id, user.Id);
        return ToDto(partner);
    }

    public async Task<PartnerAdminDto> UpdateAsync(int id, UpdatePartnerRequest request, CancellationToken cancellationToken)
    {
        var partner = await GetPartnerAsync(id, cancellationToken);
        var user = GetManagedUser(partner);
        ValidateClassification(request);
        var login = NormalizeLogin(request.Login);
        var identifier = request.AmoPartnerIdentifier.Trim();
        var tag = NormalizeTag(request.AmoTag);
        await CheckUniqueAsync(login, identifier, tag, partner.Id, user.Id, cancellationToken);
        ApplyClassification(partner, request);
        partner.Name = request.Name.Trim();
        partner.AmoPartnerIdentifier = identifier;
        partner.AmoTag = tag;
        user.Login = login;
        Audit("Изменение партнёра", id);
        // Editing never reactivates a deactivated account or replaces its password/role.
        await SaveAsync(cancellationToken);
        logger.LogInformation("Partner {PartnerId} updated", partner.Id);
        return ToDto(partner);
    }

    public async Task ResetPasswordAsync(int id, ResetPartnerPasswordRequest request, CancellationToken cancellationToken)
    {
        var partner = await GetPartnerAsync(id, cancellationToken);
        var user = GetManagedUser(partner);
        user.PasswordHash = passwords.Hash(user, request.Password);
        Audit("Сброс пароля", id);
        await SaveAsync(cancellationToken);
        logger.LogInformation("Password reset for partner {PartnerId}, user {UserId}", partner.Id, user.Id);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var partner = await GetPartnerAsync(id, cancellationToken);
        partner.IsActive = false;
        foreach (var user in partner.Users) { user.IsActive = false; user.SessionVersion++; }
        Audit("Деактивация партнёра", id);
        await SaveAsync(cancellationToken);
        logger.LogInformation("Partner {PartnerId} deactivated", partner.Id);
    }

    public async Task ActivateAsync(int id, CancellationToken cancellationToken)
    {
        var partner = await GetPartnerAsync(id, cancellationToken);
        var user = GetManagedUser(partner);
        if (partner.IsActive && user.IsActive) return;
        partner.IsActive = true; user.IsActive = true; user.SessionVersion++;
        Audit("Активация партнёра", id);
        await SaveAsync(cancellationToken);
    }

    private void Audit(string action, int id) => db.AdminAudits.Add(new AdminAudit
    { Action = action, TargetId = id, TargetType = "Partner", ActorUserId = actor?.UserId, OccurredAt = DateTime.UtcNow });

    private async Task<Partner> GetPartnerAsync(int id, CancellationToken cancellationToken, bool tracking = true)
    {
        var query = db.Partners.Include(p => p.Users).AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return await query.SingleOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new PortalNotFoundException("Partner was not found.");
    }

    private async Task CheckUniqueAsync(string login, string identifier, string? tag,
        int? partnerId, int? userId, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(u => u.Login == login && (userId == null || u.Id != userId), cancellationToken))
            throw new PortalConflictException("Login is already in use.");
        if (await db.Partners.AnyAsync(p => p.AmoPartnerIdentifier == identifier && (partnerId == null || p.Id != partnerId), cancellationToken))
            throw new PortalConflictException("amoCRM partner identifier is already in use.");
        if (tag is not null && await db.Partners.AnyAsync(p => p.AmoTag == tag && (partnerId == null || p.Id != partnerId), cancellationToken))
            throw new PortalConflictException("amoCRM partner tag is already in use.");
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            throw new PortalConflictException("Запись уже изменена. Обновите данные и повторите сохранение.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Also handle concurrent requests that pass the pre-check simultaneously.
            throw new PortalConflictException("Login, amoCRM partner identifier or tag is already in use.");
        }
    }

    // The original account remains the primary account for legacy identity/password endpoints.
    private static User GetManagedUser(Partner partner) => partner.Users.Where(u => u.Role == UserRole.Partner).OrderBy(u => u.Id).FirstOrDefault()
        ?? throw new PortalConflictException("У партнёра отсутствует основная учётная запись.");

    private static PartnerAdminDto ToDto(Partner partner)
    {
        var user = partner.Users.OrderBy(u => u.Id).FirstOrDefault();
        return new PartnerAdminDto(partner.Id, partner.Name, partner.AmoPartnerIdentifier, partner.AmoTag,
            user?.Login, partner.IsActive, user?.IsActive, partner.CreatedAt, partner.UpdatedAt, partner.PartnerType, partner.Category, partner.Segment, partner.CooperationModels);
    }

    private static void ValidateClassification(UpdatePartnerRequest request)
    {
        if (request.CooperationModels is null || request.CooperationModels.Length > 4 ||
            request.CooperationModels.Any(m => m is not ("Referrals" or "Products" or "Resale" or "Audience")) ||
            request.CooperationModels.Distinct().Count() != request.CooperationModels.Length)
            throw new PortalConflictException("Выберите неповторяющиеся модели сотрудничества из списка.");
    }

    private static void ApplyClassification(Partner partner, UpdatePartnerRequest request)
    {
        partner.PartnerType = request.PartnerType;
        partner.Category = request.Category;
        partner.Segment = request.Segment;
        partner.CooperationModels = request.CooperationModels.ToArray();
    }

    private static string NormalizeLogin(string login) => login.Trim().ToLowerInvariant();
    private static string? NormalizeTag(string? tag) => string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();
}
