using Microsoft.EntityFrameworkCore;
using FinanceAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace FinanceAPI.Data;

/// <summary>
/// AppDbContext is the EF Core DbContext — think of it as the "bridge" between your C# objects and the database.
/// 
/// Key concepts:
/// - DbSet<T> represents a table in the database
/// - When you query/add/update entities, you work through the context
/// - SaveChangesAsync() persists changes to the DB (like a transaction commit)
/// </summary>
public class AppDbContext : IdentityDbContext<User, IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    
    /// <summary>
    /// DbSet<Order> maps to the "orders" table
    /// You query via _context.Orders.ToListAsync(), add via _context.Orders.Add(...), etc.
    /// </summary>
    public DbSet<Order> Orders => Set<Order>();
    
    /// <summary>
    /// DbSet<OrderItem> maps to the "order_items" table
    /// </summary>
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    /// <summary>
    /// OnModelCreating: Configure table names, relationships, constraints, indexes
    /// Similar to Hibernate annotations (@Table, @OneToMany) or JPA XML config in Java
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure Order table
        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(o => o.Id);
            
            // One Order has Many OrderItems
            // Cascading delete: if order deleted, its items are deleted too
            entity.HasMany(o => o.Items)
                  .WithOne()
                  .HasForeignKey(oi => oi.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            // Indexes for common queries
            entity.HasIndex(o => o.AccountId);
            entity.HasIndex(o => o.Status);
        });

        // Configure OrderItem table
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(oi => oi.Id);
            entity.HasIndex(oi => oi.SecuritySymbol);
        });

        base.OnModelCreating(modelBuilder);
    }
}
