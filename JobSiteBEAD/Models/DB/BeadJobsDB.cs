using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace JobSiteBEAD.Models.DB;

public partial class BeadJobsDB : DbContext
{
    public BeadJobsDB()
    {
    }

    public BeadJobsDB(DbContextOptions<BeadJobsDB> options)
        : base(options)
    {
    }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Cv> Cvs { get; set; }

    public virtual DbSet<Fav> Favs { get; set; }

    public virtual DbSet<Job> Jobs { get; set; }

    public virtual DbSet<JobApplic> JobApplics { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=(LocalDB)\\MSSQLLocalDB;AttachDbFilename=\"C:\\Daniel\\Suli\\EGYETEM\\ELTE\\V Semester\\C# Web\\Bead\\BeadJobsDB.mdf\";Integrated Security=True;Connect Timeout=30");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__tmp_ms_x__3214EC07E0FD831B");

            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Cv>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__CV__3214EC270FE99D6A");

            entity.ToTable("CV");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Contacts)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.Education)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.Experience)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.Introduction)
                .HasMaxLength(1000)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Fav>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Favs__3214EC279D4DB374");

            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.JobId).HasColumnName("JobID");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.Job).WithMany(p => p.Favs)
                .HasForeignKey(d => d.JobId)
                .HasConstraintName("FK_Favs_Jobs");

            entity.HasOne(d => d.User).WithMany(p => p.Favs)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_Favs_User");
        });

        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__tmp_ms_x__3214EC07C9A51E8E");

            entity.Property(e => e.Benefs)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.CompanyDesc)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.Expectations)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.PositionName)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.WorkDesc)
                .HasMaxLength(1000)
                .IsUnicode(false);

            entity.HasOne(d => d.CategoryNavigation).WithMany(p => p.Jobs)
                .HasForeignKey(d => d.Category)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Jobs_Categories");
        });

        modelBuilder.Entity<JobApplic>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__tmp_ms_x__3214EC07618869D5");

            entity.Property(e => e.ApplicationDate).HasColumnType("datetime");
            entity.Property(e => e.CvId).HasColumnName("CvID");
            entity.Property(e => e.JobId).HasColumnName("JobID");

            entity.HasOne(d => d.Cv).WithMany(p => p.JobApplics)
                .HasForeignKey(d => d.CvId)
                .HasConstraintName("FK_JobApplics_CV");

            entity.HasOne(d => d.Job).WithMany(p => p.JobApplics)
                .HasForeignKey(d => d.JobId)
                .HasConstraintName("FK_JobApplics_Jobs");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__tmp_ms_x__3214EC070E8C8747");

            entity.ToTable("User");

            entity.Property(e => e.CvId).HasColumnName("CvID");
            entity.Property(e => e.Pw)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("PW");
            entity.Property(e => e.Rank)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.UserName)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.Cv).WithMany(p => p.Users)
                .HasForeignKey(d => d.CvId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_User_CV");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
