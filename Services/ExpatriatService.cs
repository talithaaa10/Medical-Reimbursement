using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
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
    public class ExpatriatService
    {
        private readonly DataContext db;

        public ExpatriatService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Expatriat>()
                 .Project()
                 .To<ExpatriatResource>()
                 .ToList();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Expatriat>().Select(x => new { value = x.Id, display = x.Employee.EmployeeNo + " - " + x.Employee.EmployeeName });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup2(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Expatriat>().Select(x => new { value = x.Id, display = x.Employee.EmployeeNo + " - " + x.Employee.EmployeeName });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetListByCode(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Expatriat>().Select(x => new { value = x.Employee.EmployeeNo });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetExpatriatDetails(string employeeNumber)
        {
            var data = db.GetQuery<Expatriat>()
                .Where(x => x.Employee.EmployeeNo == employeeNumber)
                .Select(x => new { x.Employee.EmployeeNo, x.Employee.EmployeeName, Division = x.Employee.Division.Name, Department = x.Employee.Department.Name });
            return data;
        }
        public object Get(Guid Id)
        {
            var data = db.Get<Expatriat, ExpatriatResource>(Id);
            return data;
        }

        public ProcessResultResource Update(ExpatriatResource _res, string userId)
        {
            var result = new ProcessResultResource();

            if (result.Status == "Success")
            {
                try
                {
                    var res = db.Expatriat.Find(_res.Id);
                    if (res != null)
                    {
                        var employee = db.Employee.Find(res.EmployeeId);
                        if (employee != null)
                        {
                            employee.YearlyBudget = _res.YearlyBudget;
                            db.Update(employee, userId);
                        }
                        db.Update(res, userId);
                        db.SaveChanges();
                    }
                }
                catch (Exception ex)
                {
                    result.Status = "Failed";
                    result.Messages.Add(ex.GetBaseException().Message);
                }
            }
            return result;
        }
        public ProcessResultResource UploadExpatriat(string filePath, string userId)
        {
            var result = new ProcessResultResource();
            var successCount = 0;
            var failureCount = 0;

            try
            {
                // Import data dari Excel menggunakan ExcelHelper
                var importedData = ExcelHelper.Import<EmployeeExpatriatImportResource>(filePath);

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

                            // Cari employee berdasarkan employee number
                            var employee = db.Employee.FirstOrDefault(e => e.EmployeeNo == item.EmployeeNo && !e.IsDeleted);
                            if (employee == null)
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Employee with number '{item.EmployeeNo}' not found.");
                                rowNumber++;
                                continue;
                            }

                            var isAlreadyExpat = db.Expatriat.Any(x => x.EmployeeId == employee.Id && !x.IsDeleted);
                            if (isAlreadyExpat)
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Employee '{item.EmployeeNo}' is already an Expatriat.");
                                rowNumber++;
                                continue;
                            }

                            var newExpatriat = new Expatriat
                            {
                                Id = Guid.NewGuid(),
                                EmployeeId = employee.Id,
                                IsDeleted = false,
                                DateCreated = DateTime.Now,
                                CreatedBy = userId
                            };

                            db.Add(newExpatriat);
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
            var templateData = new List<EmployeeExpatriatImportResource>
            {
                new EmployeeExpatriatImportResource { EmployeeNo = "20001" },
                new EmployeeExpatriatImportResource { EmployeeNo = "20002" }
            };
            return ExcelHelper.CreateFile(templateData);
        }

        public ProcessResultResource Delete(Guid? id, string userId)
        {
            var result = new ProcessResultResource();
            var transaction = db.Database.BeginTransaction();
            try
            {
                db.Delete<Expatriat>(id, userId);
                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
            }
            return result;
        }
    }
}
