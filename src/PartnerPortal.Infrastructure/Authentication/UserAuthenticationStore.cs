using Microsoft.EntityFrameworkCore;
using PartnerPortal.Application.Authentication;
using PartnerPortal.Domain.Entities;
using PartnerPortal.Infrastructure.Persistence;

namespace PartnerPortal.Infrastructure.Authentication;

public sealed class UserAuthenticationStore(PortalDbContext db) : IUserAuthenticationStore
{
    public Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken) =>
        db.Users.Include(user => user.Partner).SingleOrDefaultAsync(user => user.Login == login, cancellationToken);

    public Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Include(user => user.Partner).SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken) => await db.SaveChangesAsync(cancellationToken);
}
