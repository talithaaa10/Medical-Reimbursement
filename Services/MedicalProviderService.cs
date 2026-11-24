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
    public class MedicalProviderService
    {
        private readonly DataContext db;

        public MedicalProviderService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<MedicalProvider>().Project().To<MedicalProviderResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<MedicalProvider, MedicalProviderResource>(Id);
            return data;
        }
        private void ValidateResource(MedicalProviderResource res, ProcessResultResource result)
        {

            if (res.Name.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Name cannot be empty.");
            }
            if (res.Address.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Name cannot be empty.");
            }
            if (res.ContactNumber.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Contact Number cannot be empty.");
            }
            if (res.ContactName.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Contact Name cannot be empty.");
            }
        }
        public ProcessResultResource Create(MedicalProviderResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new MedicalProvider();
                    res.MapFrom(_res);

                    db.Create(res, userId);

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
        public ProcessResultResource Update(MedicalProviderResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.MedicalProvider.Find(_res.Id);
                    res.MapFrom(_res);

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
        public ProcessResultResource Delete(Guid? id, string userId)
        {
            var result = new ProcessResultResource();
            var transaction = db.Database.BeginTransaction();
            try
            {
                db.Delete<MedicalProvider>(id, userId);

                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);

                transaction.Rollback();
            }
            return result;
        }

        public ProcessResultResource UploadMedicalProvider(string filePath, string userId)
        {
            var result = new ProcessResultResource();
            var successCount = 0;
            var failureCount = 0;

            try
            {
                var importedData = ExcelHelper.Import<MedicalProviderResource>(filePath);

                if (importedData == null || importedData.Count == 0)
                {
                    result.Status = "Failed";
                    result.Messages.Add("No data found in Excel file. Pastikan header di Excel bernama 'Name'.");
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
                            if (string.IsNullOrEmpty(item.Name))
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Name Hospital is empty.");
                                rowNumber++;
                                continue;
                            }

                            var isExist = db.GetQuery<MedicalProvider>().Any(m => m.Name.ToLower() == item.Name.ToLower());
                            if (isExist)
                            {
                                failureCount++;
                                result.Messages.Add($"Row {rowNumber}: Provider '{item.Name}' sudah ada di database.");
                                rowNumber++;
                                continue;
                            }

                            var newProvider = new MedicalProvider();
                            newProvider.MapFrom(item);
                            newProvider.Address = string.IsNullOrEmpty(newProvider.Address) ? "-" : newProvider.Address;
                            newProvider.ContactName = string.IsNullOrEmpty(newProvider.ContactName) ? "-" : newProvider.ContactName;
                            newProvider.ContactNumber = string.IsNullOrEmpty(newProvider.ContactNumber) ? "-" : newProvider.ContactNumber;

                            if (newProvider.Id == Guid.Empty)
                            {
                                newProvider.Id = Guid.NewGuid();
                            }

                            db.Create(newProvider, userId);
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
                    result.Messages.Insert(0, $"Upload completed: {successCount} records inserted, {failureCount} failed.");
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
    }
}
