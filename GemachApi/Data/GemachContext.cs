using System;
using System.Collections.Generic;
using GemachApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Data;

public partial class GemachContext : DbContext
{
    public GemachContext(DbContextOptions<GemachContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ActivityLog> ActivityLogs { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<Loan> Loans { get; set; }

    public virtual DbSet<LoanItem> LoanItems { get; set; }

    public virtual DbSet<Member> Members { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.HasKey(e => e.LogId);

            entity.ToTable("ActivityLog");

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Details).HasMaxLength(400);
            entity.Property(e => e.EventType).HasMaxLength(50);

            entity.HasOne(d => d.Loan).WithMany(p => p.ActivityLogs)
                .HasForeignKey(d => d.LoanId)
                .HasConstraintName("FK_ActivityLog_Loans");
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.DepositPerUnit).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
        });

        modelBuilder.Entity<Loan>(entity =>
        {
            entity.Property(e => e.DepositPaid).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.LoanDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.ReturnedAt).HasPrecision(0);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Active");

            entity.HasOne(d => d.Member).WithMany(p => p.Loans)
                .HasForeignKey(d => d.MemberId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Loans_Members");
        });

        modelBuilder.Entity<LoanItem>(entity =>
        {
            entity.HasKey(e => new { e.LoanId, e.ItemId });

            entity.HasOne(d => d.Item).WithMany(p => p.LoanItems)
                .HasForeignKey(d => d.ItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LoanItems_Items");

            entity.HasOne(d => d.Loan).WithMany(p => p.LoanItems)
                .HasForeignKey(d => d.LoanId)
                .HasConstraintName("FK_LoanItems_Loans");
        });

        modelBuilder.Entity<Member>(entity =>
        {
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.Phone)
                .HasMaxLength(20)
                .IsUnicode(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
