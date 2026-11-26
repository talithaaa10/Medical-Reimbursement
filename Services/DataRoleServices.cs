using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using MedicalReimbursement.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MedicalReimbursement.Services
{
    public class DataRoleService
    {
        private readonly DataContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const string ModuleName = "HR";
        public DataRoleService(DataContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public class UserRoleInfo
        {
            public string RoleType { get; set; }
        }

        public UserRoleInfo GetUserDataRole(string userId, string module = "Medical")
        {
            if (!Guid.TryParse(userId, out Guid userGuid))
                return new UserRoleInfo { RoleType = "person" };

            if (AuthConfig.IsConfigAdmin(userGuid))
                return new UserRoleInfo { RoleType = "admin" };

            var user = _db.User
                .AsNoTracking()
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Id == userGuid && !u.IsDeleted);
            if (user?.Role != null && (user.Role.SuperUser || string.Equals(user.Role.Name, "Administrator", StringComparison.OrdinalIgnoreCase)))
                return new UserRoleInfo { RoleType = "admin" };

            // Filter berdasarkan UserId DAN Module
            var dataRole = _db.DataRole.AsNoTracking().FirstOrDefault(x => x.UserId == userGuid && x.Module == ModuleName && !x.IsDeleted);

            if (dataRole == null)
            {
                return new UserRoleInfo { RoleType = "person" };
            }

            var deptIds = ParseGuidCsv(dataRole.AllowedDepartmentIds);
            var personIds = ParseGuidCsv(dataRole.AllowedUserIds);

            if (deptIds.Any() || personIds.Any() || dataRole.IsPersonAccess)
            {
                return new UserRoleInfo { RoleType = "dept_admin" };
            }

            return new UserRoleInfo { RoleType = "person" };
        }

        public Guid? DataGetUserDepartmentId(string userId)
        {
            if (!Guid.TryParse(userId, out Guid userGuid))
                return null;

            var user = _db.User.FirstOrDefault(u => u.Id == userGuid && !u.IsDeleted);
            if (user == null) return null;

            var employee = _db.Employee.FirstOrDefault(e => !e.IsDeleted && e.EmployeeNo.ToString() == user.UserName);
            return employee?.DepartmentId;
        }

        public Guid? GetEmployeeIdByUserId(string userId)
        {
            if (!Guid.TryParse(userId, out Guid userGuid))
                return null;

            var user = _db.User.FirstOrDefault(u => u.Id == userGuid && !u.IsDeleted);
            if (user == null) return null;

            var employee = _db.Employee.FirstOrDefault(e => !e.IsDeleted && e.EmployeeNo.ToString() == user.UserName);
            return employee?.Id;
        }

        public List<Guid> GetEmployeeIdByUserIds(string userId)
        {
            var empId = GetEmployeeIdByUserId(userId);
            return empId.HasValue ? new List<Guid> { empId.Value } : new List<Guid>();
        }

        public List<Guid> GetEmployeeIdByUserIds(Guid userId)
        {
            return GetEmployeeIdByUserIds(userId.ToString());
        }

        public IQueryable<GuaranteeLetter> FilterGuaranteeLetters(IQueryable<GuaranteeLetter> query, string userId)
        {
            if (string.IsNullOrEmpty(userId)) return query;
            var userRole = GetUserDataRole(userId, "HR");
            if (userRole.RoleType == "admin") return query;

            var allowedDeptIds = GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = GetAllowedEmployeeIds(userId);
            var myEmployeeId = GetEmployeeIdByUserIds(userId);

            if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
            {
                query = query.Where(x => (x.Employee != null && x.Employee.DepartmentId.HasValue && allowedDeptIds.Contains(x.Employee.DepartmentId.Value))
                                      || allowedEmployeeIds.Contains(x.EmployeeId) || myEmployeeId.Contains(x.EmployeeId));
            }
            else
            {
                query = query.Where(x => false);
            }
            return query;
        }

        public IQueryable<Employee> FilterEmployees(IQueryable<Employee> query, string userId)
        {
            if (string.IsNullOrEmpty(userId)) return query;
            var userRole = GetUserDataRole(userId, "HR");
            if (userRole.RoleType == "admin") return query;

            var allowedDeptIds = GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = GetAllowedEmployeeIds(userId);
            var myEmployeeId = GetEmployeeIdByUserIds(userId);

            if (allowedDeptIds.Any() || allowedEmployeeIds.Any() || myEmployeeId.Any())
            {
                query = query.Where(x => (x.DepartmentId.HasValue && allowedDeptIds.Contains(x.DepartmentId.Value))
                                      || allowedEmployeeIds.Contains(x.Id) || myEmployeeId.Contains(x.Id));
            }
            else
            {
                query = query.Where(x => false);
            }
            return query;
        }

        public IQueryable<EmployeeFamily> FilterEmployeeFamilies(IQueryable<EmployeeFamily> query, string userId)
        {
            if (string.IsNullOrEmpty(userId)) return query;
            var userRole = GetUserDataRole(userId, "HR");
            if (userRole.RoleType == "admin") return query;

            var allowedDeptIds = GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = GetAllowedEmployeeIds(userId);
            var myEmployeeId = GetEmployeeIdByUserIds(userId);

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
            return query;
        }

        public IQueryable<Reimbursement> FilterReimbursements(IQueryable<Reimbursement> query, string userId)
        {
            if (string.IsNullOrEmpty(userId)) return query;
            var userRole = GetUserDataRole(userId, "HR");
            if (userRole.RoleType == "admin") return query;

            var allowedDeptIds = GetAllowedDepartmentIds(userId);
            var allowedEmployeeIds = GetAllowedEmployeeIds(userId);
            var myEmployeeId = GetEmployeeIdByUserIds(userId);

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
            return query;
        }

        public List<DataRoleResponseResource> GetList()
        {
            var dataRoles = _db.DataRole
                .Include(dr => dr.User)
                    .ThenInclude(u => u.Role)
                .Where(dr => !dr.IsDeleted && dr.Module == ModuleName)
                .OrderByDescending(dr => dr.DateCreated)
                .ToList();

            var allDepartments = _db.Department
                .Where(d => !d.IsDeleted)
                .Select(d => new { d.Id, d.Name })
                .ToList()
                .ToDictionary(d => d.Id, d => d.Name ?? "");

            var allEmployees = _db.Employee
                .Where(e => !e.IsDeleted)
                .Select(e => new { e.Id, e.EmployeeNo, e.EmployeeName })
                .ToList()
                .ToDictionary(e => e.Id, e => (e.EmployeeNo ?? "") + " - " + (e.EmployeeName ?? ""));

            var result = new List<DataRoleResponseResource>();

            foreach (var dr in dataRoles)
            {
                var deptIds = ParseGuidCsv(dr.AllowedDepartmentIds);
                var personIds = ParseGuidCsv(dr.AllowedUserIds);

                var deptNames = deptIds
                    .Where(id => allDepartments.ContainsKey(id))
                    .Select(id => allDepartments[id])
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToList();

                var personNames = personIds
                    .Where(id => allEmployees.ContainsKey(id))
                    .Select(id => allEmployees[id])
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .ToList();

                result.Add(new DataRoleResponseResource
                {
                    Id = dr.Id,
                    UserId = dr.UserId,
                    UserName = dr.User?.UserName ?? "-",
                    FullName = dr.User?.Name ?? "-",
                    Division = dr.User?.Division ?? "-",
                    RoleName = dr.User?.Role?.Name ?? "-",
                    DepartmentNames = deptNames.Any() ? string.Join(", ", deptNames) : "-",
                    PersonNames = personNames.Any() ? string.Join(", ", personNames) : "-",
                    IsPersonAccess = dr.IsPersonAccess
                });
            }

            return result;
        }

        public object GetUserLookup(DataSourceLoadOptions loadOptions)
        {
            var query = _db.User
                .Where(u => !u.IsDeleted)
                .OrderBy(u => u.Name)
                .Select(u => new
                {
                    Id = u.Id,
                    UserName = u.UserName,
                    Name = u.Name,
                    DisplayText = u.UserName + " - " + u.Name + (!string.IsNullOrEmpty(u.Division) ? " (" + u.Division + ")" : "")
                });

            return DataSourceLoader.Load(query, loadOptions);
        }

        public DataRoleFormDataResource GetFormData(Guid? id = null, Guid? userId = null)
        {
            DataRole dr = null;
            if (id.HasValue && id.Value != Guid.Empty)
            {
                dr = _db.DataRole
                    .Include(x => x.User)
                    .FirstOrDefault(x => x.Id == id.Value && x.Module == ModuleName && !x.IsDeleted);
            }

            if (dr == null && userId.HasValue && userId.Value != Guid.Empty)
            {
                dr = _db.DataRole
                    .Include(x => x.User)
                    .FirstOrDefault(x => x.UserId == userId.Value && x.Module == ModuleName && !x.IsDeleted);
            }

            var savedDeptIds = ParseGuidCsv(dr?.AllowedDepartmentIds);
            var savedPersonIds = ParseGuidCsv(dr?.AllowedUserIds);

            var departmentList = _db.Department
                .Where(d => !d.IsDeleted)
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentItemResource
                {
                    Id = d.Id,
                    Name = d.Name,
                    IsChecked = savedDeptIds.Contains(d.Id)
                })
                .ToList();

            var employees = _db.Employee
                .Include(e => e.Division)
                .Where(e => !e.IsDeleted && (e.DepartmentId == null || savedPersonIds.Contains(e.Id)))
                .OrderBy(e => e.EmployeeName)
                .ToList();

            var personList = employees
                .Select(e => new PersonItemResource
                {
                    Id = e.Id,
                    Name = (e.EmployeeNo ?? "") + " - " + (e.EmployeeName ?? "") + (e.Division != null && !string.IsNullOrEmpty(e.Division.Name) ? " (" + e.Division.Name + ")" : ""),
                    IsChecked = savedPersonIds.Contains(e.Id)
                })
                .ToList();

            return new DataRoleFormDataResource
            {
                Id = dr?.Id,
                UserId = dr?.UserId ?? userId,
                UserName = dr?.User?.UserName,
                FullName = dr?.User?.Name,
                IsPersonAccess = dr?.IsPersonAccess ?? false,
                Departments = departmentList,
                Persons = personList
            };
        }

        public List<PersonItemResource> GetPersonsByDepartments(Guid userId, List<Guid> departmentIds)
        {
            var savedPersonIds = GetSavedPersonIds(userId);
            return _db.Employee
                .Where(e => !e.IsDeleted && e.DepartmentId == null)
                .OrderBy(e => e.EmployeeName)
                .Select(e => new PersonItemResource
                {
                    Id = e.Id,
                    Name = e.EmployeeNo + " - " + e.EmployeeName + (e.Division != null ? " (" + e.Division.Name + ")" : ""),
                    IsChecked = savedPersonIds.Contains(e.Id)
                })
                .ToList();
        }

        public void SaveSettings(SaveDataRoleRequestResource request)
        {
            if (request == null)
            {
                throw new ArgumentException("Payload permintaan tidak boleh kosong.");
            }

            if (!request.UserId.HasValue || request.UserId == Guid.Empty)
            {
                throw new ArgumentException("User / Admin Medical harus dipilih.");
            }

            var userExists = _db.User.Any(u => u.Id == request.UserId.Value && !u.IsDeleted);
            if (!userExists)
            {
                throw new InvalidOperationException($"User dengan ID '{request.UserId.Value}' tidak ditemukan di database.");
            }

            DataRole existingConfig = null;

            if (request.Id.HasValue && request.Id.Value != Guid.Empty)
            {
                existingConfig = _db.DataRole
                    .FirstOrDefault(m => m.Id == request.Id.Value && m.Module == ModuleName && !m.IsDeleted);
            }

            if (existingConfig == null && request.UserId.HasValue && request.UserId.Value != Guid.Empty)
            {
                existingConfig = _db.DataRole
                    .FirstOrDefault(m => m.UserId == request.UserId.Value && m.Module == ModuleName && !m.IsDeleted);
            }

            string deptIdsString = request.SelectedDepartmentIds != null && request.SelectedDepartmentIds.Any()
                ? string.Join(",", request.SelectedDepartmentIds.Distinct())
                : "";

            string userIdsString = request.SelectedUserIds != null && request.SelectedUserIds.Any()
                ? string.Join(",", request.SelectedUserIds.Distinct())
                : "";

            bool isPersonAccess = !string.IsNullOrEmpty(userIdsString);
            var currentUser = GetCurrentUserName();

            if (existingConfig == null)
            {
                var newRole = new DataRole
                {
                    Id = Guid.NewGuid(),
                    UserId = request.UserId.Value,
                    Module = ModuleName,
                    IsPersonAccess = isPersonAccess,
                    AllowedDepartmentIds = deptIdsString,
                    AllowedUserIds = userIdsString,
                    IsDeleted = false,
                    DateCreated = DateTime.Now,
                    CreatedBy = !string.IsNullOrWhiteSpace(request.UserName) ? request.UserName : currentUser
                };
                _db.DataRole.Add(newRole);
            }
            else
            {
                existingConfig.UserId = request.UserId.Value;
                existingConfig.IsPersonAccess = isPersonAccess;
                existingConfig.AllowedDepartmentIds = deptIdsString;
                existingConfig.AllowedUserIds = userIdsString;
                existingConfig.DateUpdated = DateTime.Now;
                existingConfig.UpdatedBy = !string.IsNullOrWhiteSpace(request.UserName) ? request.UserName : currentUser;
            }

            _db.SaveChanges();
        }

        public void Delete(Guid id)
        {
            var existingConfig = _db.DataRole.FirstOrDefault(m => m.Id == id && m.Module == ModuleName && !m.IsDeleted);
            if (existingConfig != null)
            {
                existingConfig.IsDeleted = true;
                existingConfig.DateUpdated = DateTime.Now;
                existingConfig.UpdatedBy = GetCurrentUserName();
                _db.SaveChanges();
            }
        }

        private string GetCurrentUserName()
        {
            return _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? "System";
        }

        private HashSet<Guid> GetSavedPersonIds(Guid userId)
        {
            var config = _db.DataRole.FirstOrDefault(m => m.UserId == userId && m.Module == ModuleName && !m.IsDeleted);
            return config != null ? ParseGuidCsv(config.AllowedUserIds) : new HashSet<Guid>();
        }

        public List<Guid> GetAllowedDepartmentIds(string userId)
        {
            if (!Guid.TryParse(userId, out Guid userGuid))
                return new List<Guid>();

            var config = _db.DataRole.FirstOrDefault(m => m.UserId == userGuid && m.Module == ModuleName && !m.IsDeleted);
            if (config != null)
            {
                return ParseGuidCsv(config.AllowedDepartmentIds).ToList();
            }

            return new List<Guid>();
        }

        public List<Guid> GetAllowedEmployeeIds(string userId)
        {
            if (!Guid.TryParse(userId, out Guid userGuid))
                return new List<Guid>();

            var config = _db.DataRole.FirstOrDefault(m => m.UserId == userGuid && m.Module == ModuleName && !m.IsDeleted);
            if (config != null)
            {
                return ParseGuidCsv(config.AllowedUserIds).ToList();
            }

            return new List<Guid>();
        }

        private HashSet<Guid> ParseGuidCsv(string csv)
        {
            var result = new HashSet<Guid>();
            if (string.IsNullOrWhiteSpace(csv))
                return result;

            var items = csv.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var item in items)
            {
                if (Guid.TryParse(item.Trim(), out Guid parsedGuid))
                {
                    result.Add(parsedGuid);
                }
            }
            return result;
        }
    }
}
