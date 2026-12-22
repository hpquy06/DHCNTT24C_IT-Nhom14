using LabDesk.Application.Interfaces;
using LabDesk.Domain.Entities;
using LabDesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabDesk.Infrastructure.Repositories;

public class EfUserRepository : IUserRepository
{
    private readonly LabDeskDbContext _context;

    public EfUserRepository(LabDeskDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsByUsernameAsync(string username)
    {
        return await _context.Users
            .AnyAsync(u => u.Username == username);
    }
}
