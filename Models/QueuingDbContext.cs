using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Queuing.Models;

public partial class QueuingDbContext : DbContext
{
    public QueuingDbContext()
    {
    }

    public QueuingDbContext(DbContextOptions<QueuingDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Queue> Queues { get; set; }

    public virtual DbSet<SeriesCounter> SeriesCounters { get; set; }

    public virtual DbSet<Setting> Settings { get; set; }

    public virtual DbSet<Terminal> Terminals { get; set; }

    public virtual DbSet<TerminalType> TerminalTypes { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<DepartmentProcess> DepartmentProcesses { get; set; }

    public virtual DbSet<QueueProcess> QueueProcesses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pgagent", "pgagent");

        modelBuilder.Entity<Queue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Queue_pkey");

            entity.Property(e => e.Id).UseIdentityAlwaysColumn();

            entity.HasOne(d => d.SkippedByTerminal).WithMany(p => p.QueueSkippedByTerminals)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("Queue_SkippedTerminal");

            entity.HasOne(d => d.Terminal).WithMany(p => p.QueueTerminals)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("Queue_Teminal");

            entity.HasOne(d => d.TerminalType).WithMany(p => p.Queues).HasConstraintName("Queue_TerminalTypeId_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Queues).HasConstraintName("Queue_UserId_fkey");

            entity.HasOne(d => d.Department).WithMany(p => p.Queues).OnDelete(DeleteBehavior.SetNull).HasConstraintName("Queue_DepartmentId_fkey");
        });

        modelBuilder.Entity<SeriesCounter>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("SeriesCounter_pkey");

            entity.Property(e => e.Id).UseIdentityAlwaysColumn();

            entity.HasOne(d => d.TerminalType).WithMany(p => p.SeriesCounters)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("SeriesCounter_TerminalTypeId_fkey");
        });

        modelBuilder.Entity<Setting>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Settings_pkey");
        });

        modelBuilder.Entity<Terminal>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Terminal_pkey");

            entity.HasOne(d => d.TerminalType).WithMany(p => p.Terminals)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Terminal_TerminalTypeId_fkey");
        });

        modelBuilder.Entity<TerminalType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("TerminalTypes_pkey");

            entity.HasOne<Department>(e => e.Department)
                  .WithMany(d => d.TerminalTypes)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.SetNull)
                  .HasConstraintName("TerminalType_DepartmentId_fkey");
        });


        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Users_pkey");

            entity.HasOne(d => d.Terminal).WithMany(p => p.Users).HasConstraintName("Users_TerminalId_fkey");

            entity.HasOne(d => d.Department).WithMany(p => p.Users)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("Users_DepartmentId_fkey");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("Department_pkey");
        });

        modelBuilder.Entity<DepartmentProcess>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("DepartmentProcess_pkey");
            entity.HasOne(e => e.Department).WithMany()
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("DepartmentProcess_DepartmentId_fkey");
            entity.HasOne(e => e.TerminalType).WithMany()
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("DepartmentProcess_TerminalTypeId_fkey");
        });

        modelBuilder.Entity<QueueProcess>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("QueueProcess_pkey");
            entity.HasOne(e => e.Queue).WithMany(q => q.QueueProcesses)
                  .OnDelete(DeleteBehavior.Cascade)
                  .HasConstraintName("QueueProcess_QueueId_fkey");
            entity.HasOne(e => e.DepartmentProcess).WithMany(dp => dp.QueueProcesses)
                  .OnDelete(DeleteBehavior.Restrict)
                  .HasConstraintName("QueueProcess_DepartmentProcessId_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
