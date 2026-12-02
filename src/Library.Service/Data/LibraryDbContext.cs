using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Library.Service.Data;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    // UTC ticks compare in SQL on both SQLite and PostgreSQL. DateTimeOffset itself does not translate on SQLite.
    private static readonly ValueConverter<DateTimeOffset, long> UtcTicks = new(
        value => value.UtcTicks,
        ticks => new DateTimeOffset(ticks, TimeSpan.Zero));

    private static readonly ValueConverter<DateTimeOffset?, long?> NullableUtcTicks = new(
        value => value.HasValue ? value.Value.UtcTicks : null,
        ticks => ticks.HasValue ? new DateTimeOffset(ticks.Value, TimeSpan.Zero) : null);
    public DbSet<Book> Books => Set<Book>();

    public DbSet<Borrower> Borrowers => Set<Borrower>();

    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(entity =>
        {
            entity.ToTable("books", table =>
            {
                table.HasCheckConstraint("ck_books_page_count_non_negative", "page_count >= 0");
            });
            entity.Property(book => book.Title).HasMaxLength(300).IsRequired();
            entity.Property(book => book.Author).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<Borrower>(entity =>
        {
            entity.ToTable("borrowers");
            entity.Property(borrower => borrower.Name).HasMaxLength(200).IsRequired();
            entity.Property(borrower => borrower.Email).HasMaxLength(320).IsRequired();
            entity.HasIndex(borrower => borrower.Email).IsUnique();
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.ToTable("loans");
            entity.HasOne(loan => loan.Book)
                .WithMany(book => book.Loans)
                .HasForeignKey(loan => loan.BookId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(loan => loan.Borrower)
                .WithMany(borrower => borrower.Loans)
                .HasForeignKey(loan => loan.BorrowerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.Property(loan => loan.BorrowedAt).HasConversion(UtcTicks);
            entity.Property(loan => loan.ReturnedAt).HasConversion(NullableUtcTicks);
            entity.HasIndex(loan => loan.BorrowedAt);
            entity.HasIndex(loan => new { loan.BookId, loan.BorrowerId });
        });
    }
}
