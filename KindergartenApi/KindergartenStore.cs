using KindergartenApi.Models;
using Microsoft.EntityFrameworkCore;

namespace KindergartenApi;

public sealed class KindergartenStore(DbContextOptions<KindergartenStore> options) : DbContext(options)
{
    internal static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    // Keep compound checks and writes together across requests in this local API.
    internal static object Gate { get; } = new();

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Child> Children => Set<Child>();
    public DbSet<UserAccount> Users => Set<UserAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Child>().HasOne<Group>().WithMany()
            .HasForeignKey(child => child.GroupId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserAccount>().HasKey(user => user.Username);
        modelBuilder.Entity<UserAccount>().HasData(
            new UserAccount("reader", "Reader", "AQAAAAIAAYagAAAAENEQWG70lwiRcLwgbwOIhyZC9reDH6iiEv4exunBJ7B7gGsVQnKsEaSk06DbgKzM3A=="),
            new UserAccount("admin", "Admin", "AQAAAAIAAYagAAAAEIrCN3rvrgPh9YARox9IKv9YR22cHyrPMjRO55YdfkuGmodBVQd0crZ0772rwQ42Mw=="));
    }
}
