using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Services
{
    public class EmployeeFamilyService
    {
        private readonly DataContext db;
        private readonly DataRoleService dataRoleServices;
        private const string SelfRelationCode = "S";
        private const string SelfRelationName = "Self";
        private const string SelfRelationDescription = "Employee";

        public EmployeeFamilyService(DataContext db, DataRoleService dataRoleServices)
        {
            this.db = db;
            this.dataRoleServices = dataRoleServices;
        }

        public object GetList(DataSourceLoadOptions loadOptions, string userId = null)
        {
            var query = db.GetQuery<EmployeeFamily>()
                .Where(x => x.FamilyRelation.MRFlag == true);

            if (!string.IsNullOrEmpty(userId) && dataRoleServices != null)
            {
                var userRole = dataRoleServices.GetUserDataRole(userId, "HR");
                if (userRole.RoleType != "admin")
                {
                    var allowedDeptIds = dataRoleServices.GetAllowedDepartmentIds(userId);
                    var allowedEmployeeIds = dataRoleServices.GetAllowedEmployeeIds(userId);
                    var myEmployeeId = dataRoleServices.GetEmployeeIdByUserIds(userId);
                    if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
                    {
                        query = query.Where(x => (x.Employee != null && x.Employee.DepartmentId.HasValue && allowedDeptIds.Contains(x.Employee.DepartmentId.Value))
                                              || (x.EmployeeId.HasValue && allowedEmployeeIds.Contains(x.EmployeeId.Value))
                                              || (x.EmployeeId.HasValue && myEmployeeId.Contains(x.EmployeeId.Value)));
                    }
                    else
                    {
                        query = query.Where(x => false);
                    }
                }
            }

            var data = query
                .Project()
                .To<EmployeeFamilyResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }

        private static string NormalizeKey(string value)
        {
            return value?.Trim().ToUpperInvariant();
        }

        private static bool IsSelfRelation(string code, string name)
        {
            var normalizedCode = NormalizeKey(code);
            var normalizedName = NormalizeKey(name);

            return normalizedCode == SelfRelationCode ||
                normalizedCode == "EMP" ||
                normalizedCode == "EMPLOYEE" ||
                normalizedName == NormalizeKey(SelfRelationName) ||
                normalizedName == "EMPLOYEE" ||
                normalizedName == "KARYAWAN";
        }

        private FamilyRelation GetEmployeeRelation()
        {
            var relation = db.GetQuery<FamilyRelation>()
                .ToList()
                .FirstOrDefault(x => IsSelfRelation(x.Code, x.Name));

            if (relation != null)
            {
                var isChanged = false;

                if (relation.Code != SelfRelationCode)
                {
                    relation.Code = SelfRelationCode;
                    isChanged = true;
                }

                if (relation.Name != SelfRelationName)
                {
                    relation.Name = SelfRelationName;
                    isChanged = true;
                }

                if (relation.Description != SelfRelationDescription)
                {
                    relation.Description = SelfRelationDescription;
                    isChanged = true;
                }

                if (!relation.MRFlag)
                {
                    relation.MRFlag = true;
                    isChanged = true;
                }

                if (isChanged)
                {
                    db.Update(relation, "System");
                }

                return relation;
            }

            relation = new FamilyRelation
            {
                Code = SelfRelationCode,
                Name = SelfRelationName,
                Description = SelfRelationDescription,
                MRFlag = true
            };

            db.Create(relation, "System");
            return relation;
        }

        private static int? CalculateAge(DateTime? birthDate)
        {
            if (!birthDate.HasValue) return null;
            var today = DateTime.Today;
            int age = today.Year - birthDate.Value.Year;
            if (birthDate.Value.Date > today.AddYears(-age)) age--;
            return age >= 0 ? age : null;
        }

        private Guid? EnsureEmployeePatient(Guid? employeeId)
        {
            if (employeeId.IsGuidEmpty())
            {
                return null;
            }

            var employee = db.GetQuery<Employee>()
                .Where(x => x.Id == employeeId)
                .Select(x => new
                {
                    x.Id,
                    x.EmployeeName,
                    x.BirthDate
                })
                .FirstOrDefault();

            if (employee == null)
            {
                return null;
            }

            var relation = GetEmployeeRelation();
            var patient = db.GetQuery<EmployeeFamily>()
                .Where(x => x.EmployeeId == employee.Id)
                .Select(x => new
                {
                    Family = x,
                    RelationCode = x.FamilyRelation.Code,
                    RelationName = x.FamilyRelation.Name
                })
                .ToList()
                .FirstOrDefault(x =>
                    x.Family.FamilyRelationId == relation.Id ||
                    IsSelfRelation(x.RelationCode, x.RelationName))
                ?.Family;

            var empAge = CalculateAge(employee.BirthDate);

            if (patient == null)
            {
                patient = new EmployeeFamily
                {
                    EmployeeId = employee.Id,
                    FamilyRelationId = relation.Id,
                    Name = employee.EmployeeName,
                    BirthDate = employee.BirthDate,
                    Age = empAge
                };

                db.Create(patient, "System");
            }
            else
            {
                var isChanged = false;

                if (patient.FamilyRelationId != relation.Id)
                {
                    patient.FamilyRelationId = relation.Id;
                    isChanged = true;
                }

                if (patient.Name != employee.EmployeeName)
                {
                    patient.Name = employee.EmployeeName;
                    isChanged = true;
                }

                if (!patient.BirthDate.HasValue && employee.BirthDate.HasValue)
                {
                    patient.BirthDate = employee.BirthDate;
                    isChanged = true;
                }

                if (!patient.Age.HasValue && empAge.HasValue)
                {
                    patient.Age = empAge;
                    isChanged = true;
                }

                if (isChanged)
                {
                    db.Update(patient, "System");
                }
            }

            db.SaveChanges();
            return patient.Id;
        }

        public object GetLookupMR(DataSourceLoadOptions loadOptions, Guid? employeeId = null)
        {
            var employeePatientId = EnsureEmployeePatient(employeeId);

            var data = db.GetQuery<EmployeeFamily>()
                    .Where(x => x.FamilyRelation.MRFlag == true);

            if (employeeId.IsGuidNotEmpty())
            {
                data = data.Where(x => x.EmployeeId == employeeId);
            }

            var lookup = data.Select(x => new
            {
                value = x.Id,
                display = x.FamilyRelation.Code + " - " + x.Name,
                sort = x.Id == employeePatientId ? 0 : 1
            })
            .OrderBy(x => x.sort)
            .ThenBy(x => x.display)
            .Select(x => new
            {
                x.value,
                x.display
            });

            return DataSourceLoader.Load(lookup, loadOptions);
        }

    }
}
