using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.Errors;
using PartnerPortal.Application.Partners;
using PartnerPortal.Domain.Entities;

namespace PartnerPortal.Infrastructure.Partners;

public sealed partial class PartnerAdminService
{
    public async Task<PartnerContactDto[]> ContactsAsync(int id, CancellationToken ct)
    {
        await GetPartnerAsync(id, ct, false);
        return (await db.PartnerContacts.AsNoTracking().Where(c => c.PartnerId == id)
            .OrderBy(c => c.IsArchived).ThenBy(c => c.Id).ToArrayAsync(ct)).Select(ContactDto).ToArray();
    }

    public async Task<PartnerContactDto> SaveContactAsync(int id, int? contactId, PartnerContactRequest request, CancellationToken ct)
    {
        await GetPartnerAsync(id, ct, false);
        if (string.IsNullOrWhiteSpace(request.Name)) throw new PortalConflictException("Укажите имя контакта.");
        var contact = contactId.HasValue
            ? await db.PartnerContacts.SingleOrDefaultAsync(c => c.Id == contactId && c.PartnerId == id, ct)
                ?? throw new PortalNotFoundException("Контакт не найден.")
            : new PartnerContact { PartnerId = id };
        if (contact.Revision != request.Revision) throw new PortalConflictException("Контакт уже изменён. Обновите список перед сохранением.");
        contact.Name = request.Name.Trim(); contact.Position = Optional(request.Position);
        contact.Phone = Optional(request.Phone); contact.Email = Optional(request.Email);
        contact.IsArchived = request.IsArchived; contact.Revision++;
        if (!contactId.HasValue) db.PartnerContacts.Add(contact);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await SaveAsync(ct);
            db.AdminAudits.Add(new AdminAudit { Action = contactId.HasValue ? "Partner.ContactUpdated" : "Partner.ContactCreated",
                TargetType = "PartnerContact", TargetId = contact.Id, ActorUserId = actor?.UserId, OccurredAt = DateTime.UtcNow });
            await SaveAsync(ct); await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { throw new PortalConflictException("Контакт уже изменён. Обновите список перед сохранением."); }
        return ContactDto(contact);
    }

    public Task<PartnerMemberDto[]> ManagerCandidatesAsync(CancellationToken ct) =>
        db.Users.AsNoTracking().Where(u => u.Role == UserRole.Admin && u.IsActive).OrderBy(u => u.Login)
            .Select(u => new PartnerMemberDto(u.Id, u.Login, u.IsActive)).ToArrayAsync(ct);

    public async Task<PartnerAssignmentDto> AssignmentAsync(int id, CancellationToken ct)
    {
        var partner = await GetPartnerAsync(id, ct, false);
        var manager = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == partner.ManagerUserId, ct);
        var changes = await db.PartnerManagerChanges.AsNoTracking().Where(c => c.PartnerId == id).OrderByDescending(c => c.Id)
            .Select(c => new PartnerManagerChangeDto(c.Id, c.PreviousUserId, c.PreviousLogin,
                c.NewUserId, c.NewLogin, c.ActorUserId, c.ActorLogin, c.CreatedAt)).ToArrayAsync(ct);
        return new(partner.ManagerUserId, manager?.Login, manager?.IsActive, partner.ManagerRevision, changes);
    }

    public async Task<PartnerAssignmentDto> AssignAsync(int id, PartnerAssignmentRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Serialize changes to this partner. The revision also rejects stale editor submissions.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({748302}, {id})", ct);
        var partner = await GetPartnerAsync(id, ct);
        if (partner.ManagerRevision != request.Revision) throw new PortalConflictException("Ответственный уже изменён. Обновите данные перед сохранением.");
        var manager = request.UserId.HasValue
            ? await db.Users.SingleOrDefaultAsync(u => u.Id == request.UserId && u.Role == UserRole.Admin && u.IsActive, ct)
                ?? throw new PortalNotFoundException("Активный сотрудник не найден.")
            : null;
        if (partner.ManagerUserId == request.UserId) return await AssignmentAsync(id, ct);
        var authorId = actor?.UserId;
        var author = await db.Users.SingleOrDefaultAsync(u => u.Id == authorId && u.Role == UserRole.Admin && u.IsActive, ct)
            ?? throw new PortalConflictException("Автор изменения не определён.");
        var previous = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == partner.ManagerUserId, ct);
        db.PartnerManagerChanges.Add(new PartnerManagerChange { PartnerId = id,
            PreviousUserId = previous?.Id, PreviousLogin = previous?.Login, NewUserId = manager?.Id,
            NewLogin = manager?.Login, ActorUserId = author.Id, ActorLogin = author.Login });
        partner.ManagerUserId = manager?.Id; partner.ManagerRevision++;
        Audit("Partner.ManagerAssigned", id);
        try { await SaveAsync(ct); await tx.CommitAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new PortalConflictException("Ответственный уже изменён. Обновите данные перед сохранением."); }
        return await AssignmentAsync(id, ct);
    }

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static PartnerContactDto ContactDto(PartnerContact c) => new(c.Id, c.Name, c.Position, c.Phone, c.Email, c.IsArchived, c.Revision);
}
