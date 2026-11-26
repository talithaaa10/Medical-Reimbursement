using MedicalReimbursement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace MedicalReimbursement.Data
{
    public static class DataSeeder
    {
        public static void Seed(IServiceProvider services, string[] args = null)
        {
            using var scope = services.CreateScope();
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            var db = scope.ServiceProvider.GetRequiredService<DataContext>();

            // Pastikan database & seluruh tabel Admin/HR telah dibuat oleh EF Core
            db.Database.EnsureCreated();

            try
            {
                _ = db.Employee.Any();
                _ = db.DiseaseCategory.Any();
            }
            catch
            {
                try
                {
                    var creator = db.GetService<IRelationalDatabaseCreator>();
                    creator.CreateTables();
                }
                catch
                {
                    db.Database.EnsureDeleted();
                    db.Database.EnsureCreated();
                }
            }

            try
            {
                db.Database.ExecuteSqlRaw(@"
IF NOT EXISTS (SELECT 1 FROM sys.views WHERE name = 'UserMenu')
EXEC('
CREATE VIEW [dbo].[UserMenu] AS
SELECT 
    ISNULL(r.SuperUser, 0) AS SuperUser,
    ISNULL(m.Type, ''Screen'') AS Type,
    rd.Id,
    ISNULL(rd.RoleId, ''00000000-0000-0000-0000-000000000000'') AS RoleId,
    ISNULL(m.MenuName, '''') AS MenuName,
    m.MenuArea,
    m.MenuController,
    m.MenuAction,
    m.MenuIcon,
    ISNULL(m.MenuSeq, 0) AS MenuSeq,
    ISNULL(rd.MenuAccess, ''Authorized'') AS MenuAccess,
    rd.OriParentId,
    rd.ParentId,
    ISNULL(rd.Active, 1) AS Active,
    p.MenuName AS ParentName
FROM [Admin].[RoleDetail] rd
INNER JOIN [Admin].[Role] r ON rd.RoleId = r.Id
INNER JOIN [Admin].[Menu] m ON rd.MenuId = m.Id
LEFT JOIN [Admin].[Menu] p ON m.ParentId = p.Id
WHERE rd.IsDeleted = 0 AND r.IsDeleted = 0 AND m.IsDeleted = 0;
');

IF NOT EXISTS (SELECT 1 FROM sys.views WHERE name = 'ButtonPermission')
EXEC('
CREATE VIEW [dbo].[ButtonPermission] AS
SELECT 
    rd.RoleId,
    rd.OriParentId,
    m.MenuName AS ButtonName,
    m.MenuSeq AS Sequence
FROM [Admin].[RoleDetail] rd
INNER JOIN [Admin].[Menu] m ON rd.MenuId = m.Id
WHERE rd.IsDeleted = 0 AND m.IsDeleted = 0;
');
");
            }
            catch { }

            SeedDefaultMenus(db);

            var seedFile = Path.Combine(env.ContentRootPath, "Data", "master_seed.txt");
            if (File.Exists(seedFile))
            {
                var records = ReadCsvRecords(File.ReadAllText(seedFile));
                var section = "";
                var now = DateTime.Now;
                const string createdBy = "System";

                var existingCategories = db.DiseaseCategory
                    .Where(x => !x.IsDeleted)
                    .ToList()
                    .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

                var existingDiagnoses = new HashSet<string>(
                    db.Diagnose.Where(x => !x.IsDeleted).Select(x => x.Name.Trim()).ToList(),
                    StringComparer.OrdinalIgnoreCase);

                var existingProviders = new HashSet<string>(
                    db.MedicalProvider.Where(x => !x.IsDeleted).Select(x => x.Name.Trim()).ToList(),
                    StringComparer.OrdinalIgnoreCase);

                var existingRelations = new HashSet<string>(
                    db.FamilyRelation.Where(x => !x.IsDeleted).Select(x => x.Name.Trim()).ToList(),
                    StringComparer.OrdinalIgnoreCase);

                var existingCostCodes = new HashSet<string>(
                    db.CostCode.Where(x => !x.IsDeleted).Select(x => x.Code.Trim()).ToList(),
                    StringComparer.OrdinalIgnoreCase);

                var newCategories = new List<DiseaseCategory>();
                var newDiagnoses = new List<Diagnose>();
                var newProviders = new List<MedicalProvider>();
                var newRelations = new List<FamilyRelation>();
                var newCostCodes = new List<CostCode>();

                foreach (var cols in records)
                {
                    if (cols.Count == 0 || cols.All(string.IsNullOrWhiteSpace))
                        continue;

                    var headerKey = string.Join(",", cols.Select(c => c.Trim()));

                    if (headerKey.Equals("Name", StringComparison.OrdinalIgnoreCase))
                    {
                        section = "DiseaseCategory";
                        continue;
                    }
                    if (headerKey.Equals("Name,Disease Category", StringComparison.OrdinalIgnoreCase))
                    {
                        section = "Diagnose";
                        continue;
                    }
                    if (headerKey.Equals("Name,Address,Contact Number,Contact Name", StringComparison.OrdinalIgnoreCase))
                    {
                        section = "MedicalProvider";
                        continue;
                    }
                    if (headerKey.Equals("Name,Patien Code,Description,MR Flag", StringComparison.OrdinalIgnoreCase))
                    {
                        section = "FamilyRelation";
                        continue;
                    }
                    if (headerKey.Equals("Code,Description", StringComparison.OrdinalIgnoreCase))
                    {
                        section = "CostCode";
                        continue;
                    }

                    switch (section)
                    {
                        case "DiseaseCategory":
                        {
                            var name = cols[0].Trim();
                            if (!string.IsNullOrEmpty(name) && !existingCategories.ContainsKey(name))
                            {
                                var cat = new DiseaseCategory
                                {
                                    Id = Guid.NewGuid(),
                                    Name = name,
                                    IsDeleted = false,
                                    DateCreated = now,
                                    CreatedBy = createdBy
                                };
                                existingCategories[name] = cat;
                                newCategories.Add(cat);
                            }
                            break;
                        }

                        case "Diagnose":
                        {
                            if (cols.Count < 2) break;
                            var diagName = cols[0].Trim();
                            var catName = cols[1].Trim();
                            if (string.IsNullOrEmpty(diagName) || existingDiagnoses.Contains(diagName))
                                break;

                            if (!existingCategories.TryGetValue(catName, out var cat))
                            {
                                cat = new DiseaseCategory
                                {
                                    Id = Guid.NewGuid(),
                                    Name = catName,
                                    IsDeleted = false,
                                    DateCreated = now,
                                    CreatedBy = createdBy
                                };
                                existingCategories[catName] = cat;
                                newCategories.Add(cat);
                            }

                            newDiagnoses.Add(new Diagnose
                            {
                                Id = Guid.NewGuid(),
                                Name = diagName,
                                DiseaseCategoryId = cat.Id,
                                IsDeleted = false,
                                DateCreated = now,
                                CreatedBy = createdBy
                            });
                            existingDiagnoses.Add(diagName);
                            break;
                        }

                        case "MedicalProvider":
                        {
                            if (cols.Count < 1) break;
                            var name = cols[0].Trim();
                            if (string.IsNullOrEmpty(name) || existingProviders.Contains(name))
                                break;

                            newProviders.Add(new MedicalProvider
                            {
                                Id = Guid.NewGuid(),
                                Name = name,
                                Address = cols.Count > 1 ? cols[1].Trim() : "-",
                                ContactNumber = cols.Count > 2 ? cols[2].Trim() : "-",
                                ContactName = cols.Count > 3 ? cols[3].Trim() : "-",
                                IsDeleted = false,
                                DateCreated = now,
                                CreatedBy = createdBy
                            });
                            existingProviders.Add(name);
                            break;
                        }

                        case "FamilyRelation":
                        {
                            if (cols.Count < 1) break;
                            var name = cols[0].Trim();
                            if (string.IsNullOrEmpty(name) || existingRelations.Contains(name))
                                break;

                            var code = cols.Count > 1 ? cols[1].Trim() : "";
                            var desc = cols.Count > 2 ? cols[2].Trim() : "";
                            var mrFlag = cols.Count > 3 && bool.TryParse(cols[3].Trim(), out var flag) && flag;

                            newRelations.Add(new FamilyRelation
                            {
                                Id = Guid.NewGuid(),
                                Name = name,
                                Code = code,
                                Description = desc,
                                MRFlag = mrFlag,
                                IsDeleted = false,
                                DateCreated = now,
                                CreatedBy = createdBy
                            });
                            existingRelations.Add(name);
                            break;
                        }

                        case "CostCode":
                        {
                            if (cols.Count < 2) break;
                            var code = cols[0].Trim();
                            var desc = cols[1].Trim();
                            if (string.IsNullOrEmpty(code) || existingCostCodes.Contains(code))
                                break;

                            newCostCodes.Add(new CostCode
                            {
                                Id = Guid.NewGuid(),
                                Code = code,
                                Description = desc,
                                IsDeleted = false,
                                DateCreated = now,
                                CreatedBy = createdBy
                            });
                            existingCostCodes.Add(code);
                            break;
                        }
                    }
                }

                if (newCategories.Any()) db.DiseaseCategory.AddRange(newCategories);
                if (newDiagnoses.Any()) db.Diagnose.AddRange(newDiagnoses);
                if (newProviders.Any()) db.MedicalProvider.AddRange(newProviders);
                if (newRelations.Any()) db.FamilyRelation.AddRange(newRelations);
                if (newCostCodes.Any()) db.CostCode.AddRange(newCostCodes);

                if (newCategories.Any() || newDiagnoses.Any() || newProviders.Any() || newRelations.Any() || newCostCodes.Any())
                {
                    db.SaveChanges();
                }
            }

            // Seed dummy data terintegrasi untuk Employee, EmployeeFamily, Expatriat, dan Master Organisasi/Grade/Config
            SeedDummyEmployeeAndFamilyData(db);

            Console.WriteLine($"[DataSeeder] DiseaseCategory: {db.DiseaseCategory.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] Diagnose: {db.Diagnose.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] MedicalProvider: {db.MedicalProvider.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] FamilyRelation: {db.FamilyRelation.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] CostCode: {db.CostCode.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] Employee: {db.Employee.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] EmployeeFamily: {db.EmployeeFamily.Count(x => !x.IsDeleted)}");
            Console.WriteLine($"[DataSeeder] Expatriat: {db.Expatriat.Count(x => !x.IsDeleted)}");
        }

        private static void SeedDummyEmployeeAndFamilyData(DataContext db)
        {
            var now = DateTime.Now;
            const string createdBy = "System";

            // 1. Seed Directorate
            var directorateNames = new[]
            {
                "Board of Directors",
                "Manufacturing & Engineering Directorate",
                "Corporate Services & HR Directorate",
                "Finance & Commercial Directorate"
            };

            var existingDirectorates = db.Directorate
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var dirName in directorateNames)
            {
                if (!existingDirectorates.ContainsKey(dirName))
                {
                    var dir = new Directorate
                    {
                        Id = Guid.NewGuid(),
                        Name = dirName,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Directorate.Add(dir);
                    existingDirectorates[dirName] = dir;
                }
            }
            db.SaveChanges();

            // 2. Seed Division
            var divisionDefs = new (string Name, string DirectorateName)[]
            {
                ("Executive Management Division", "Board of Directors"),
                ("Production & Quality Division", "Manufacturing & Engineering Directorate"),
                ("Engineering & Maintenance Division", "Manufacturing & Engineering Directorate"),
                ("Human Capital & GA Division", "Corporate Services & HR Directorate"),
                ("Information Technology Division", "Corporate Services & HR Directorate"),
                ("Finance & Accounting Division", "Finance & Commercial Directorate"),
                ("Supply Chain & Procurement Division", "Finance & Commercial Directorate")
            };

            var existingDivisions = db.Division
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var (divName, dirName) in divisionDefs)
            {
                if (!existingDivisions.ContainsKey(divName))
                {
                    var div = new Division
                    {
                        Id = Guid.NewGuid(),
                        Name = divName,
                        DirectorateId = existingDirectorates[dirName].Id,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Division.Add(div);
                    existingDivisions[divName] = div;
                }
            }
            db.SaveChanges();

            // 3. Seed Department
            var departmentDefs = new (string Name, string DivisionName)[]
            {
                ("Executive Office Department", "Executive Management Division"),
                ("Production Department", "Production & Quality Division"),
                ("Quality Assurance Department", "Production & Quality Division"),
                ("Plant Engineering Department", "Engineering & Maintenance Division"),
                ("Human Resources Department", "Human Capital & GA Division"),
                ("General Affairs Department", "Human Capital & GA Division"),
                ("IT Infrastructure & System Department", "Information Technology Division"),
                ("Finance & Tax Department", "Finance & Accounting Division"),
                ("Purchasing & Logistics Department", "Supply Chain & Procurement Division")
            };

            var existingDepartments = db.Department
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var (deptName, divName) in departmentDefs)
            {
                if (!existingDepartments.ContainsKey(deptName))
                {
                    var dept = new Department
                    {
                        Id = Guid.NewGuid(),
                        Name = deptName,
                        DivisionId = existingDivisions[divName].Id,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Department.Add(dept);
                    existingDepartments[deptName] = dept;
                }
            }
            db.SaveChanges();

            // 4. Seed Section
            var sectionDefs = new (string Name, string DepartmentName)[]
            {
                ("Board Secretariat Section", "Executive Office Department"),
                ("Assembly Line 1 Section", "Production Department"),
                ("Quality Control Section", "Quality Assurance Department"),
                ("Mechanical & Electrical Section", "Plant Engineering Department"),
                ("HR Operations & Payroll Section", "Human Resources Department"),
                ("Facility & Transport Section", "General Affairs Department"),
                ("Application Development Section", "IT Infrastructure & System Department"),
                ("Accounting & Treasury Section", "Finance & Tax Department"),
                ("Material Control Section", "Purchasing & Logistics Department")
            };

            var existingSections = db.Section
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var (secName, deptName) in sectionDefs)
            {
                if (!existingSections.ContainsKey(secName))
                {
                    var sec = new Section
                    {
                        Id = Guid.NewGuid(),
                        Name = secName,
                        DepartmentId = existingDepartments[deptName].Id,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Section.Add(sec);
                    existingSections[secName] = sec;
                }
            }
            db.SaveChanges();

            // 5. Seed Grade
            var gradeDefs = new (Guid Id, string Name, bool IsDeleted, DateTime? DateCreated, DateTime? DateUpdated, string CreatedBy, string UpdatedBy, string Classification, string CodeCl)[]
            {
                (Guid.Parse("B3BE094D-C457-4B43-97F4-06A403C6EE0C"), "F4 - Group Head", false, DateTime.Parse("2026-03-18 08:12:17.3748956"), DateTime.Parse("2026-05-12 10:16:53.7443586"), "System", "", "Staff", "ST"),
                (Guid.Parse("31A60DBC-D9B7-423A-BE6F-07AB3E77DA2C"), "S1 - Staff", false, DateTime.Parse("2026-03-18 08:12:20.3851384"), DateTime.Parse("2026-05-12 10:17:11.2293319"), "System", "", "Staff", "ST"),
                (Guid.Parse("172219EC-B8A7-4C1B-86BB-10F62EED6C26"), "M3 - Advisor", false, DateTime.Parse("2026-03-18 08:12:19.7780153"), DateTime.Parse("2026-05-12 10:27:41.5496667"), "System", "", "GM", "M"),
                (Guid.Parse("10168E57-B8A3-4FA7-B2CC-33009B557349"), "VPD - Vice President Director", false, DateTime.Parse("2026-10-02 22:00:05.0493356"), DateTime.Parse("2026-11-06 15:42:33.3254528"), "System", "", "VPD", "VPD"),
                (Guid.Parse("855B2C02-6407-48E3-91B2-3F5DA74A0018"), "F7 - Specialist", false, DateTime.Parse("2026-03-18 08:12:18.6508873"), DateTime.Parse("2026-05-12 10:17:18.7104040"), "System", "", "Staff", "ST"),
                (Guid.Parse("6CCE7EEA-3C2F-413E-A5C2-4137D5FD5E80"), "S8 - Specialist", false, DateTime.Parse("2026-03-18 08:12:19.6213757"), DateTime.Parse("2026-05-12 10:17:24.6371548"), "System", "", "Staff", "ST"),
                (Guid.Parse("63FA9427-4F2F-41A6-AA5E-4561C4666E5A"), "PRESDIR - President Director", false, DateTime.Parse("2026-03-18 08:12:17.0937346"), null, "System", "", "PRESDIR", "PRES"),
                (Guid.Parse("3DE48145-9CC2-4ED6-BA39-496FFD6CD395"), "F0 - Operator", false, DateTime.Parse("2026-05-19 22:00:08.4416157"), null, "System", "", "Staff", "ST"),
                (Guid.Parse("5AFE7ADE-6592-47F2-9B2D-504073D9F56B"), "F3 - Operator", false, DateTime.Parse("2026-03-18 08:12:17.4878052"), DateTime.Parse("2026-05-12 10:17:29.3367062"), "System", "", "Staff", "ST"),
                (Guid.Parse("F6EF39CE-8729-4106-B220-52144FE540E9"), "DIR - Director", false, DateTime.Parse("2026-03-18 08:12:17.1426519"), null, "System", "", "Director", "DIR"),
                (Guid.Parse("87A6B1CA-CBB7-43FB-9712-576F67187CA7"), "S2 - Staff", false, DateTime.Parse("2026-03-18 08:12:18.3574094"), DateTime.Parse("2026-05-12 10:17:35.7493507"), "System", "", "Staff", "ST"),
                (Guid.Parse("E8996749-5029-4852-8EC7-5E92ECDAD000"), "F3 - Group Head", false, DateTime.Parse("2026-03-18 08:12:18.8063151"), DateTime.Parse("2026-05-12 10:17:40.0690741"), "System", "", "Staff", "ST"),
                (Guid.Parse("85BC1199-C0AE-4852-8B72-609FCE8CF03E"), "S4 - Staff", false, DateTime.Parse("2026-03-18 08:12:18.1304280"), DateTime.Parse("2026-05-12 10:17:44.9298458"), "System", "", "Staff", "ST"),
                (Guid.Parse("02AF3D4E-8B66-4261-A488-643D41769258"), "M4 - Division Head", false, DateTime.Parse("2026-03-18 08:12:19.9516646"), DateTime.Parse("2026-05-12 10:18:25.2338197"), "System", "", "GM", "M"),
                (Guid.Parse("C1BA9321-2D1E-44D3-819C-674108A067DF"), "M4 - Advisor", false, DateTime.Parse("2026-07-08 22:00:10.1242122"), null, "System", "", "M", "M"),
                (Guid.Parse("F40F587B-9E5D-4C91-9AE0-69A16A2E21F7"), "SE - Senior Executive Officer", false, DateTime.Parse("2026-03-18 08:12:17.0286687"), DateTime.Parse("2026-05-12 10:18:03.3913806"), "System", "", "EO", "SEO"),
                (Guid.Parse("7696AD1E-0364-483A-9536-6A68D5030B5B"), "ADV - Advisor", false, DateTime.Parse("2026-03-18 08:12:20.4324437"), null, "System", "", "ADV", "ADV"),
                (Guid.Parse("89068D29-B066-4737-8FF8-6F9234962BA7"), "M2 - Coordinator", false, DateTime.Parse("2026-03-18 08:12:19.8485685"), DateTime.Parse("2026-05-12 10:18:17.7044063"), "System", "", "Manager", "M"),
                (Guid.Parse("E6CC0786-A45F-4DED-8828-78391AA3BDB5"), "S0 - Staff", false, DateTime.Parse("2026-06-04 22:00:10.7681065"), null, "System", "", "Staff", "ST"),
                (Guid.Parse("26ED87F1-3299-4D65-9590-806DF5F03E66"), "E - Executive Officer", false, DateTime.Parse("2026-03-18 08:12:16.8353131"), DateTime.Parse("2026-05-12 10:18:44.9570514"), "System", "", "EO", "EO"),
                (Guid.Parse("9CEDDCB4-81CD-4C20-B792-82946BE6127F"), "MAD - Managing Advisor", false, DateTime.Parse("2026-03-18 08:12:16.9780912"), null, "System", "", "MAD", "MADV"),
                (Guid.Parse("CF314D2E-E958-4877-9EFF-8A8A4AC2C17A"), "F5 - Senior Technician", false, DateTime.Parse("2026-03-18 08:12:17.8468605"), DateTime.Parse("2026-05-12 10:18:54.4472884"), "System", "", "Staff", "ST"),
                (Guid.Parse("57127B5F-D199-4F95-87F0-8C0BBEFE095B"), "F7 - Section Head", false, DateTime.Parse("2026-03-18 08:12:18.4153521"), DateTime.Parse("2026-05-12 10:18:58.7274476"), "System", "", "Staff", "ST"),
                (Guid.Parse("E5C4E107-CEB7-4A65-93BB-955E671BCF4A"), "F5 - Line Head", false, DateTime.Parse("2026-03-18 08:12:17.3001489"), DateTime.Parse("2026-05-12 10:19:04.2388594"), "System", "", "Staff", "ST"),
                (Guid.Parse("53377776-A437-4A1A-BCD4-95BF5905EB39"), "F1 - Operator", false, DateTime.Parse("2026-03-18 08:12:20.2292616"), DateTime.Parse("2026-05-12 10:19:17.7354741"), "System", "", "Staff", "ST"),
                (Guid.Parse("6F99CF00-2E39-4428-A2A2-999CE38B2C28"), "M3 - Division Head", false, DateTime.Parse("2026-03-18 08:12:18.8803132"), DateTime.Parse("2026-05-12 10:26:33.4316395"), "System", "", "GM", "M"),
                (Guid.Parse("C7146E9B-8764-45EC-B35C-99B0D5549543"), "S7 - Specialist", false, DateTime.Parse("2026-03-18 08:12:19.4287307"), DateTime.Parse("2026-05-12 10:19:22.4421161"), "System", "", "Staff", "ST"),
                (Guid.Parse("0A7A69F0-2D21-490F-92D2-9CD9F16F867A"), "F4 - Technician", false, DateTime.Parse("2026-03-18 08:12:20.1469119"), DateTime.Parse("2026-05-12 10:19:30.8011053"), "System", "", "Staff", "ST"),
                (Guid.Parse("9C1E064F-0270-4048-B54D-A5E28525B866"), "EMAD - Executive Managing Advisor", false, DateTime.Parse("2026-07-08 22:00:10.1221863"), null, "System", "", "EMAD", "EMADV"),
                (Guid.Parse("1C7D91C8-0680-4214-B38A-ACA1387B91FA"), "S3 - Staff", false, DateTime.Parse("2026-03-18 08:12:17.9343609"), DateTime.Parse("2026-05-12 10:19:26.9411851"), "System", "", "Staff", "ST"),
                (Guid.Parse("51D2F68B-B051-48A0-8F5F-B5E801F0255F"), "F6 - Senior Technician", false, DateTime.Parse("2026-03-18 08:12:19.1453396"), DateTime.Parse("2026-05-12 10:19:39.9079740"), "System", "", "Staff", "ST"),
                (Guid.Parse("0AEB84F9-F404-407C-B781-BABE0DAFA40B"), "S8 - Section Head", false, DateTime.Parse("2026-03-18 08:12:19.2617503"), DateTime.Parse("2026-05-12 10:19:48.8218638"), "System", "", "Staff", "ST"),
                (Guid.Parse("0F003F71-82AC-48E0-B741-C4AC461E3381"), "F5 - Group Head", false, DateTime.Parse("2026-03-18 08:12:17.7516661"), DateTime.Parse("2026-05-12 10:19:44.8662452"), "System", "", "Staff", "ST"),
                (Guid.Parse("0D416A74-7A26-4CF0-910A-C7CC5D355F3B"), "F8 - Section Head", false, DateTime.Parse("2026-03-18 08:12:17.5595373"), DateTime.Parse("2026-05-12 10:19:59.0870528"), "System", "", "Staff", "ST"),
                (Guid.Parse("CBB2EB0F-B896-4163-AFA8-CB4CD1385283"), "M1 - Coordinator", false, DateTime.Parse("2026-03-18 08:12:20.0740168"), DateTime.Parse("2026-05-12 10:19:54.7310106"), "System", "", "Manager", "M"),
                (Guid.Parse("46985CF0-EA2A-4A9D-83ED-CD5327CBC0DE"), "SAD - Senior Advisor", false, DateTime.Parse("2026-03-18 08:12:18.9722070"), null, "System", "", "SAD", "SADV"),
                (Guid.Parse("DCD7A19B-2F12-45A3-953A-CEC1D351E77F"), "F2 - Operator", false, DateTime.Parse("2026-03-18 08:12:17.1978871"), DateTime.Parse("2026-05-12 10:26:38.4854318"), "System", "", "Staff", "ST"),
                (Guid.Parse("D7BA88AA-8F27-4C07-9E70-D75318BDA8B2"), "M1 - Department Head", false, DateTime.Parse("2026-03-18 08:12:18.4755977"), DateTime.Parse("2026-05-12 10:27:22.1342817"), "System", "", "Manager", "M"),
                (Guid.Parse("10F57666-661C-4514-B3CD-DAF707822573"), "S5 - Staff", false, DateTime.Parse("2026-03-18 08:12:18.0471449"), DateTime.Parse("2026-05-12 10:26:43.0062358"), "System", "", "Staff", "ST"),
                (Guid.Parse("8911385B-80AC-46AB-B0FB-DBF7DA63895C"), "S7 - Section Head", false, DateTime.Parse("2026-03-18 08:12:18.7279416"), DateTime.Parse("2026-05-12 10:26:51.4722855"), "System", "", "Staff", "ST"),
                (Guid.Parse("6B63A123-0F01-4D2C-8558-E25912EFF337"), "S6 - Staff", false, DateTime.Parse("2026-03-18 08:12:18.5865440"), DateTime.Parse("2026-05-12 10:26:47.1641061"), "System", "", "Staff", "ST"),
                (Guid.Parse("E9FA76E9-77EB-44E6-B53A-EC93EEF8B838"), "F3 - Technician", false, DateTime.Parse("2026-03-18 08:12:20.3031198"), DateTime.Parse("2026-05-12 10:27:16.6963379"), "System", "", "Staff", "ST"),
                (Guid.Parse("88863336-2498-42CA-8339-EF018316922A"), "M2 - Department Head", false, DateTime.Parse("2026-03-18 08:12:19.0650723"), DateTime.Parse("2026-05-12 10:27:12.1543180"), "System", "", "Manager", "M"),
                (Guid.Parse("D9A76CAC-01A9-4BB9-8288-EF85DB67740A"), "F4 - Operator", false, DateTime.Parse("2026-03-18 08:12:17.2370692"), DateTime.Parse("2026-05-12 10:27:06.0180025"), "System", "", "Staff", "ST"),
                (Guid.Parse("7281872E-82F9-467F-AF5C-FCFEBDFDC45F"), "F6 - Line Head", false, DateTime.Parse("2026-03-18 08:12:17.6375700"), DateTime.Parse("2026-05-12 10:27:30.3007651"), "System", "", "Staff", "ST")
            };

            var existingGradesById = db.Grade.ToDictionary(x => x.Id);
            var existingGrades = new Dictionary<string, Grade>(StringComparer.OrdinalIgnoreCase);

            foreach (var g in gradeDefs)
            {
                if (!existingGradesById.TryGetValue(g.Id, out var grade))
                {
                    grade = new Grade
                    {
                        Id = g.Id,
                        Name = g.Name,
                        IsDeleted = g.IsDeleted,
                        DateCreated = g.DateCreated,
                        DateUpdated = g.DateUpdated,
                        CreatedBy = g.CreatedBy,
                        UpdatedBy = g.UpdatedBy,
                        Classification = g.Classification,
                        CodeCl = g.CodeCl
                    };
                    db.Grade.Add(grade);
                    existingGradesById[g.Id] = grade;
                }
                else
                {
                    grade.Name = g.Name;
                    grade.IsDeleted = g.IsDeleted;
                    grade.DateCreated = g.DateCreated;
                    grade.DateUpdated = g.DateUpdated;
                    grade.CreatedBy = g.CreatedBy;
                    grade.UpdatedBy = g.UpdatedBy;
                    grade.Classification = g.Classification;
                    grade.CodeCl = g.CodeCl;
                }
                existingGrades[g.Name] = grade;
            }
            db.SaveChanges();

            // 6. Seed CostCenter
            var costCenterNames = new[]
            {
                "CC-1000 Executive & BOD",
                "CC-2100 Production",
                "CC-2200 Quality Assurance",
                "CC-2300 Plant Engineering",
                "CC-3100 Human Resources & GA",
                "CC-3200 Information Technology",
                "CC-4100 Finance & Accounting",
                "CC-4200 Supply Chain & Purchasing"
            };

            var existingCostCenters = db.CostCenter
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var ccName in costCenterNames)
            {
                if (!existingCostCenters.ContainsKey(ccName))
                {
                    var cc = new CostCenter
                    {
                        Id = Guid.NewGuid(),
                        Name = ccName,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.CostCenter.Add(cc);
                    existingCostCenters[ccName] = cc;
                }
            }
            db.SaveChanges();

            // 7. Pastikan FamilyRelation tersedia
            var existingRelations = db.FamilyRelation
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            FamilyRelation GetOrAddRelation(string name, string code, string desc, bool mrFlag)
            {
                if (existingRelations.TryGetValue(name, out var rel))
                    return rel;

                rel = new FamilyRelation
                {
                    Id = Guid.NewGuid(),
                    Name = name,
                    Code = code,
                    Description = desc,
                    MRFlag = mrFlag,
                    IsDeleted = false,
                    DateCreated = now,
                    CreatedBy = createdBy
                };
                db.FamilyRelation.Add(rel);
                db.SaveChanges();
                existingRelations[name] = rel;
                return rel;
            }

            var relSelf = GetOrAddRelation("Self", "S", "Employee", true);
            var relWife = GetOrAddRelation("Wife", "W", "Wife", true);
            var relHusband = GetOrAddRelation("Husband", "HB", "Husband", true);
            var relSon = GetOrAddRelation("Son", "CH", "Children", true);
            var relDaughter = GetOrAddRelation("Daughter", "CH", "Children", true);
            var relChildren = GetOrAddRelation("Children", "CH", "Children", true);
            var relFather = GetOrAddRelation("Father", "", "", false);
            var relMother = GetOrAddRelation("Mother", "", "", false);

            // 8. Seed Employee (150 Karyawan Lokal, merata di seluruh 45 Grade, tanpa Expatriat)
            var employeeSeeds = new List<(
                string EmployeeNo,
                string EmployeeName,
                string OuCode,
                string GradeName,
                string CostCenterName,
                string DirectorateName,
                string DivisionName,
                string DepartmentName,
                string SectionName,
                decimal YearlyBudget,
                DateTime BirthDate,
                bool IsExpatriat,
                (string FamName, FamilyRelation Relation, DateTime BirthDate)[] Families
            )>
            {
                // ================= KARYAWAN LOKAL (EMP001 - EMP042) =================
                // --- GRADE G6 - MANAGER (MGR) ---
                (
                    "10001", "Budi Santoso", "OU-HRD", "M3 - Division Head", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1984, 5, 14), false,
                    new[]
                    {
                        ("Siti Aminah", relWife, new DateTime(1986, 8, 21)),
                        ("Rizky Pratama Santoso", relSon, new DateTime(2012, 3, 10)),
                        ("Nabila Putri Santoso", relDaughter, new DateTime(2016, 11, 5)),
                        ("H. Suparman Santoso", relFather, new DateTime(1955, 1, 15))
                    }
                ),
                (
                    "10004", "Hendra Wijaya", "OU-MFG", "M4 - Division Head", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1982, 11, 7), false,
                    new[]
                    {
                        ("Linda Kusuma", relWife, new DateTime(1985, 3, 25)),
                        ("Kevin Wijaya", relSon, new DateTime(2003, 4, 10)),
                        ("Jessica Wijaya", relDaughter, new DateTime(2010, 9, 17))
                    }
                ),
                (
                    "10032", "Dimas Arya", "OU-IT", "M3 - Division Head", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1985, 8, 12), false,
                    new[]
                    {
                        ("Sari Puspita", relWife, new DateTime(1987, 4, 18)),
                        ("Aldi Pratama Arya", relSon, new DateTime(2013, 7, 22))
                    }
                ),
                (
                    "10033", "Gunawan Wibisono", "OU-ENG", "M2 - Department Head", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1983, 3, 19), false,
                    new[]
                    {
                        ("Endah Retnowati", relWife, new DateTime(1986, 10, 5)),
                        ("Bayu Aji Wibisono", relSon, new DateTime(2011, 2, 14)),
                        ("Laras Wibisono", relDaughter, new DateTime(2015, 6, 30))
                    }
                ),
                (
                    "10034", "Ratna Juwita", "OU-FIN", "M2 - Department Head", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1984, 12, 1), false,
                    new[]
                    {
                        ("Bambang Hermawan", relHusband, new DateTime(1982, 6, 17)),
                        ("Nayla Putri Hermawan", relDaughter, new DateTime(2014, 9, 8))
                    }
                ),

                // --- GRADE G5 - ASSISTANT MANAGER (MGR) ---
                (
                    "10002", "Dewi Lestari", "OU-FIN", "M1 - Department Head", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1988, 9, 23), false,
                    new[]
                    {
                        ("Andi Prasetyo", relHusband, new DateTime(1986, 4, 12)),
                        ("Kirana Larasati Prasetyo", relDaughter, new DateTime(2015, 7, 19)),
                        ("Dimas Aditya Prasetyo", relSon, new DateTime(2019, 2, 28))
                    }
                ),
                (
                    "10028", "Anton Wijaya", "OU-MFG", "M2 - Coordinator", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1987, 5, 16), false,
                    new[]
                    {
                        ("Veronica Tan", relWife, new DateTime(1989, 8, 20)),
                        ("Justin Wijaya", relSon, new DateTime(2016, 11, 14))
                    }
                ),
                (
                    "10029", "Ferry Irawan", "OU-ENG", "F8 - Section Head", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1986, 7, 25), false,
                    new[]
                    {
                        ("Anita Rahayu", relWife, new DateTime(1988, 12, 3)),
                        ("Farhan Irawan", relSon, new DateTime(2015, 3, 21)),
                        ("Fasya Irawan", relDaughter, new DateTime(2018, 9, 10))
                    }
                ),
                (
                    "10030", "Maya Safitri", "OU-HRD", "M1 - Coordinator", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1989, 2, 10), false,
                    new[]
                    {
                        ("Indra Gunawan", relHusband, new DateTime(1987, 9, 15)),
                        ("Keisha Safitri Gunawan", relDaughter, new DateTime(2017, 5, 4))
                    }
                ),
                (
                    "10031", "Surya Dharma", "OU-SCM", "M1 - Department Head", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1988, 10, 30), false,
                    new[]
                    {
                        ("Ni Luh Putu", relWife, new DateTime(1990, 4, 18)),
                        ("Wayan Surya Putra", relSon, new DateTime(2018, 1, 12))
                    }
                ),

                // --- GRADE G4 - SUPERVISOR (SPV) ---
                (
                    "10003", "Ahmad Fauzi", "OU-IT", "S8 - Specialist", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1991, 2, 18), false,
                    new[]
                    {
                        ("Ratna Sari", relWife, new DateTime(1993, 6, 14)),
                        ("Muhammad Alfatih Fauzi", relSon, new DateTime(2018, 10, 3)),
                        ("Aisyah Humaira Fauzi", relDaughter, new DateTime(2021, 12, 12))
                    }
                ),
                (
                    "10006", "Eko Prasetyo", "OU-ENG", "F7 - Section Head", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1989, 1, 19), false,
                    new[]
                    {
                        ("Maya Indah", relWife, new DateTime(1991, 5, 8)),
                        ("Bagas Adi Prasetyo", relSon, new DateTime(2016, 8, 14)),
                        ("Citra Ayu Prasetyo", relDaughter, new DateTime(2019, 11, 29))
                    }
                ),
                (
                    "10024", "Teguh Wibowo", "OU-MFG", "F5 - Line Head", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1990, 6, 14), false,
                    new[]
                    {
                        ("Sri Handayani", relWife, new DateTime(1992, 9, 28)),
                        ("Pandu Wibowo", relSon, new DateTime(2017, 4, 19))
                    }
                ),
                (
                    "10025", "Yudi Pratama", "OU-QA", "F4 - Technician", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1991, 11, 5), false,
                    new[]
                    {
                        ("Dina Mariana", relWife, new DateTime(1993, 3, 11)),
                        ("Raffi Pratama", relSon, new DateTime(2020, 10, 2))
                    }
                ),
                (
                    "10026", "Aris Munandar", "OU-GA", "F6 - Senior Technician", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "General Affairs Department", "Facility & Transport Section",
                    0m, new DateTime(1990, 4, 22), false,
                    new[]
                    {
                        ("Nurul Hidayati", relWife, new DateTime(1992, 8, 15)),
                        ("Fathan Munandar", relSon, new DateTime(2018, 6, 25))
                    }
                ),
                (
                    "10027", "Mega Silviana", "OU-FIN", "S8 - Section Head", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1992, 8, 19), false,
                    new[]
                    {
                        ("Rian Kurniawan", relHusband, new DateTime(1990, 12, 10)),
                        ("Alena Kurniawan", relDaughter, new DateTime(2021, 3, 16))
                    }
                ),

                // --- GRADE G3 - SENIOR STAFF (STF) ---
                (
                    "10005", "Rina Wulandari", "OU-HRD", "S5 - Staff", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1994, 7, 30), false,
                    new[]
                    {
                        ("Bayu Nugroho", relHusband, new DateTime(1992, 12, 5)),
                        ("Arka Nugroho", relSon, new DateTime(2020, 6, 22))
                    }
                ),
                (
                    "10008", "Agus Setiawan", "OU-SCM", "F5 - Group Head", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1992, 10, 26), false,
                    new[]
                    {
                        ("Novi Rahmawati", relWife, new DateTime(1994, 2, 17)),
                        ("Rafa Setiawan", relSon, new DateTime(2019, 5, 9)),
                        ("Hj. Sumiati", relMother, new DateTime(1962, 7, 20))
                    }
                ),
                (
                    "10020", "Aditya Nugraha", "OU-IT", "S7 - Specialist", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1993, 3, 14), false,
                    new[]
                    {
                        ("Tiara Anjani", relWife, new DateTime(1995, 7, 19)),
                        ("Kenzo Nugraha", relSon, new DateTime(2021, 11, 8))
                    }
                ),
                (
                    "10021", "Kartika Sari", "OU-FIN", "S7 - Section Head", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1994, 5, 12), false,
                    new[]
                    {
                        ("Doni Saputra", relHusband, new DateTime(1992, 1, 25)),
                        ("Dara Saputri", relDaughter, new DateTime(2022, 4, 30))
                    }
                ),
                (
                    "10022", "Rio Febrian", "OU-ENG", "F7 - Specialist", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1993, 9, 8), false,
                    new[]
                    {
                        ("Melisa Anggraini", relWife, new DateTime(1995, 11, 23)),
                        ("Mikha Febrian", relDaughter, new DateTime(2021, 8, 14))
                    }
                ),
                (
                    "10023", "Anisa Rahma", "OU-SCM", "S6 - Staff", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1994, 1, 17), false,
                    new[]
                    {
                        ("Irfan Hakim", relHusband, new DateTime(1992, 4, 10)),
                        ("Syifa Hakim", relDaughter, new DateTime(2022, 9, 1))
                    }
                ),

                // --- GRADE G2 - STAFF (STF) ---
                (
                    "10007", "Sri Wahyuni", "OU-QA", "S1 - Staff", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1996, 4, 11), false,
                    new[]
                    {
                        ("Fajar Ramadhan", relHusband, new DateTime(1995, 8, 2)),
                        ("Zahra Amalia Ramadhan", relDaughter, new DateTime(2022, 1, 15))
                    }
                ),
                (
                    "10009", "Dian Purnamasari", "OU-GA", "S2 - Staff", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "General Affairs Department", "Facility & Transport Section",
                    0m, new DateTime(1997, 12, 3), false,
                    new[]
                    {
                        ("Reza Mahendra", relHusband, new DateTime(1995, 3, 21)),
                        ("Keisya Mahendra", relDaughter, new DateTime(2023, 4, 18))
                    }
                ),
                (
                    "10016", "Gilang Ramadhan", "OU-IT", "S3 - Staff", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1997, 6, 20), false,
                    new[]
                    {
                        ("Annisa Maulida", relWife, new DateTime(1999, 2, 14))
                    }
                ),
                (
                    "10017", "Bayu Kurniawan", "OU-MFG", "S4 - Staff", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1996, 8, 15), false,
                    new[]
                    {
                        ("Siti Fatimah", relWife, new DateTime(1998, 10, 9)),
                        ("Bilal Kurniawan", relSon, new DateTime(2023, 1, 20))
                    }
                ),
                (
                    "10018", "Putri Indah Permata", "OU-FIN", "S0 - Staff", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1998, 3, 27), false,
                    new[]
                    {
                        ("Aldi Wicaksono", relHusband, new DateTime(1996, 7, 12))
                    }
                ),
                (
                    "10019", "Ilham Maulana", "OU-SCM", "F2 - Operator", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1997, 11, 10), false,
                    new[]
                    {
                        ("Laila Novita", relWife, new DateTime(1999, 5, 23))
                    }
                ),

                // --- GRADE G1 - OPERATOR (NS) ---
                (
                    "10010", "Rudi Hermawan", "OU-MFG", "F4 - Group Head", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1998, 6, 15), false,
                    new[]
                    {
                        ("Fitri Handayani", relWife, new DateTime(1999, 9, 10)),
                        ("Arjuna Hermawan", relSon, new DateTime(2023, 8, 5))
                    }
                ),
                (
                    "10011", "Bambang Pamungkas", "OU-MFG", "F0 - Operator", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1999, 1, 22), false,
                    new[]
                    {
                        ("Tri Wahyuningsih", relWife, new DateTime(2001, 4, 15)),
                        ("Gibran Pamungkas", relSon, new DateTime(2024, 2, 10))
                    }
                ),
                (
                    "10012", "Joko Susilo", "OU-MFG", "F3 - Operator", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1998, 10, 5), false,
                    new[]
                    {
                        ("Wulandari", relWife, new DateTime(2000, 1, 18))
                    }
                ),
                (
                    "10013", "Dwi Cahyono", "OU-ENG", "F3 - Group Head", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1999, 4, 18), false,
                    new[]
                    {
                        ("Sri Mulyani", relWife, new DateTime(2001, 8, 25))
                    }
                ),
                (
                    "10014", "Wahyu Hidayat", "OU-ENG", "F5 - Senior Technician", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1997, 8, 30), false,
                    new[]
                    {
                        ("Nur Aini", relWife, new DateTime(1999, 12, 14)),
                        ("Rizki Hidayat", relSon, new DateTime(2023, 6, 1))
                    }
                ),
                (
                    "10015", "Slamet Riyadi", "OU-MFG", "F1 - Operator", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1996, 12, 11), false,
                    new[]
                    {
                        ("Partini", relWife, new DateTime(1998, 5, 20)),
                        ("Budi Riyadi", relSon, new DateTime(2022, 10, 8))
                    }
                ),

                // --- GRADE G7 - GENERAL MANAGER (GM) ---
                (
                    "10035", "Ir. Hartono Soedirdjo", "OU-MFG", "SE - Senior Executive Officer", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1976, 4, 15), false,
                    new[]
                    {
                        ("Dra. Ratnawati Soedirdjo", relWife, new DateTime(1978, 9, 21)),
                        ("Adimas Soedirdjo", relSon, new DateTime(2006, 3, 14)),
                        ("Laksmi Soedirdjo", relDaughter, new DateTime(2010, 8, 25))
                    }
                ),
                (
                    "10036", "Dr. Irwan Syahputra", "OU-SCM", "SE - Senior Executive Officer", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1977, 8, 20), false,
                    new[]
                    {
                        ("Drg. Farida Hanum", relWife, new DateTime(1980, 2, 18)),
                        ("Rafi Syahputra", relSon, new DateTime(2008, 11, 10)),
                        ("Nadine Syahputra", relDaughter, new DateTime(2012, 6, 5))
                    }
                ),
                (
                    "10037", "Haryanto Tanuwijaya", "OU-FIN", "E - Executive Officer", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1975, 11, 3), false,
                    new[]
                    {
                        ("Meilani Tanuwijaya", relWife, new DateTime(1978, 12, 15)),
                        ("Christian Tanuwijaya", relSon, new DateTime(2007, 7, 22))
                    }
                ),
                (
                    "10038", "Bambang Sutedjo", "OU-HRD", "E - Executive Officer", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1974, 2, 28), false,
                    new[]
                    {
                        ("Sri Astuti Sutedjo", relWife, new DateTime(1977, 5, 14)),
                        ("Bagus Sutedjo", relSon, new DateTime(2005, 9, 30))
                    }
                ),

                // --- GRADE G8 - DIRECTOR (DIR - Local) ---
                (
                    "10039", "Ir. Raden Sukoco M.T.", "OU-EXEC", "DIR - Director", "CC-1000 Executive & BOD",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1970, 6, 18), false,
                    new[]
                    {
                        ("Raden Ayu Retno Palupi", relWife, new DateTime(1973, 10, 5)),
                        ("Danang Sukoco", relSon, new DateTime(2002, 1, 12)),
                        ("Sekar Sukoco", relDaughter, new DateTime(2007, 4, 19))
                    }
                ),
                (
                    "10040", "Hendra Gunawan S.E., Ak.", "OU-EXEC", "DIR - Director", "CC-1000 Executive & BOD",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1972, 3, 25), false,
                    new[]
                    {
                        ("Silvia Gunawan", relWife, new DateTime(1975, 7, 14)),
                        ("Nathan Gunawan", relSon, new DateTime(2004, 11, 8))
                    }
                ),
                (
                    "10041", "Dr. H. Soemanto", "OU-EXEC", "VPD - Vice President Director", "CC-1000 Executive & BOD",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1968, 9, 12), false,
                    new[]
                    {
                        ("Hj. Siti Chodijah", relWife, new DateTime(1971, 1, 20)),
                        ("Ahmad Soemanto", relSon, new DateTime(2001, 5, 17))
                    }
                ),
                (
                    "10042", "Prof. Bambang Trihatmodjo", "OU-EXEC", "PRESDIR - President Director", "CC-1000 Executive & BOD",
                    "Board of Directors", "Executive Management Division", "Executive Office Department", "Board Secretariat Section",
                    0m, new DateTime(1967, 12, 8), false,
                    new[]
                    {
                        ("Prof. Endang Trihatmodjo", relWife, new DateTime(1970, 4, 16)),
                        ("Dyah Trihatmodjo", relDaughter, new DateTime(2000, 8, 23))
                    }
                )
            };

            // Generate 108 karyawan lokal tambahan (10043 - 10150) agar total 150 karyawan
            // dan setiap dari 45 grade memiliki 3-4 karyawan beserta data keluarga
            var orgUnits = new (string OuCode, string CostCenter, string Directorate, string Division, string Department, string Section)[]
            {
                ("OU-MFG", "CC-2100 Production", "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section"),
                ("OU-QA", "CC-2200 Quality Assurance", "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section"),
                ("OU-ENG", "CC-2300 Plant Engineering", "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section"),
                ("OU-HRD", "CC-3100 Human Resources & GA", "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section"),
                ("OU-GA", "CC-3100 Human Resources & GA", "Corporate Services & HR Directorate", "Human Capital & GA Division", "General Affairs Department", "Facility & Transport Section"),
                ("OU-IT", "CC-3200 Information Technology", "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section"),
                ("OU-FIN", "CC-4100 Finance & Accounting", "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section"),
                ("OU-SCM", "CC-4200 Supply Chain & Purchasing", "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section")
            };

            var maleFirstNames = new[] { "Andi", "Budi", "Cahyo", "Dedi", "Eka", "Fajar", "Galih", "Hadi", "Indra", "Joko", "Kurnia", "Lukman", "Maman", "Nanda", "Oki", "Putra", "Rama", "Sigit", "Taufik", "Umar", "Vino", "Wawan", "Yoga", "Zaki" };
            var femaleFirstNames = new[] { "Ayu", "Bunga", "Citra", "Dina", "Eka", "Fitri", "Gita", "Hana", "Intan", "Julia", "Kartika", "Lestari", "Maya", "Nadia", "Olivia", "Putri", "Rani", "Sinta", "Tari", "Utami", "Vina", "Wulan", "Yuni", "Zahra" };
            var lastNames = new[] { "Pratama", "Saputra", "Wijaya", "Santoso", "Kusuma", "Hidayat", "Nugroho", "Setiawan", "Permana", "Ramadhan", "Wibowo", "Kurniawan", "Mahendra", "Suryadi", "Purnomo", "Handoko", "Susanto", "Gunawan" };
            var childBoyNames = new[] { "Rafi", "Alvaro", "Kenzi", "Farel", "Bima", "Daffa", "Raka", "Gavin", "Zidan", "Naufal", "Rayyan", "Hafiz" };
            var childGirlNames = new[] { "Aurel", "Naila", "Keyla", "Salsa", "Cinta", "Alisha", "Kinar", "Mikhayla", "Aira", "Shakira", "Nadine", "Queen" };

            var gradeCounts = gradeDefs.ToDictionary(g => g.Name, _ => 0, StringComparer.OrdinalIgnoreCase);
            foreach (var e in employeeSeeds)
            {
                if (gradeCounts.ContainsKey(e.GradeName)) gradeCounts[e.GradeName]++;
            }

            // Target: 150 total employees across 45 grades -> 30 grades with 3, 15 grades with 4
            var gradeTargets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int idx = 0; idx < gradeDefs.Length; idx++)
            {
                gradeTargets[gradeDefs[idx].Name] = idx < 15 ? 4 : 3;
            }

            var extraGradesQueue = new List<string>();
            foreach (var g in gradeDefs)
            {
                int need = Math.Max(0, gradeTargets[g.Name] - gradeCounts[g.Name]);
                for (int k = 0; k < need; k++) extraGradesQueue.Add(g.Name);
            }

            for (int i = 0; i < extraGradesQueue.Count; i++)
            {
                int empNum = 10043 + i;
                bool isMale = (i % 2 == 0);
                var lastName = lastNames[i % lastNames.Length];
                var empName = isMale
                    ? $"{maleFirstNames[i % maleFirstNames.Length]} {lastName}"
                    : $"{femaleFirstNames[i % femaleFirstNames.Length]} {lastName}";
                var spouseName = isMale
                    ? $"{femaleFirstNames[(i + 7) % femaleFirstNames.Length]} {lastName}"
                    : $"{maleFirstNames[(i + 5) % maleFirstNames.Length]} {lastName}";
                var spouseRel = isMale ? relWife : relHusband;

                var org = orgUnits[i % orgUnits.Length];
                var birthYear = 1978 + (i % 20);
                var birthDate = new DateTime(birthYear, (i % 12) + 1, (i % 27) + 1);
                var spouseBirth = new DateTime(birthYear + (isMale ? 2 : -2), ((i + 3) % 12) + 1, ((i + 5) % 27) + 1);

                var famList = new List<(string FamName, FamilyRelation Relation, DateTime BirthDate)>
                {
                    (spouseName, spouseRel, spouseBirth),
                    ($"{childBoyNames[i % childBoyNames.Length]} {lastName}", relSon, new DateTime(Math.Min(2023, birthYear + 26), ((i + 4) % 12) + 1, ((i + 9) % 27) + 1))
                };
                if (i % 3 != 0)
                {
                    famList.Add(($"{childGirlNames[i % childGirlNames.Length]} {lastName}", relDaughter, new DateTime(Math.Min(2024, birthYear + 29), ((i + 8) % 12) + 1, ((i + 13) % 27) + 1)));
                }

                employeeSeeds.Add((
                    empNum.ToString(),
                    empName,
                    org.OuCode,
                    extraGradesQueue[i],
                    org.CostCenter,
                    org.Directorate,
                    org.Division,
                    org.Department,
                    org.Section,
                    0m,
                    birthDate,
                    false,
                    famList.ToArray()
                ));
            }

            static int CalculateAge(DateTime birthDate)
            {
                var today = DateTime.Today;
                int age = today.Year - birthDate.Year;
                if (birthDate.Date > today.AddYears(-age)) age--;
                return age;
            }

            var existingEmployees = db.Employee
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.EmployeeNo.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var existingFamilies = db.EmployeeFamily
                .Where(x => !x.IsDeleted)
                .ToList();

            var existingExpatriats = db.Expatriat
                .Where(x => !x.IsDeleted)
                .Select(x => x.EmployeeId)
                .ToHashSet();

            var currentYear = DateTime.Now.Year.ToString();
            var existingLimits = db.ReimbursementLimit
                .Where(x => !x.IsDeleted && x.FiscalYear == currentYear && x.EmployeeId.HasValue)
                .Select(x => x.EmployeeId.Value)
                .ToHashSet();

            foreach (var item in employeeSeeds)
            {
                if (!existingEmployees.TryGetValue(item.EmployeeNo, out var emp))
                {
                    emp = new Employee
                    {
                        Id = Guid.NewGuid(),
                        EmployeeNo = item.EmployeeNo,
                        EmployeeName = item.EmployeeName,
                        OuCode = item.OuCode,
                        GradeId = existingGrades[item.GradeName].Id,
                        CostCenterId = existingCostCenters[item.CostCenterName].Id,
                        DirectorateId = existingDirectorates[item.DirectorateName].Id,
                        DivisionId = existingDivisions[item.DivisionName].Id,
                        DepartmentId = existingDepartments[item.DepartmentName].Id,
                        SectionId = existingSections[item.SectionName].Id,
                        YearlyBudget = item.YearlyBudget,
                        BirthDate = item.BirthDate,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Employee.Add(emp);
                    existingEmployees[item.EmployeeNo] = emp;
                }
                else
                {
                    if (existingGrades.TryGetValue(item.GradeName, out var newGrade))
                    {
                        emp.GradeId = newGrade.Id;
                    }
                }

                // Jika karyawan adalah Expatriat (luar negeri), pastikan masuk ke tabel Expatriat
                if (item.IsExpatriat && !existingExpatriats.Contains(emp.Id))
                {
                    db.Expatriat.Add(new Expatriat
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = emp.Id,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    });
                    existingExpatriats.Add(emp.Id);
                }

                // Pastikan data Self (karyawan sendiri) ada di EmployeeFamily agar terintegrasi dengan Patient Lookup
                bool hasSelf = existingFamilies.Any(f =>
                    f.EmployeeId == emp.Id &&
                    (f.FamilyRelationId == relSelf.Id || string.Equals(f.Name, emp.EmployeeName, StringComparison.OrdinalIgnoreCase)));

                if (!hasSelf)
                {
                    var selfFam = new EmployeeFamily
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = emp.Id,
                        FamilyRelationId = relSelf.Id,
                        Name = emp.EmployeeName,
                        BirthDate = item.BirthDate,
                        Age = CalculateAge(item.BirthDate),
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.EmployeeFamily.Add(selfFam);
                    existingFamilies.Add(selfFam);
                }

                // Tambahkan anggota keluarga (Wife/Husband, Son/Daughter, Father/Mother)
                foreach (var (famName, relation, famBirthDate) in item.Families)
                {
                    bool exists = existingFamilies.Any(f =>
                        f.EmployeeId == emp.Id &&
                        string.Equals(f.Name?.Trim(), famName.Trim(), StringComparison.OrdinalIgnoreCase));

                    if (!exists)
                    {
                        var fam = new EmployeeFamily
                        {
                            Id = Guid.NewGuid(),
                            EmployeeId = emp.Id,
                            FamilyRelationId = relation.Id,
                            Name = famName,
                            BirthDate = famBirthDate,
                            Age = CalculateAge(famBirthDate),
                            IsDeleted = false,
                            DateCreated = now,
                            CreatedBy = createdBy
                        };
                        db.EmployeeFamily.Add(fam);
                        existingFamilies.Add(fam);
                    }
                }

                // Seed ReimbursementLimit tahun berjalan agar terintegrasi dengan halaman Reimbursement Limit & Request
                if (!existingLimits.Contains(emp.Id))
                {
                    db.ReimbursementLimit.Add(new ReimbursementLimit
                    {
                        Id = Guid.NewGuid(),
                        EmployeeId = emp.Id,
                        FiscalYear = currentYear,
                        RemainingLimit = emp.YearlyBudget,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    });
                    existingLimits.Add(emp.Id);
                }
            }

            // 9. Seed konfigurasi pendukung (GlassesBenefitConfig, CoverageConfig, RoomEntitlementConfig, MedicalBudget) jika masih kosong
            if (!db.GlassesBenefitConfig.Any(x => !x.IsDeleted))
            {
                db.GlassesBenefitConfig.Add(new GlassesBenefitConfig
                {
                    Id = Guid.NewGuid(),
                    FrameLimit = 1500000m,
                    FramePeriodYears = 2,
                    LensLimit = 1000000m,
                    LensPeriodYears = 1,
                    IsActive = true,
                    IsDeleted = false,
                    DateCreated = now,
                    CreatedBy = createdBy
                });
            }

            if (!db.CoverageConfig.Any(x => !x.IsDeleted))
            {
                db.CoverageConfig.Add(new CoverageConfig
                {
                    Id = Guid.NewGuid(),
                    AllowEmployee = true,
                    AllowWife = true,
                    AllowHusband = true,
                    MaxChildren = 3,
                    IsActive = true,
                    IsDeleted = false,
                    DateCreated = now,
                    CreatedBy = createdBy
                });
            }

            if (!db.RoomEntitlementConfig.Any(x => !x.IsDeleted))
            {
                var roomConfigs = new (string Classification, string RoomClass, int MaxDays)[]
                {
                    ("Staff", "Kelas I", 30),
                    ("Manajer Dept", "VIP", 60),
                    ("Manajer", "VIP", 60),
                    ("Directure", "VVIP / Suite", 90),
                    ("Director", "VVIP / Suite", 90),
                    ("Expatriat", "VVIP / Suite", 90)
                };

                foreach (var (cls, roomClass, maxDays) in roomConfigs)
                {
                    db.RoomEntitlementConfig.Add(new RoomEntitlementConfig
                    {
                        Id = Guid.NewGuid(),
                        Classification = cls,
                        RoomClass = roomClass,
                        MaxInpatientDays = maxDays,
                        IsActive = true,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    });
                }
            }

            if (!db.MedicalBudget.Any(x => !x.IsDeleted))
            {
                var yearStart = new DateTime(DateTime.Now.Year, 1, 1);
                var yearEnd = new DateTime(DateTime.Now.Year, 12, 31);
                var budgets = new (string Name, decimal Amount)[]
                {
                    ("Outpatient Budget - Staff", 7500000m),
                    ("Outpatient Budget - Supervisor", 12000000m),
                    ("Outpatient Budget - Manager", 18000000m),
                    ("Outpatient Budget - Expatriat / Director", 45000000m)
                };

                foreach (var (name, amount) in budgets)
                {
                    db.MedicalBudget.Add(new MedicalBudget
                    {
                        Id = Guid.NewGuid(),
                        MedicalName = name,
                        Budget = amount,
                        ValidFrom = yearStart,
                        ValidTo = yearEnd,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    });
                }
            }

            db.SaveChanges();
        }

        private static void SeedDefaultMenus(DataContext db)
        {
            var now = DateTime.Now;
            const string createdBy = "System";

            // Sinkronisasi nama controller menu lama jika sudah terlanjur tersimpan di DB
            var legacyRecapMenus = db.Menu
                .Where(x => !x.IsDeleted && x.MenuController == "ReimbursementRecap")
                .ToList();
            if (legacyRecapMenus.Any())
            {
                foreach (var m in legacyRecapMenus)
                {
                    m.MenuController = "RecapReimbursement";
                }
                db.SaveChanges();
            }

            // Pastikan menu Receipt File tersedia apabila DB sudah pernah di-seed sebelumnya
            if (db.Menu.Any(x => !x.IsDeleted))
            {
                bool hasReceiptFileMenu = db.Menu.Any(x => !x.IsDeleted && x.MenuController == "ReceiptFile" && x.Type == "Screen");
                if (!hasReceiptFileMenu)
                {
                    var parentMenu = db.Menu.FirstOrDefault(x => !x.IsDeleted && x.Type == "Menu" && x.MenuName == "Reimbursement Request")
                                  ?? db.Menu.FirstOrDefault(x => !x.IsDeleted && x.Type == "Menu" && x.MenuName == "Medical Reimbursement");

                    if (parentMenu != null)
                    {
                        var screenId = Guid.NewGuid();
                        var receiptMenu = new Menu
                        {
                            Id = screenId,
                            ParentId = parentMenu.Id,
                            MenuName = "Receipt File",
                            MenuArea = "MedicalReimbursement",
                            MenuController = "ReceiptFile",
                            MenuAction = "Index",
                            MenuIcon = "fa fa-circle",
                            MenuSeq = 6,
                            Type = "Screen",
                            Active = true,
                            IsDeleted = false,
                            DateCreated = now,
                            CreatedBy = createdBy
                        };
                        db.Menu.Add(receiptMenu);

                        string[] btnNames = { "Add", "Update", "Delete" };
                        for (int i = 0; i < btnNames.Length; i++)
                        {
                            db.Menu.Add(new Menu
                            {
                                Id = Guid.NewGuid(),
                                ParentId = screenId,
                                MenuName = btnNames[i],
                                MenuSeq = i,
                                Type = "Button",
                                Active = true,
                                IsDeleted = false,
                                DateCreated = now,
                                CreatedBy = createdBy
                            });
                        }
                        db.SaveChanges();
                    }
                }
                return;
            }
            var menus = new List<Menu>();

            var rootMr = new Menu
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                MenuName = "Medical Reimbursement",
                MenuIcon = "fa fa-medkit",
                MenuSeq = 1,
                Type = "Menu",
                Active = true,
                IsDeleted = false,
                DateCreated = now,
                CreatedBy = createdBy
            };
            var rootAdm = new Menu
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111102"),
                MenuName = "Administration",
                MenuIcon = "fa fa-cogs",
                MenuSeq = 2,
                Type = "Menu",
                Active = true,
                IsDeleted = false,
                DateCreated = now,
                CreatedBy = createdBy
            };

            menus.Add(rootMr);
            menus.Add(rootAdm);

            void AddScreen(Guid parentId, string name, string controller, int seq, string icon)
            {
                var screenId = Guid.NewGuid();
                menus.Add(new Menu
                {
                    Id = screenId,
                    ParentId = parentId,
                    MenuName = name,
                    MenuArea = "MedicalReimbursement",
                    MenuController = controller,
                    MenuAction = "Index",
                    MenuIcon = icon,
                    MenuSeq = seq,
                    Type = "Screen",
                    Active = true,
                    IsDeleted = false,
                    DateCreated = now,
                    CreatedBy = createdBy
                });

                string[] buttons = { "Add", "Update", "Delete" };
                for (int i = 0; i < buttons.Length; i++)
                {
                    menus.Add(new Menu
                    {
                        Id = Guid.NewGuid(),
                        ParentId = screenId,
                        MenuName = buttons[i],
                        MenuSeq = i,
                        Type = "Button",
                        Active = true,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    });
                }
            }

            AddScreen(rootMr.Id, "Reimbursement Request", "ReimbursementRequest", 1, "fa fa-file-invoice-dollar");
            AddScreen(rootMr.Id, "Reimbursement Recap", "RecapReimbursement", 2, "fa fa-receipt");
            AddScreen(rootMr.Id, "Guarantee Letter", "GuaranteeLetter", 3, "fa fa-envelope-open-text");
            AddScreen(rootMr.Id, "Expatriat", "Expatriat", 4, "fa fa-globe");
            AddScreen(rootMr.Id, "Cost Code", "CostCode", 5, "fa fa-tags");
            AddScreen(rootMr.Id, "Disease Category", "DiseaseCategory", 6, "fa fa-heartbeat");
            AddScreen(rootMr.Id, "Diagnose", "Diagnose", 7, "fa fa-stethoscope");
            AddScreen(rootMr.Id, "Medical Provider", "MedicalProvider", 8, "fa fa-hospital");
            AddScreen(rootMr.Id, "Family Relation", "FamilyRelation", 9, "fa fa-users");
            AddScreen(rootMr.Id, "Employee", "Employee", 10, "fa fa-id-card");
            AddScreen(rootMr.Id, "Employee Family", "EmployeeFamily", 11, "fa fa-user-friends");
            AddScreen(rootMr.Id, "Grade", "Grade", 12, "fa fa-layer-group");
            AddScreen(rootMr.Id, "Data Role", "DataRole", 13, "fa fa-user-shield");
            AddScreen(rootMr.Id, "Reimbursement Limit", "ReimbursementLimit", 14, "fa fa-calculator");
            AddScreen(rootMr.Id, "Medical Budget", "MedicalBudget", 15, "fa fa-wallet");
            AddScreen(rootMr.Id, "Coverage Config", "CoverageConfig", 16, "fa fa-sliders-h");
            AddScreen(rootMr.Id, "Glasses Benefit Config", "GlassesBenefitConfig", 17, "fa fa-glasses");
            AddScreen(rootMr.Id, "Room Entitlement Config", "RoomEntitlementConfig", 18, "fa fa-bed");
            AddScreen(rootMr.Id, "Report Reimbursement", "ReportReimbursement", 19, "fa fa-chart-line");
            AddScreen(rootMr.Id, "Receipt File", "ReceiptFile", 20, "fa fa-file-invoice");

            AddScreen(rootAdm.Id, "Menu Management", "Menu", 1, "fa fa-list");
            AddScreen(rootAdm.Id, "Role Management", "Role", 2, "fa fa-user-tag");
            AddScreen(rootAdm.Id, "User Management", "User", 3, "fa fa-user");

            db.Menu.AddRange(menus);
            db.SaveChanges();
        }

        private static List<List<string>> ReadCsvRecords(string text)
        {
            var records = new List<List<string>>();
            var row = new List<string>();
            var current = new System.Text.StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < text.Length && text[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    row.Add(current.ToString());
                    current.Clear();
                }
                else if ((c == '\r' || c == '\n') && !inQuotes)
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }
                    row.Add(current.ToString());
                    current.Clear();
                    if (row.Any(cell => !string.IsNullOrWhiteSpace(cell)))
                    {
                        records.Add(row);
                    }
                    row = new List<string>();
                }
                else
                {
                    current.Append(c);
                }
            }

            if (current.Length > 0 || row.Count > 0)
            {
                row.Add(current.ToString());
                if (row.Any(cell => !string.IsNullOrWhiteSpace(cell)))
                {
                    records.Add(row);
                }
            }

            return records;
        }
    }
}
