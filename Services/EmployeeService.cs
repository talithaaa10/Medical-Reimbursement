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
    public class EmployeeService
    {
        private readonly DataContext db;
        private readonly DataRoleService dataRoleServices;

        public EmployeeService(DataContext db, DataRoleService dataRoleServices)
        {
            this.db = db;
            this.dataRoleServices = dataRoleServices;
        }

        public object GetList(DataSourceLoadOptions loadOptions, string userId = null)
        {
            var query = db.GetQuery<Employee>();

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

            var data = query
                 .Project()
                 .To<EmployeeResource>()
                 .ToList();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Employee>().Select(x=> new {value=x.Id,display=x.EmployeeNo +" - " + x.EmployeeName });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup2(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Employee>().Select(x => new { value = x.Id, display = x.EmployeeNo + " - " + x.EmployeeName + " - " +x.Division.Name });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetListByCode(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Employee>().Select(x => new { value= x.EmployeeNo});
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetEmployeeDetails(string employeeNumber)
        {
            var data = db.GetQuery<Employee>().Where(x=> x.EmployeeNo==employeeNumber).Select(x => new { x.EmployeeNo,x.EmployeeName,Division=x.Division.Name,Department=x.Department.Name});
            return data;
        }
        public object Get(Guid Id)
        {
            var data = db.Get<Employee, EmployeeResource>(Id);
            return data;
        }

        public ProcessResultResource Update(EmployeeResource _res, string userId)
        {
            var result = new ProcessResultResource();

            if (result.Status == "Success")
            {
                try
                {
                    var res = db.Employee.Find(_res.Id);
                    res.YearlyBudget = _res.YearlyBudget;

                    db.Update(res, userId);

                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }
            return result;
        }

        public ProcessResultResource UploadYearlyBudget(string filePath, string userId)
        {
            var result = new ProcessResultResource();
            var successCount = 0;
            var failureCount = 0;

            try
            {
                // Import data dari Excel menggunakan ExcelHelper
                var importedData = ExcelHelper.Import<EmployeeYearlyBudgetImportResource>(filePath);

                if (importedData == null || importedData.Count == 0)
                {
                    result.Status = "Failed";
                    result.Messages.Add("No data found in Excel file.");
                    return result;
                }

                var transaction = db.Database.BeginTransaction();
                try
                {
                    int rowNumber = 2; // Mulai dari baris 2 (baris 1 adalah header)
                    foreach (var item in importedData)
                    {
                        try
                        {
                            // Validasi employee number
                            if (string.IsNullOrEmpty(item.EmployeeNo))
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Employee number is empty.");
                                rowNumber++;
                                continue;
                            }

                            // Validasi yearly budget
                            if (item.YearlyBudget < 0)
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Yearly budget cannot be negative.");
                                rowNumber++;
                                continue;
                            }

                            // Cari employee berdasarkan employee number
                            var employee = db.Employee.FirstOrDefault(e => e.EmployeeNo == item.EmployeeNo);
                            if (employee == null)
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Employee with number '{item.EmployeeNo}' not found.");
                                rowNumber++;
                                continue;
                            }

                            // Update yearly budget
                            employee.YearlyBudget = item.YearlyBudget;
                            db.Update(employee, userId);
                            successCount++;
                        }
                        catch (Exception ex)
                        {
                            failureCount++;
                            result.Messages.Add($"Row {rowNumber}: {ex.GetBaseException().Message}");
                        }
                        rowNumber++;
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    result.Status = "Success";
                    result.Messages.Insert(0, $"Upload completed: {successCount} records updated, {failureCount} failed.");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    result.Status = "Failed";
                    result.Messages.Insert(0, "Transaction failed and rolled back.");
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add($"Error processing file: {ex.GetBaseException().Message}");
            }
            finally
            {
                // Hapus file temporary jika ada
                if (File.Exists(filePath))
                {
                    try
                    {
                        File.Delete(filePath);
                    }
                    catch { }
                }
            }

            return result;
        }

        public byte[] DownloadTemplate()
        {
            var templateData = new List<EmployeeYearlyBudgetImportResource>
            {
                new EmployeeYearlyBudgetImportResource { EmployeeNo = "10001", YearlyBudget = 5000000 },
                new EmployeeYearlyBudgetImportResource { EmployeeNo = "10002", YearlyBudget = 6000000 }
            };

            return ExcelHelper.CreateFile(templateData);
        }
    }
}