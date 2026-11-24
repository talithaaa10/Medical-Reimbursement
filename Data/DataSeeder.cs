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
            var gradeDefs = new (string Name, string Classification, string CodeCl)[]
            {
                // s1-s8 -> staff -> ST
                ("S1", "Staff", "ST"),
                ("S2", "Staff", "ST"),
                ("S3", "Staff", "ST"),
                ("S4", "Staff", "ST"),
                ("S5", "Staff", "ST"),
                ("S6", "Staff", "ST"),
                ("S7", "Staff", "ST"),
                ("S8", "Staff", "ST"),

                // f1-f8 -> staff -> ST
                ("F1", "Staff", "ST"),
                ("F2", "Staff", "ST"),
                ("F3", "Staff", "ST"),
                ("F4", "Staff", "ST"),
                ("F5", "Staff", "ST"),
                ("F6", "Staff", "ST"),
                ("F7", "Staff", "ST"),
                ("F8", "Staff", "ST"),

                // m1-m3 -> manajer dept -> M
                ("M1", "Manajer Dept", "M"),
                ("M2", "Manajer Dept", "M"),
                ("M3", "Manajer Dept", "M"),

                // eo -> manajer -> eo
                ("EO", "Manajer", "eo"),

                // dir -> directure -> dir
                ("DIR", "Directure", "dir"),

                // expt -> exptriat -> EXPT
                ("EXPT", "Expatriat", "EXPT")
            };

            // Soft-delete grade lama (G1 - G8) agar UI Grade bersih
            var oldGrades = db.Grade.Where(x => !x.IsDeleted && (
                x.Name.StartsWith("G1") || x.Name.StartsWith("G2") ||
                x.Name.StartsWith("G3") || x.Name.StartsWith("G4") ||
                x.Name.StartsWith("G5") || x.Name.StartsWith("G6") ||
                x.Name.StartsWith("G7") || x.Name.StartsWith("G8"))).ToList();
            foreach (var og in oldGrades)
            {
                og.IsDeleted = true;
            }
            db.SaveChanges();

            var existingGrades = db.Grade
                .Where(x => !x.IsDeleted)
                .ToList()
                .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            foreach (var (gName, classification, codeCl) in gradeDefs)
            {
                if (!existingGrades.ContainsKey(gName))
                {
                    var grade = new Grade
                    {
                        Id = Guid.NewGuid(),
                        Name = gName,
                        Classification = classification,
                        CodeCl = codeCl,
                        IsDeleted = false,
                        DateCreated = now,
                        CreatedBy = createdBy
                    };
                    db.Grade.Add(grade);
                    existingGrades[gName] = grade;
                }
                else
                {
                    existingGrades[gName].Classification = classification;
                    existingGrades[gName].CodeCl = codeCl;
                }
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

            // 8. Seed Employee (Lokal & Luar Negeri / Expatriat di level Director / Manager)
            var employeeSeeds = new (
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
            )[]
            {
                // ================= KARYAWAN LOKAL (EMP001 - EMP042) =================
                // --- GRADE G6 - MANAGER (MGR) ---
                (
                    "10001", "Budi Santoso", "OU-HRD", "M3", "CC-3100 Human Resources & GA",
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
                    "10004", "Hendra Wijaya", "OU-MFG", "M3", "CC-2100 Production",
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
                    "10032", "Dimas Arya", "OU-IT", "M3", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1985, 8, 12), false,
                    new[]
                    {
                        ("Sari Puspita", relWife, new DateTime(1987, 4, 18)),
                        ("Aldi Pratama Arya", relSon, new DateTime(2013, 7, 22))
                    }
                ),
                (
                    "10033", "Gunawan Wibisono", "OU-ENG", "M3", "CC-2300 Plant Engineering",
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
                    "10034", "Ratna Juwita", "OU-FIN", "M3", "CC-4100 Finance & Accounting",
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
                    "10002", "Dewi Lestari", "OU-FIN", "M1", "CC-4100 Finance & Accounting",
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
                    "10028", "Anton Wijaya", "OU-MFG", "M1", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1987, 5, 16), false,
                    new[]
                    {
                        ("Veronica Tan", relWife, new DateTime(1989, 8, 20)),
                        ("Justin Wijaya", relSon, new DateTime(2016, 11, 14))
                    }
                ),
                (
                    "10029", "Ferry Irawan", "OU-ENG", "M1", "CC-2300 Plant Engineering",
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
                    "10030", "Maya Safitri", "OU-HRD", "M1", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1989, 2, 10), false,
                    new[]
                    {
                        ("Indra Gunawan", relHusband, new DateTime(1987, 9, 15)),
                        ("Keisha Safitri Gunawan", relDaughter, new DateTime(2017, 5, 4))
                    }
                ),
                (
                    "10031", "Surya Dharma", "OU-SCM", "M1", "CC-4200 Supply Chain & Purchasing",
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
                    "10003", "Ahmad Fauzi", "OU-IT", "S8", "CC-3200 Information Technology",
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
                    "10006", "Eko Prasetyo", "OU-ENG", "S8", "CC-2300 Plant Engineering",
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
                    "10024", "Teguh Wibowo", "OU-MFG", "S8", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1990, 6, 14), false,
                    new[]
                    {
                        ("Sri Handayani", relWife, new DateTime(1992, 9, 28)),
                        ("Pandu Wibowo", relSon, new DateTime(2017, 4, 19))
                    }
                ),
                (
                    "10025", "Yudi Pratama", "OU-QA", "S8", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1991, 11, 5), false,
                    new[]
                    {
                        ("Dina Mariana", relWife, new DateTime(1993, 3, 11)),
                        ("Raffi Pratama", relSon, new DateTime(2020, 10, 2))
                    }
                ),
                (
                    "10026", "Aris Munandar", "OU-GA", "S8", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "General Affairs Department", "Facility & Transport Section",
                    0m, new DateTime(1990, 4, 22), false,
                    new[]
                    {
                        ("Nurul Hidayati", relWife, new DateTime(1992, 8, 15)),
                        ("Fathan Munandar", relSon, new DateTime(2018, 6, 25))
                    }
                ),
                (
                    "10027", "Mega Silviana", "OU-FIN", "S8", "CC-4100 Finance & Accounting",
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
                    "10005", "Rina Wulandari", "OU-HRD", "S5", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1994, 7, 30), false,
                    new[]
                    {
                        ("Bayu Nugroho", relHusband, new DateTime(1992, 12, 5)),
                        ("Arka Nugroho", relSon, new DateTime(2020, 6, 22))
                    }
                ),
                (
                    "10008", "Agus Setiawan", "OU-SCM", "S5", "CC-4200 Supply Chain & Purchasing",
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
                    "10020", "Aditya Nugraha", "OU-IT", "S5", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1993, 3, 14), false,
                    new[]
                    {
                        ("Tiara Anjani", relWife, new DateTime(1995, 7, 19)),
                        ("Kenzo Nugraha", relSon, new DateTime(2021, 11, 8))
                    }
                ),
                (
                    "10021", "Kartika Sari", "OU-FIN", "S5", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1994, 5, 12), false,
                    new[]
                    {
                        ("Doni Saputra", relHusband, new DateTime(1992, 1, 25)),
                        ("Dara Saputri", relDaughter, new DateTime(2022, 4, 30))
                    }
                ),
                (
                    "10022", "Rio Febrian", "OU-ENG", "S5", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1993, 9, 8), false,
                    new[]
                    {
                        ("Melisa Anggraini", relWife, new DateTime(1995, 11, 23)),
                        ("Mikha Febrian", relDaughter, new DateTime(2021, 8, 14))
                    }
                ),
                (
                    "10023", "Anisa Rahma", "OU-SCM", "S5", "CC-4200 Supply Chain & Purchasing",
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
                    "10007", "Sri Wahyuni", "OU-QA", "S3", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1996, 4, 11), false,
                    new[]
                    {
                        ("Fajar Ramadhan", relHusband, new DateTime(1995, 8, 2)),
                        ("Zahra Amalia Ramadhan", relDaughter, new DateTime(2022, 1, 15))
                    }
                ),
                (
                    "10009", "Dian Purnamasari", "OU-GA", "S3", "CC-3100 Human Resources & GA",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "General Affairs Department", "Facility & Transport Section",
                    0m, new DateTime(1997, 12, 3), false,
                    new[]
                    {
                        ("Reza Mahendra", relHusband, new DateTime(1995, 3, 21)),
                        ("Keisya Mahendra", relDaughter, new DateTime(2023, 4, 18))
                    }
                ),
                (
                    "10016", "Gilang Ramadhan", "OU-IT", "S3", "CC-3200 Information Technology",
                    "Corporate Services & HR Directorate", "Information Technology Division", "IT Infrastructure & System Department", "Application Development Section",
                    0m, new DateTime(1997, 6, 20), false,
                    new[]
                    {
                        ("Annisa Maulida", relWife, new DateTime(1999, 2, 14))
                    }
                ),
                (
                    "10017", "Bayu Kurniawan", "OU-MFG", "S3", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1996, 8, 15), false,
                    new[]
                    {
                        ("Siti Fatimah", relWife, new DateTime(1998, 10, 9)),
                        ("Bilal Kurniawan", relSon, new DateTime(2023, 1, 20))
                    }
                ),
                (
                    "10018", "Putri Indah Permata", "OU-FIN", "S3", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1998, 3, 27), false,
                    new[]
                    {
                        ("Aldi Wicaksono", relHusband, new DateTime(1996, 7, 12))
                    }
                ),
                (
                    "10019", "Ilham Maulana", "OU-SCM", "S3", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1997, 11, 10), false,
                    new[]
                    {
                        ("Laila Novita", relWife, new DateTime(1999, 5, 23))
                    }
                ),

                // --- GRADE G1 - OPERATOR (NS) ---
                (
                    "10010", "Rudi Hermawan", "OU-MFG", "F1", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1998, 6, 15), false,
                    new[]
                    {
                        ("Fitri Handayani", relWife, new DateTime(1999, 9, 10)),
                        ("Arjuna Hermawan", relSon, new DateTime(2023, 8, 5))
                    }
                ),
                (
                    "10011", "Bambang Pamungkas", "OU-MFG", "F1", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1999, 1, 22), false,
                    new[]
                    {
                        ("Tri Wahyuningsih", relWife, new DateTime(2001, 4, 15)),
                        ("Gibran Pamungkas", relSon, new DateTime(2024, 2, 10))
                    }
                ),
                (
                    "10012", "Joko Susilo", "OU-MFG", "F1", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1998, 10, 5), false,
                    new[]
                    {
                        ("Wulandari", relWife, new DateTime(2000, 1, 18))
                    }
                ),
                (
                    "10013", "Dwi Cahyono", "OU-ENG", "F1", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1999, 4, 18), false,
                    new[]
                    {
                        ("Sri Mulyani", relWife, new DateTime(2001, 8, 25))
                    }
                ),
                (
                    "10014", "Wahyu Hidayat", "OU-ENG", "F1", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1997, 8, 30), false,
                    new[]
                    {
                        ("Nur Aini", relWife, new DateTime(1999, 12, 14)),
                        ("Rizki Hidayat", relSon, new DateTime(2023, 6, 1))
                    }
                ),
                (
                    "10015", "Slamet Riyadi", "OU-MFG", "F1", "CC-2100 Production",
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
                    "10035", "Ir. Hartono Soedirdjo", "OU-MFG", "EO", "CC-2100 Production",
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
                    "10036", "Dr. Irwan Syahputra", "OU-SCM", "EO", "CC-4200 Supply Chain & Purchasing",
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
                    "10037", "Haryanto Tanuwijaya", "OU-FIN", "EO", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1975, 11, 3), false,
                    new[]
                    {
                        ("Meilani Tanuwijaya", relWife, new DateTime(1978, 12, 15)),
                        ("Christian Tanuwijaya", relSon, new DateTime(2007, 7, 22))
                    }
                ),
                (
                    "10038", "Bambang Sutedjo", "OU-HRD", "EO", "CC-3100 Human Resources & GA",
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
                    "10039", "Ir. Raden Sukoco M.T.", "OU-EXEC", "DIR", "CC-1000 Executive & BOD",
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
                    "10040", "Hendra Gunawan S.E., Ak.", "OU-EXEC", "DIR", "CC-1000 Executive & BOD",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1972, 3, 25), false,
                    new[]
                    {
                        ("Silvia Gunawan", relWife, new DateTime(1975, 7, 14)),
                        ("Nathan Gunawan", relSon, new DateTime(2004, 11, 8))
                    }
                ),
                (
                    "10041", "Dr. H. Soemanto", "OU-EXEC", "DIR", "CC-1000 Executive & BOD",
                    "Corporate Services & HR Directorate", "Human Capital & GA Division", "Human Resources Department", "HR Operations & Payroll Section",
                    0m, new DateTime(1968, 9, 12), false,
                    new[]
                    {
                        ("Hj. Siti Chodijah", relWife, new DateTime(1971, 1, 20)),
                        ("Ahmad Soemanto", relSon, new DateTime(2001, 5, 17))
                    }
                ),
                (
                    "10042", "Prof. Bambang Trihatmodjo", "OU-EXEC", "DIR", "CC-1000 Executive & BOD",
                    "Board of Directors", "Executive Management Division", "Executive Office Department", "Board Secretariat Section",
                    0m, new DateTime(1967, 12, 8), false,
                    new[]
                    {
                        ("Prof. Endang Trihatmodjo", relWife, new DateTime(1970, 4, 16)),
                        ("Dyah Trihatmodjo", relDaughter, new DateTime(2000, 8, 23))
                    }
                ),

                // ================= KARYAWAN LUAR NEGERI / EXPATRIAT (EXPT001 - EXPT014) =================
                // --- EXPATRIAT G8 - DIRECTOR ---
                (
                    "20001", "Kenji Takahashi", "OU-BOD", "EXPT", "CC-1000 Executive & BOD",
                    "Board of Directors", "Executive Management Division", "Executive Office Department", "Board Secretariat Section",
                    0m, new DateTime(1975, 3, 12), true,
                    new[]
                    {
                        ("Yuki Takahashi", relWife, new DateTime(1978, 7, 19)),
                        ("Haruto Takahashi", relSon, new DateTime(2008, 4, 22)),
                        ("Sakura Takahashi", relDaughter, new DateTime(2011, 10, 14))
                    }
                ),
                (
                    "20002", "Hiroshi Yamamoto", "OU-MFG", "EXPT", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1977, 8, 25), true,
                    new[]
                    {
                        ("Aiko Yamamoto", relWife, new DateTime(1980, 11, 3)),
                        ("Ren Yamamoto", relSon, new DateTime(2010, 1, 18)),
                        ("Hina Yamamoto", relDaughter, new DateTime(2014, 6, 30))
                    }
                ),
                (
                    "20005", "Michael Anderson", "OU-FIN", "EXPT", "CC-4100 Finance & Accounting",
                    "Finance & Commercial Directorate", "Finance & Accounting Division", "Finance & Tax Department", "Accounting & Treasury Section",
                    0m, new DateTime(1976, 6, 20), true,
                    new[]
                    {
                        ("Sarah Anderson", relWife, new DateTime(1979, 10, 11)),
                        ("Ethan Anderson", relSon, new DateTime(2009, 12, 4)),
                        ("Olivia Anderson", relDaughter, new DateTime(2013, 3, 25))
                    }
                ),
                (
                    "20012", "David Miller", "OU-BOD", "EXPT", "CC-1000 Executive & BOD",
                    "Board of Directors", "Executive Management Division", "Executive Office Department", "Board Secretariat Section",
                    0m, new DateTime(1974, 9, 15), true,
                    new[]
                    {
                        ("Emma Miller", relWife, new DateTime(1977, 3, 24)),
                        ("James Miller", relSon, new DateTime(2008, 8, 19)),
                        ("Sophia Miller", relDaughter, new DateTime(2012, 1, 30))
                    }
                ),
                (
                    "20013", "Klaus Schneider", "OU-MFG", "EXPT", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1973, 5, 8), true,
                    new[]
                    {
                        ("Helga Schneider", relWife, new DateTime(1976, 11, 12)),
                        ("Lukas Schneider", relSon, new DateTime(2007, 2, 17))
                    }
                ),
                (
                    "20014", "Lee Seung-Woo", "OU-BOD", "EXPT", "CC-1000 Executive & BOD",
                    "Board of Directors", "Executive Management Division", "Executive Office Department", "Board Secretariat Section",
                    0m, new DateTime(1975, 10, 30), true,
                    new[]
                    {
                        ("Choi Ji-Woo", relWife, new DateTime(1978, 4, 15)),
                        ("Lee Min-Ho", relSon, new DateTime(2009, 7, 21))
                    }
                ),

                // --- EXPATRIAT G7 - GENERAL MANAGER ---
                (
                    "20003", "Takeshi Sato", "OU-ENG", "EXPT", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1980, 1, 9), true,
                    new[]
                    {
                        ("Emi Sato", relWife, new DateTime(1983, 5, 16)),
                        ("Kaito Sato", relSon, new DateTime(2013, 9, 8))
                    }
                ),
                (
                    "20009", "Hans Weber", "OU-ENG", "EXPT", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1979, 7, 14), true,
                    new[]
                    {
                        ("Greta Weber", relWife, new DateTime(1982, 10, 20)),
                        ("Felix Weber", relSon, new DateTime(2014, 5, 11))
                    }
                ),
                (
                    "20010", "Robert Taylor", "OU-SCM", "EXPT", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1981, 4, 22), true,
                    new[]
                    {
                        ("Jennifer Taylor", relWife, new DateTime(1983, 8, 15)),
                        ("William Taylor", relSon, new DateTime(2015, 11, 28))
                    }
                ),
                (
                    "20011", "Antoine Bernard", "OU-QA", "EXPT", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1980, 9, 18), true,
                    new[]
                    {
                        ("Claire Bernard", relWife, new DateTime(1983, 1, 25)),
                        ("Lucas Bernard", relSon, new DateTime(2013, 4, 16))
                    }
                ),

                // --- EXPATRIAT G6 - MANAGER ---
                (
                    "20004", "Park Ji-Hoon", "OU-QA", "EXPT", "CC-2200 Quality Assurance",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Quality Assurance Department", "Quality Control Section",
                    0m, new DateTime(1983, 11, 14), true,
                    new[]
                    {
                        ("Kim Soo-Jin", relWife, new DateTime(1985, 2, 27)),
                        ("Park Min-Jun", relSon, new DateTime(2014, 8, 12)),
                        ("Park Seo-Yeon", relDaughter, new DateTime(2017, 4, 5))
                    }
                ),
                (
                    "20006", "Chen Wei-Ming", "OU-SCM", "EXPT", "CC-4200 Supply Chain & Purchasing",
                    "Finance & Commercial Directorate", "Supply Chain & Procurement Division", "Purchasing & Logistics Department", "Material Control Section",
                    0m, new DateTime(1984, 4, 2), true,
                    new[]
                    {
                        ("Lin Mei-Ling", relWife, new DateTime(1986, 9, 15)),
                        ("Chen Yu-Xuan", relDaughter, new DateTime(2016, 5, 20))
                    }
                ),
                (
                    "20007", "Shinichi Kudo", "OU-MFG", "EXPT", "CC-2100 Production",
                    "Manufacturing & Engineering Directorate", "Production & Quality Division", "Production Department", "Assembly Line 1 Section",
                    0m, new DateTime(1985, 5, 4), true,
                    new[]
                    {
                        ("Ran Mouri", relWife, new DateTime(1986, 10, 1)),
                        ("Conan Kudo", relSon, new DateTime(2016, 8, 18))
                    }
                ),
                (
                    "20008", "Kim Min-Seok", "OU-ENG", "EXPT", "CC-2300 Plant Engineering",
                    "Manufacturing & Engineering Directorate", "Engineering & Maintenance Division", "Plant Engineering Department", "Mechanical & Electrical Section",
                    0m, new DateTime(1984, 12, 19), true,
                    new[]
                    {
                        ("Park Ji-Eun", relWife, new DateTime(1987, 3, 22)),
                        ("Kim Ha-Neul", relDaughter, new DateTime(2017, 9, 14))
                    }
                )
            };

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
