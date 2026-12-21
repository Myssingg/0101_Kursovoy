using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace MTOApp.Models;

public partial class MtoDbContext : DbContext
{
    /// <summary>Строка подключения к базе (используется также при резервном копировании).</summary>
    public const string ConnectionString =
        "Host=localhost;Port=5432;Database=mtodb;Username=mto_app;Password=mto_app";

    public MtoDbContext()
    {
    }

    public MtoDbContext(DbContextOptions<MtoDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AppUser> AppUsers { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<Equipment> Equipment { get; set; }

    public virtual DbSet<EquipmentStatus> EquipmentStatuses { get; set; }

    public virtual DbSet<EquipmentType> EquipmentTypes { get; set; }

    public virtual DbSet<Operation> Operations { get; set; }

    public virtual DbSet<OperationStatus> OperationStatuses { get; set; }

    public virtual DbSet<OperationType> OperationTypes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Supplier> Suppliers { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql(ConnectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("app_user_pkey");

            entity.ToTable("app_user");

            entity.HasIndex(e => e.Login, "uq_app_user_login").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.EmployeeId).HasColumnName("employee_id");
            entity.Property(e => e.FullName)
                .HasMaxLength(200)
                .HasColumnName("full_name");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.Login)
                .HasMaxLength(50)
                .HasColumnName("login");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(64)
                .HasColumnName("password_hash");
            entity.Property(e => e.PasswordSalt)
                .HasMaxLength(32)
                .HasColumnName("password_salt");
            entity.Property(e => e.RoleId).HasColumnName("role_id");

            entity.HasOne(d => d.Employee).WithMany(p => p.AppUsers)
                .HasForeignKey(d => d.EmployeeId)
                .HasConstraintName("fk_app_user_employee");

            entity.HasOne(d => d.Role).WithMany(p => p.AppUsers)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_app_user_role");
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("department_pkey");

            entity.ToTable("department");

            entity.HasIndex(e => e.Name, "uq_department_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description)
                .HasMaxLength(300)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("employee_pkey");

            entity.ToTable("employee");

            entity.HasIndex(e => e.DepartmentId, "idx_employee_department");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DepartmentId).HasColumnName("department_id");
            entity.Property(e => e.FullName)
                .HasMaxLength(200)
                .HasColumnName("full_name");
            entity.Property(e => e.Position)
                .HasMaxLength(150)
                .HasColumnName("position");

            entity.HasOne(d => d.Department).WithMany(p => p.Employees)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_employee_department");
        });

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("equipment_pkey");

            entity.ToTable("equipment");

            entity.HasIndex(e => e.DepartmentId, "idx_equipment_department");

            entity.HasIndex(e => e.ResponsibleEmployeeId, "idx_equipment_employee");

            entity.HasIndex(e => e.EquipmentStatusId, "idx_equipment_status");

            entity.HasIndex(e => e.InventoryNumber, "uq_equipment_inventory_number").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.DepartmentId).HasColumnName("department_id");
            entity.Property(e => e.EquipmentStatusId).HasColumnName("equipment_status_id");
            entity.Property(e => e.EquipmentTypeId).HasColumnName("equipment_type_id");
            entity.Property(e => e.InventoryNumber)
                .HasMaxLength(50)
                .HasColumnName("inventory_number");
            entity.Property(e => e.Manufacturer)
                .HasMaxLength(150)
                .HasColumnName("manufacturer");
            entity.Property(e => e.Model)
                .HasMaxLength(150)
                .HasColumnName("model");
            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .HasColumnName("name");
            entity.Property(e => e.Note)
                .HasMaxLength(500)
                .HasColumnName("note");
            entity.Property(e => e.Price)
                .HasPrecision(12, 2)
                .HasColumnName("price");
            entity.Property(e => e.PurchaseDate).HasColumnName("purchase_date");
            entity.Property(e => e.ResponsibleEmployeeId).HasColumnName("responsible_employee_id");
            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");

            entity.HasOne(d => d.Department).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.DepartmentId)
                .HasConstraintName("fk_equipment_department");

            entity.HasOne(d => d.EquipmentStatus).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.EquipmentStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_equipment_status");

            entity.HasOne(d => d.EquipmentType).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.EquipmentTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_equipment_type");

            entity.HasOne(d => d.ResponsibleEmployee).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.ResponsibleEmployeeId)
                .HasConstraintName("fk_equipment_employee");

            entity.HasOne(d => d.Supplier).WithMany(p => p.Equipment)
                .HasForeignKey(d => d.SupplierId)
                .HasConstraintName("fk_equipment_supplier");
        });

        modelBuilder.Entity<EquipmentStatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("equipment_status_pkey");

            entity.ToTable("equipment_status");

            entity.HasIndex(e => e.Name, "uq_equipment_status_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(60)
                .HasColumnName("name");
        });

        modelBuilder.Entity<EquipmentType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("equipment_type_pkey");

            entity.ToTable("equipment_type");

            entity.HasIndex(e => e.Name, "uq_equipment_type_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Operation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("operation_pkey");

            entity.ToTable("operation");

            entity.HasIndex(e => e.OperationDate, "idx_operation_date");

            entity.HasIndex(e => e.EquipmentId, "idx_operation_equipment");

            entity.HasIndex(e => e.OperationStatusId, "idx_operation_status");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ConfirmedAt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("confirmed_at");
            entity.Property(e => e.ConfirmedBy).HasColumnName("confirmed_by");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.DocumentDate).HasColumnName("document_date");
            entity.Property(e => e.DocumentNumber)
                .HasMaxLength(50)
                .HasColumnName("document_number");
            entity.Property(e => e.EquipmentId).HasColumnName("equipment_id");
            entity.Property(e => e.FromDepartmentId).HasColumnName("from_department_id");
            entity.Property(e => e.FromEmployeeId).HasColumnName("from_employee_id");
            entity.Property(e => e.Note)
                .HasMaxLength(500)
                .HasColumnName("note");
            entity.Property(e => e.OperationDate).HasColumnName("operation_date");
            entity.Property(e => e.OperationStatusId)
                .HasDefaultValue(1)
                .HasColumnName("operation_status_id");
            entity.Property(e => e.OperationTypeId).HasColumnName("operation_type_id");
            entity.Property(e => e.SupplierId).HasColumnName("supplier_id");
            entity.Property(e => e.ToDepartmentId).HasColumnName("to_department_id");
            entity.Property(e => e.ToEmployeeId).HasColumnName("to_employee_id");

            entity.HasOne(d => d.ConfirmedByNavigation).WithMany(p => p.OperationConfirmedByNavigations)
                .HasForeignKey(d => d.ConfirmedBy)
                .HasConstraintName("fk_operation_confirmed_by");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.OperationCreatedByNavigations)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_operation_created_by");

            entity.HasOne(d => d.Equipment).WithMany(p => p.Operations)
                .HasForeignKey(d => d.EquipmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_operation_equipment");

            entity.HasOne(d => d.FromDepartment).WithMany(p => p.OperationFromDepartments)
                .HasForeignKey(d => d.FromDepartmentId)
                .HasConstraintName("fk_operation_from_department");

            entity.HasOne(d => d.FromEmployee).WithMany(p => p.OperationFromEmployees)
                .HasForeignKey(d => d.FromEmployeeId)
                .HasConstraintName("fk_operation_from_employee");

            entity.HasOne(d => d.OperationStatus).WithMany(p => p.Operations)
                .HasForeignKey(d => d.OperationStatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_operation_status");

            entity.HasOne(d => d.OperationType).WithMany(p => p.Operations)
                .HasForeignKey(d => d.OperationTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_operation_type");

            entity.HasOne(d => d.Supplier).WithMany(p => p.Operations)
                .HasForeignKey(d => d.SupplierId)
                .HasConstraintName("fk_operation_supplier");

            entity.HasOne(d => d.ToDepartment).WithMany(p => p.OperationToDepartments)
                .HasForeignKey(d => d.ToDepartmentId)
                .HasConstraintName("fk_operation_to_department");

            entity.HasOne(d => d.ToEmployee).WithMany(p => p.OperationToEmployees)
                .HasForeignKey(d => d.ToEmployeeId)
                .HasConstraintName("fk_operation_to_employee");
        });

        modelBuilder.Entity<OperationStatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("operation_status_pkey");

            entity.ToTable("operation_status");

            entity.HasIndex(e => e.Name, "uq_operation_status_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(60)
                .HasColumnName("name");
        });

        modelBuilder.Entity<OperationType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("operation_type_pkey");

            entity.ToTable("operation_type");

            entity.HasIndex(e => e.Name, "uq_operation_type_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(60)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("role_pkey");

            entity.ToTable("role");

            entity.HasIndex(e => e.Name, "uq_role_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description)
                .HasMaxLength(300)
                .HasColumnName("description");
            entity.Property(e => e.Name)
                .HasMaxLength(60)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("supplier_pkey");

            entity.ToTable("supplier");

            entity.HasIndex(e => e.Name, "uq_supplier_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ContactPerson)
                .HasMaxLength(150)
                .HasColumnName("contact_person");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .HasColumnName("email");
            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .HasColumnName("name");
            entity.Property(e => e.Phone)
                .HasMaxLength(40)
                .HasColumnName("phone");
        });

        // Мягкое удаление: признак is_active есть у перечисленных сущностей
        foreach (var entityType in new[]
                 {
                     typeof(Department), typeof(Employee), typeof(Equipment),
                     typeof(EquipmentType), typeof(Supplier),
                 })
        {
            modelBuilder.Entity(entityType)
                .Property("IsActive")
                .HasDefaultValue(true)
                .HasColumnName("is_active");
        }

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
