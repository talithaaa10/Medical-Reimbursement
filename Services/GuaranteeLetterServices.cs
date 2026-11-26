using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;

namespace MedicalReimbursement.Services
{
    public class GuaranteeLetterService
    {
        private readonly DataContext db;
        private readonly DataRoleService dataRoleServices;

        public GuaranteeLetterService(DataContext db, DataRoleService dataRoleServices)
        {
            this.db = db;
            this.dataRoleServices = dataRoleServices;
        }

        public List<GuaranteeLetterListResource> GetList(string userId = null)
        {
            var query = db.GuaranteeLetters
                .AsNoTracking()
                .Include(g => g.Employee)
                    .ThenInclude(e => e.Department)
                .AsQueryable();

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
                                              || allowedEmployeeIds.Contains(x.EmployeeId) || myEmployeeId.Contains(x.EmployeeId));
                    }
                    else
                    {
                        query = query.Where(x => false);
                    }
                }
            }

            return query
                .Select(g => new GuaranteeLetterListResource
                {
                    Id = g.Id,
                    GuaranteeLetterNo = g.GuaranteeLetterNo ?? " ",
                    DateCreated = g.DateCreated,
                    EmployeeNo = g.Employee != null ? g.Employee.EmployeeNo : " ",
                    EmployeeName = g.Employee != null ? g.Employee.EmployeeName : "",
                    DepartmentName = (g.Employee != null && g.Employee.Department != null) ? g.Employee.Department.Name : " "
                })
                .OrderByDescending(g => g.DateCreated)
                .ToList();
        }


        public GuaranteeLetterCreateResource GetById(Guid id)
        {
            var data = db.GuaranteeLetters.FirstOrDefault(g => g.Id == id);
            if (data == null) return null;

            return new GuaranteeLetterCreateResource
            {
                Id = data.Id,
                EmployeeId = data.EmployeeId,
                PatientId = data.PatientId,
                MedicalProviderId = data.MedicalProviderId,
                DateHospitalized = data.DateHospitalized
            };
        }



        public List<EmployeeLookupResource> GetEmployees(string userId = null)
        {
            var query = db.Employee
                .Include(e => e.Department)
                .Where(e => !e.IsDeleted)
                .AsQueryable();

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
                        query = query.Where(x => (x.DepartmentId.HasValue && allowedDeptIds.Contains(x.DepartmentId.Value))
                                              || allowedEmployeeIds.Contains(x.Id) || myEmployeeId.Contains(x.Id));
                    }
                    else
                    {
                        query = query.Where(x => false);
                    }
                }
            }

            return query
                .Select(e => new EmployeeLookupResource
                {
                    Id = e.Id,
                    EmployeeNo = e.EmployeeNo,
                    EmployeeName = e.EmployeeName,
                    DepartmentName = e.Department != null ? e.Department.Name : " "
                })
                .OrderBy(e => e.EmployeeName)
                .ToList();
        }

        public List<PatientLookupResource> GetPatientsByEmployee(Guid employeeId)
        {
            return db.EmployeeFamily
                .Include(p => p.FamilyRelation)
                .Where(p => p.EmployeeId == employeeId)
                .Select(p => new PatientLookupResource
                {
                    Id = p.Id,
                    Name = p.Name + (p.FamilyRelation != null ? " (" + p.FamilyRelation.Name + ")" : ""),
                    Relation = p.FamilyRelation != null ? p.FamilyRelation.Code : "Self"
                })
                .ToList();
        }

        public List<LookupResource> GetHospitals()
        {
            return db.MedicalProvider
                .Select(m => new LookupResource
                {
                    Id = m.Id,
                    Name = m.Name
                })
                .OrderBy(m => m.Name)
                .ToList();
        }

        public void Create(GuaranteeLetterCreateResource model, string createdBy)
        {
            string generatedNo = "GL" + DateTime.Now.ToString("yyMM") +
                     (db.GuaranteeLetters.Count() + 1).ToString("D4");

            var newGL = new GuaranteeLetter
            {
                Id = Guid.NewGuid(),
                GuaranteeLetterNo = generatedNo,
                EmployeeId = model.EmployeeId,
                PatientId = model.PatientId,
                MedicalProviderId = model.MedicalProviderId,
                DateHospitalized = model.DateHospitalized,
                Status = "Pending",
                DateCreated = DateTime.Now,
                CreatedBy = createdBy
            };

            db.GuaranteeLetters.Add(newGL);
            db.SaveChanges();
        }

        public void Update(GuaranteeLetterCreateResource model, string updatedBy)
        {
            var existingGL = db.GuaranteeLetters.FirstOrDefault(g => g.Id == model.Id);
            if (existingGL != null)
            {
                existingGL.EmployeeId = model.EmployeeId;
                existingGL.PatientId = model.PatientId;
                existingGL.MedicalProviderId = model.MedicalProviderId;
                existingGL.DateHospitalized = model.DateHospitalized;
                existingGL.DateUpdated = DateTime.Now;
                existingGL.UpdatedBy = updatedBy;

                db.GuaranteeLetters.Update(existingGL);
                db.SaveChanges();
            }
        }

        public void Delete(Guid id)
        {
            var existingGL = db.GuaranteeLetters.FirstOrDefault(g => g.Id == id);
            if (existingGL != null)
            {
                db.GuaranteeLetters.Remove(existingGL);
                db.SaveChanges();
            }
        }

        public GuaranteeLetterPrintResource GetPrintData(Guid id)
        {
            var data = db.GuaranteeLetters
                .Include(g => g.Employee)
                    .ThenInclude(e => e.Department)
                .Include(g => g.Patient)
                .Include(g => g.MedicalProvider)
                .FirstOrDefault(g => g.Id == id);

            if (data == null) return new GuaranteeLetterPrintResource();

            return new GuaranteeLetterPrintResource
            {
                GuaranteeLetterNo = data.GuaranteeLetterNo ?? "",
                EmployeeNo = data.Employee != null ? data.Employee.EmployeeNo : "",
                EmployeeName = data.Employee != null ? data.Employee.EmployeeName : "",
                DepartmentName = (data.Employee != null && data.Employee.Department != null) ? data.Employee.Department.Name : " ",
                DateHospitalized = data.DateHospitalized,
                HospitalName = data.MedicalProvider != null ? data.MedicalProvider.Name : " ",
                PatientName = data.Patient != null ? data.Patient.Name : " "
            };
        }
    }
}