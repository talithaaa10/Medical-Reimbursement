using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Services
{
    public class SynchronizeDataService
    {
        private readonly SunfishService sunfishService;
        private readonly DataContext db;

        public SynchronizeDataService(SunfishService sunfishService, DataContext db)
        {
            this.sunfishService = sunfishService;
            this.db = db;
        }
        public void Synchronize()
        {
            var families = sunfishService.GetAllListFamily();
            var employees = sunfishService.GetList();

            var folderPath = @"C:\logs";
            Directory.CreateDirectory(folderPath);

            var fileName = $"employee_family_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            var fullPath = Path.Combine(folderPath, fileName);

            string Normalize(string value)
            {
                return value?.Trim();
            }

            string NormalizeKey(string value)
            {
                return value?.Trim().ToLower();
            }

            string GetEffectiveDivisionName(string divisionName, string departmentName)
            {
                if (!string.IsNullOrWhiteSpace(divisionName))
                {
                    return Normalize(divisionName);
                }

                return Normalize(departmentName);
            }

            //string MapRelation(string relation)
            //{
            //    relation = Normalize(relation);

            //    if (relation == "Daughter" || relation == "Son")
            //        return "Children";

            //    return relation;
            //}

            // =========================
            // 1. Create master data
            // =========================

            var existingDirectorates = db.GetQuery<Directorate>().ToList();

            foreach (var name in employees
                .Select(x => Normalize(x.Directorate))
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct())
            {
                if (!existingDirectorates.Any(x => NormalizeKey(x.Name) == NormalizeKey(name)))
                {
                    var entity = new Directorate { Name = name };
                    db.Create(entity, "System");
                    existingDirectorates.Add(entity);
                }
            }

            db.SaveChanges();

            existingDirectorates = db.GetQuery<Directorate>().ToList();

            var existingDivisions = db.GetQuery<Division>().ToList();

            var divisionGroup = employees
                .Where(x => !string.IsNullOrWhiteSpace(x.div_name) || !string.IsNullOrWhiteSpace(x.dep_name))
                .Select(x => new
                {
                    DivisionName = GetEffectiveDivisionName(x.div_name, x.dep_name),
                    DirectorateName = Normalize(x.Directorate)
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.DivisionName))
                .Distinct()
                .ToList();

            foreach (var item in divisionGroup)
            {
                var directorateId = existingDirectorates
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(item.DirectorateName))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                if (directorateId.IsGuidEmpty())
                {
                    File.AppendAllText(
                        fullPath,
                        $"DIVISION|{item.DivisionName}|{item.DirectorateName}|DIRECTORATE_NOT_FOUND{Environment.NewLine}");
                    continue;
                }

                if (!existingDivisions.Any(x =>
                    NormalizeKey(x.Name) == NormalizeKey(item.DivisionName) &&
                    x.DirectorateId == directorateId))
                {
                    var entity = new Division
                    {
                        Name = item.DivisionName,
                        DirectorateId = directorateId
                    };

                    db.Create(entity, "System");
                    existingDivisions.Add(entity);
                }
            }

            db.SaveChanges();

            existingDivisions = db.GetQuery<Division>().ToList();

            var existingDepartments = db.GetQuery<Department>().ToList();

            var departmentGroup = employees
                .Where(x => !string.IsNullOrWhiteSpace(x.dep_name))
                .Select(x => new
                {
                    DepartmentName = Normalize(x.dep_name),
                    DivisionName = GetEffectiveDivisionName(x.div_name, x.dep_name),
                    DirectorateName = Normalize(x.Directorate)
                })
                .Distinct()
                .ToList();

           

            foreach (var item in departmentGroup)
            {
                var directorateId = existingDirectorates
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(item.DirectorateName))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var divisionId = existingDivisions
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(item.DivisionName) &&
                        x.DirectorateId == directorateId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                if (divisionId.IsGuidEmpty())
                {
                    File.AppendAllText(
                        fullPath,
                        $"DEPARTMENT|{item.DepartmentName}|{item.DivisionName}|DIVISION_NOT_FOUND{Environment.NewLine}");
                    continue;
                }

                if (!existingDepartments.Any(x =>
                    NormalizeKey(x.Name) == NormalizeKey(item.DepartmentName) &&
                    x.DivisionId == divisionId))
                {
                    var entity = new Department
                    {
                        Name = item.DepartmentName,
                        DivisionId = divisionId
                    };

                    db.Create(entity, "System");
                    existingDepartments.Add(entity);
                }
            }

            db.SaveChanges();

            existingDepartments = db.GetQuery<Department>().ToList();

            var existingSections = db.GetQuery<Section>().ToList();

            var sectionGroup = employees
                .Where(x => !string.IsNullOrWhiteSpace(x.sec_name))
                .Select(x => new
                {
                    SectionName = Normalize(x.sec_name),
                    DepartmentName = Normalize(x.dep_name),
                    DivisionName = GetEffectiveDivisionName(x.div_name, x.dep_name),
                    DirectorateName = Normalize(x.Directorate)
                })
                .Distinct()
                .ToList();

            foreach (var item in sectionGroup)
            {
                var directorateId = existingDirectorates
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(item.DirectorateName))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var divisionId = existingDivisions
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(item.DivisionName) &&
                        x.DirectorateId == directorateId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var departmentId = existingDepartments
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(item.DepartmentName) &&
                        x.DivisionId == divisionId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                if (departmentId.IsGuidEmpty())
                {
                    File.AppendAllText(
                        fullPath,
                        $"SECTION|{item.SectionName}|{item.DepartmentName}|DEPARTMENT_NOT_FOUND{Environment.NewLine}");
                    continue;
                }

                if (!existingSections.Any(x =>
                    NormalizeKey(x.Name) == NormalizeKey(item.SectionName) &&
                    x.DepartmentId == departmentId))
                {
                    var entity = new Section
                    {
                        Name = item.SectionName,
                        DepartmentId = departmentId
                    };

                    db.Create(entity, "System");
                    existingSections.Add(entity);
                }
            }

            db.SaveChanges();

            existingSections = db.GetQuery<Section>().ToList();

            var existingGrades = db.GetQuery<Grade>().ToList();

            foreach (var name in employees
                .Select(x => Normalize(x.grade_name))
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct())
            {
                if (!existingGrades.Any(x => NormalizeKey(x.Name) == NormalizeKey(name)))
                {
                    var entity = new Grade { Name = name };
                    db.Create(entity, "System");
                    existingGrades.Add(entity);
                }
            }

            db.SaveChanges();

            existingGrades = db.GetQuery<Grade>().ToList();

            var existingCostCenters = db.GetQuery<CostCenter>().ToList();

            foreach (var name in employees
                .Select(x => Normalize(x.costcenter_name))
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct())
            {
                if (!existingCostCenters.Any(x => NormalizeKey(x.Name) == NormalizeKey(name)))
                {
                    var entity = new CostCenter { Name = name };
                    db.Create(entity, "System");
                    existingCostCenters.Add(entity);
                }
            }

            db.SaveChanges();

            existingCostCenters = db.GetQuery<CostCenter>().ToList();

            // =========================
            // 2. Prepare lookup
            // =========================

            var existingEmployees = db.GetQuery<Employee>().ToList();

            var existingFamilies = db.GetQuery<EmployeeFamily>().ToList();

            var relations = db.GetQuery<FamilyRelation>().ToList();

            var familiesByEmployeeNo = families
                .Where(x => !string.IsNullOrWhiteSpace(x.Emp_No))
                .GroupBy(x => NormalizeKey(x.Emp_No))
                .ToDictionary(x => x.Key, x => x.ToList());

            int counter = 0;

            // =========================
            // 3. Sync employee + family
            // =========================

            foreach (var employee in employees)
            {
                var employeeNo = Normalize(employee.emp_no);

                if (string.IsNullOrEmpty(employeeNo))
                    continue;

                var directorateId = existingDirectorates
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(employee.Directorate))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var effectiveDivisionName = GetEffectiveDivisionName(employee.div_name, employee.dep_name);

                var divisionId = existingDivisions
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(effectiveDivisionName) &&
                        x.DirectorateId == directorateId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var departmentId = existingDepartments
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(employee.dep_name) &&
                        x.DivisionId == divisionId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var sectionId = existingSections
                    .Where(x =>
                        NormalizeKey(x.Name) == NormalizeKey(employee.sec_name) &&
                        x.DepartmentId == departmentId)
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var gradeId = existingGrades
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(employee.grade_name))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var costCenterId = existingCostCenters
                    .Where(x => NormalizeKey(x.Name) == NormalizeKey(employee.costcenter_name))
                    .Select(x => x.Id)
                    .FirstOrDefault();

                var BirthDate = (employee.birthdate.HasValue && employee.birthdate.Value.Year > 1900)
                            ? employee.birthdate
                            : null;



                var targetEmployee = existingEmployees
                    .FirstOrDefault(x => NormalizeKey(x.EmployeeNo) == NormalizeKey(employeeNo));

                if (targetEmployee != null)
                {
                    targetEmployee.EmployeeName = Normalize(employee.emp_name);
                    targetEmployee.OuCode = Normalize(employee.ou_code);
                    targetEmployee.DirectorateId = directorateId.IsGuidEmpty() ? null : directorateId;
                    targetEmployee.DivisionId = divisionId.IsGuidEmpty() ? null : divisionId;
                    targetEmployee.DepartmentId = departmentId.IsGuidEmpty() ? null : departmentId;
                    targetEmployee.SectionId = sectionId.IsGuidEmpty() ? null : sectionId;
                    targetEmployee.GradeId = gradeId.IsGuidEmpty() ? null : gradeId;
                    targetEmployee.CostCenterId = costCenterId.IsGuidEmpty() ? null : costCenterId;
                    targetEmployee.BirthDate = BirthDate;

                    db.Update(targetEmployee, "System");
                }
                else
                {
                    targetEmployee = new Employee
                    {
                        EmployeeNo = employeeNo,
                        OuCode = Normalize(employee.ou_code),
                        EmployeeName = Normalize(employee.emp_name),
                        DirectorateId = directorateId.IsGuidEmpty() ? null : directorateId,
                        DivisionId = divisionId.IsGuidEmpty() ? null : divisionId,
                        DepartmentId = departmentId.IsGuidEmpty() ? null : departmentId,
                        SectionId = sectionId.IsGuidEmpty() ? null : sectionId,
                        GradeId = gradeId.IsGuidEmpty() ? null : gradeId,
                        CostCenterId = costCenterId.IsGuidEmpty() ? null : costCenterId,
                        BirthDate = BirthDate,
                    };

                    db.Create(targetEmployee, "System");
                    existingEmployees.Add(targetEmployee);
                }

                var empKey = NormalizeKey(employeeNo);

                if (familiesByEmployeeNo.TryGetValue(empKey, out var employeeFamilies))
                {
                    foreach (var fam in employeeFamilies)
                    {
                        var famName = Normalize(fam.Name);

                        if (string.IsNullOrEmpty(famName))
                            continue;

                        var relationName = fam.Relationship_Name_En;

                        var relation = relations
                            .FirstOrDefault(x => NormalizeKey(x.Name) == NormalizeKey(relationName));

                        var Birthdate = (fam.Birthdate.HasValue && fam.Birthdate.Value.Year > 1900)
                            ? fam.Birthdate
                            : null;

                        var targetFamily = existingFamilies
                            .FirstOrDefault(x =>
                                x.EmployeeId == targetEmployee.Id &&
                                NormalizeKey(x.Name) == NormalizeKey(famName));

                        if (targetFamily != null)
                        {
                            targetFamily.Name = famName;
                            targetFamily.Age = fam.Age;
                            targetFamily.FamilyRelationId = relation?.Id;
                            targetFamily.BirthDate = Birthdate;

                            db.Update(targetFamily, "System");
                        }
                        else
                        {
                            targetFamily = new EmployeeFamily
                            {
                                EmployeeId = targetEmployee.Id,
                                Name = famName,
                                Age = fam.Age,
                                FamilyRelationId = relation?.Id,
                                BirthDate = Birthdate,
                            };

                            db.Create(targetFamily, "System");
                            existingFamilies.Add(targetFamily);
                        }

                        if (relation == null)
                        {
                            File.AppendAllText(
                                fullPath,
                                $"{employeeNo}|{famName}|{fam.Relationship_Name_En}|RELATION_NOT_FOUND{Environment.NewLine}"
                            );
                        }
                    }
                }

                counter++;

                if (counter % 500 == 0)
                {
                    db.SaveChanges();
                }
            }

            db.SaveChanges();
        }
      
    }
}