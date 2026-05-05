using Microsoft.EntityFrameworkCore;
using BankingApp.Models;

namespace BankingApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
}
