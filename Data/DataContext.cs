using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Data
{
    public class DataContext : DbContext
    {

        #region Admin
        public virtual DbSet<Menu> Menu { get; set; }
        public virtual DbSet<Role> Role { get; set; }
        public virtual DbSet<RoleDetail> RoleDetail { get; set; }
        public virtual DbSet<User> User { get; set; }
        public virtual DbSet<UserApproval> UserApproval { get; set; }
        public virtual DbSet<AuditTrail> AuditTrail { get; set; }
        public virtual DbSet<Config> Config { get; set; }

        public virtual DbSet<ApprovalConfiguration> ApprovalConfiguration { get; set; }
        public virtual DbSet<ApprovalConfigurationDetail> ApprovalConfigurationDetail { get; set; }        
        public virtual DbSet<ApprovalConfigurationDetailTemp> ApprovalConfigurationDetailTemp { get; set; }        
        public virtual DbSet<ApprovalRequest> ApprovalRequest { get; set; }
        public virtual DbSet<ApprovalRequestDetail> ApprovalRequestDetail { get; set; }

        public virtual DbSet<ActivityLog2> ActivityLog2 { get; set; }
        public virtual DbSet<RoleDetailMenuResource> RoleDetailMenuResource { get; set; }
        #endregion

        #region HR
        public virtual DbSet<CostCode> CostCode { get; set; }
        public virtual DbSet<FamilyRelation> FamilyRelation { get; set; }
        public virtual DbSet<MedicalProvider> MedicalProvider { get; set; }
        public virtual DbSet<Reimbursement> Reimbursement { get; set; }
        public virtual DbSet<ReimbursementDetail> ReimbursementDetail { get; set; }
        public virtual DbSet<ReimbursementAttachment> ReimbursementAttachment { get; set; }
        public virtual DbSet<ReimbursementLimit> ReimbursementLimit { get; set; }
        public virtual DbSet<CostCenter> CostCenter { get; set; }
        public virtual DbSet<Directorate> Directorate { get; set; }
        public virtual DbSet<Division> Division { get; set; }
        public virtual DbSet<Department> Department { get; set; }
        public virtual DbSet<Section> Section { get; set; }
        public virtual DbSet<Grade> Grade { get; set; }
        public virtual DbSet<Employee> Employee { get; set; }
        public virtual DbSet<MedicalBudget> MedicalBudget { get; set; }
        public virtual DbSet<EmployeeFamily> EmployeeFamily { get; set; }
        public virtual DbSet<RoomEntitlementConfig> RoomEntitlementConfig { get; set; }
        public virtual DbSet<GlassesBenefitConfig> GlassesBenefitConfig { get; set; }
        public virtual DbSet<CoverageConfig> CoverageConfig { get; set; }
        public virtual DbSet<DiseaseCategory> DiseaseCategory { get; set; }
        public virtual DbSet<Diagnose> Diagnose { get; set; }

        public virtual DbSet<Expatriat> Expatriat { get; set; }
        public virtual DbSet<RecapReimbursement> RecapReimbursements { get; set; }
        public virtual DbSet<DataRole> DataRole { get; set; }
        public virtual DbSet<GuaranteeLetter> GuaranteeLetters { get; set; }
        #endregion
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {


            base.OnModelCreating(modelBuilder);



            modelBuilder.Entity<RoleMenuDto>(eb =>
            {
                eb.HasNoKey();
                eb.ToView("UserMenu");
            });
            modelBuilder.Entity<ButtonPermission>(eb =>
            {
                eb.HasNoKey();
                eb.ToView("ButtonPermission");
            });

            modelBuilder.Entity<v_ActivityLogs>(eb =>
            {
                eb.HasNoKey();
                eb.ToView("v_ActivityLogs");
            });

            #region Admin
            modelBuilder.Entity<Menu>().ToTable("Menu", "Admin");
            modelBuilder.Entity<Role>().ToTable("Role", "Admin");
            modelBuilder.Entity<RoleDetail>().ToTable("RoleDetail", "Admin");
            modelBuilder.Entity<User>().ToTable("User", "Admin");
            modelBuilder.Entity<UserApproval>().ToTable("UserApproval", "Admin");
            modelBuilder.Entity<AuditTrail>().ToTable("AuditTrail", "Admin");
            modelBuilder.Entity<Config>().ToTable("Config", "Admin");
            modelBuilder.Entity<Config>().ToTable("Config", "Admin");
            modelBuilder.Entity<RoleDetailMenuResource>().ToTable("RoleDetailMenuResource", "Admin");

            modelBuilder.Entity<ApprovalConfiguration>().ToTable("ApprovalConfiguration", "Admin");
            modelBuilder.Entity<ApprovalConfigurationDetail>().ToTable("ApprovalConfigurationDetail", "Admin");            
            modelBuilder.Entity<ApprovalConfigurationDetailTemp>().ToTable("ApprovalConfigurationDetailTemp", "Admin");            
            modelBuilder.Entity<ApprovalRequest>().ToTable("ApprovalRequest", "Admin");
            modelBuilder.Entity<ApprovalRequestDetail>().ToTable("ApprovalRequestDetail", "Admin");

            modelBuilder.Entity<ActivityLog2>().ToTable("ActivityLog2", "Admin");
            

            #endregion

            #region HR

            modelBuilder.Entity<CostCode>().ToTable("CostCode", "HR");
            modelBuilder.Entity<MedicalProvider>().ToTable("MedicalProvider", "HR");
            modelBuilder.Entity<FamilyRelation>().ToTable("FamilyRelation", "HR");
            modelBuilder.Entity<Reimbursement>().ToTable("Reimbursement", "HR");
            modelBuilder.Entity<ReimbursementDetail>().ToTable("ReimbursementDetail", "HR");
            modelBuilder.Entity<ReimbursementAttachment>().ToTable("ReimbursementAttachment", "HR");
            modelBuilder.Entity<ReimbursementLimit>().ToTable("ReimbursementLimit", "HR");
            
            modelBuilder.Entity<CostCenter>().ToTable("CostCenter", "HR");
            modelBuilder.Entity<Directorate>().ToTable("Directorate", "HR");
            modelBuilder.Entity<Division>().ToTable("Division", "HR");
            modelBuilder.Entity<Department>().ToTable("Department", "HR");
            modelBuilder.Entity<Section>().ToTable("Section", "HR");
            modelBuilder.Entity<Grade>().ToTable("Grade", "HR");
            modelBuilder.Entity<Employee>().ToTable("Employee", "HR");
            modelBuilder.Entity<MedicalBudget>().ToTable("MedicalBudget", "HR");
            modelBuilder.Entity<EmployeeFamily>().ToTable("EmployeeFamily", "HR");
            modelBuilder.Entity<RoomEntitlementConfig>().ToTable("RoomEntitlementConfig", "HR");
            modelBuilder.Entity<GlassesBenefitConfig>().ToTable("GlassesBenefitConfig", "HR");
            modelBuilder.Entity<CoverageConfig>().ToTable("CoverageConfig", "HR");
            modelBuilder.Entity<DiseaseCategory>().ToTable("DiseaseCategory", "HR");
            modelBuilder.Entity<Diagnose>().ToTable("Diagnose", "HR");
            modelBuilder.Entity<Expatriat>().ToTable("Expatriat", "HR");
            modelBuilder.Entity<RecapReimbursement>().ToTable("RecapReimbursement", "HR");
            modelBuilder.Entity<DataRole>().ToTable("DataRole", "HR");
            modelBuilder.Entity<GuaranteeLetter>().ToTable("GuarateeLetter", "HR");
            #endregion


        }
        public DataContext() { }

        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
            Database.SetCommandTimeout(3000);
        }

        public override int SaveChanges()
        {
            //Update
            ChangeTracker.Entries().Where(p => p.State == EntityState.Modified).ToList().ForEach(entry =>
            {
                Audit(entry, "Update");
            });
            //Insert
            ChangeTracker.Entries().Where(p => p.State == EntityState.Added).ToList().ForEach(entry =>
            {
                Audit(entry, "Insert");
            });

            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Ambil entitas yang berubah
            var addedEntries = ChangeTracker.Entries()
                .Where(p => p.State == EntityState.Added)
                .ToList();

            var modifiedEntries = ChangeTracker.Entries()
                .Where(p => p.State == EntityState.Modified)
                .ToList();

            // Process Insert (Added) entries
            foreach (var entry in addedEntries)
            {
                await AuditAsync(entry, "Insert", cancellationToken);
            }

            // Process Update (Modified) entries
            foreach (var entry in modifiedEntries)
            {
                await AuditAsync(entry, "Update", cancellationToken);
            }

            // Gunakan SaveChangesAsync agar benar-benar asynchronous
            return await base.SaveChangesAsync(cancellationToken);
        }



        private string _currentUser = "system";

        public void SetCurrentUser(string username) => _currentUser = username;

        private void Audit(EntityEntry entry, string ActionType)
        {
            string ActionBy = "";

            foreach (var property in entry.Properties)
            {
                if ((property.Metadata.Name == "CreatedBy") || (property.Metadata.Name == "UpdatedBy"))
                {
                    if (property.CurrentValue != null)
                        ActionBy = (string)property.CurrentValue;
                }
            }
            if(ActionBy != "System")
            {
                if (entry.Entity.GetType().Name != "AuditTrail" && entry.Entity.GetType().Name != "EmployeeFamily" && entry.Entity.GetType().Name != "Employee")
                {
                    foreach (var property in entry.Properties)
                    {
                        if (ActionType == "Update")
                        {
                            if (!property.IsModified)
                                continue;
                        }

                        object[] keyParts = entry.Metadata.FindPrimaryKey().Properties.Select(p => entry.Property(p.Name).CurrentValue).ToArray();


                        var auditEntry = new AuditTrail
                        {
                            Id = Guid.NewGuid(),
                            ActionType = ActionType,
                            TableName = entry.Entity.GetType().Name,
                            PrimaryKey = (Guid)keyParts[0],
                            ColumnName = property.Metadata.Name,
                            OldValue = (ActionType == "Insert") ? null : ((property.OriginalValue == null) ? null : property.OriginalValue.ToString()),
                            NewValue = (property.CurrentValue == null) ? null : property.CurrentValue.ToString(),
                            Date = DateTime.Now,
                            UserId = ActionBy
                        };

                        this.AuditTrail.Add(auditEntry);
                    }
                }
            }
            

        }

        private async Task AuditAsync(EntityEntry entry, string ActionType, CancellationToken cancellationToken = default)
        {
            string actionBy = string.Empty;

            // 🔍 Extract ActionBy dari property CreatedBy/UpdatedBy
            foreach (var property in entry.Properties)
            {
                if (property.Metadata.Name is "CreatedBy" or "UpdatedBy")
                {
                    if (property.CurrentValue is string userName && !string.IsNullOrEmpty(userName))
                    {
                        actionBy = userName;
                        break;
                    }
                }
            }

            // ❌ Skip jika entitas adalah AuditTrail itu sendiri (mencegah infinite loop)
            if (entry.Entity is AuditTrail || entry.Entity.GetType().Name == "AuditTrail")
                return;

            // 🔑 Helper: Ambil nilai Primary Key sebagai Guid (single key only)
            Guid GetPrimaryKeyGuid()
            {
                var pk = entry.Metadata.FindPrimaryKey();
                if (pk?.Properties.Count != 1)
                    throw new InvalidOperationException($"Entity '{entry.Entity.GetType().Name}' harus memiliki single Guid Primary Key untuk audit.");

                var pkProperty = pk.Properties[0];
                var pkValue = entry.Property(pkProperty.Name).CurrentValue;

                if (pkValue == null || pkValue.ToGuid() == Guid.Empty)
                    throw new InvalidOperationException($"Primary Key untuk entity '{entry.Entity.GetType().Name}' tidak boleh null/empty.");

                return pkValue is Guid guid ? guid : Guid.Parse(pkValue.ToString());
            }

            var primaryKeyValue = GetPrimaryKeyGuid();
            var auditEntries = new List<AuditTrail>();

            // 📋 Proses setiap property yang berubah
            foreach (var property in entry.Properties)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Skip property yang tidak dimodifikasi saat Update
                if (ActionType == "Update" && !property.IsModified)
                    continue;

                //// Skip property navigasi atau complex type
                //if (property.Metadata.IsNavigation() || property.Metadata.IsComplex())
                //    continue;

                var auditEntry = new AuditTrail
                {
                    Id = Guid.NewGuid(),
                    ActionType = ActionType,
                    TableName = entry.Entity.GetType().Name,
                    PrimaryKey = primaryKeyValue,
                    ColumnName = property.Metadata.Name,
                    OldValue = (ActionType == "Insert")
                        ? null
                        : property.OriginalValue?.ToString(),
                    NewValue = property.CurrentValue?.ToString(),
                    Date = DateTime.UtcNow, // ✅ Gunakan UtcNow untuk konsistensi timezone
                    UserId = actionBy
                };

                auditEntries.Add(auditEntry);
            }

            // 🚀 Bulk insert semua audit entries secara async
            if (auditEntries.Any())
            {
                await this.AuditTrail.AddRangeAsync(auditEntries, cancellationToken);
                // ⚠️ Jangan panggil SaveChangesAsync di sini! Biarkan caller yang meng-commit transaksi
            }
        }


    }
}
