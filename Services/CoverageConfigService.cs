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
    public class CoverageConfigService
    {
        private readonly DataContext db;

        public CoverageConfigService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<CoverageConfig>().Project().To<CoverageConfigResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object Get(Guid Id)
        {
            var data = db.Get<CoverageConfig, CoverageConfigResource>(Id);
            return data;
        }

        private void ValidateResource(CoverageConfigResource res, ProcessResultResource result)
        {
            if (res.MaxChildren < 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Max Children cannot be negative.");
            }
        }

        public ProcessResultResource Create(CoverageConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = new CoverageConfig();
                    model.MapFrom(_res);
                    db.Create(model, userId);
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

        public ProcessResultResource Update(CoverageConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = db.CoverageConfig.Find(_res.Id);
                    if (model == null)
                    {
                        result.Status = "Failed";
                        result.Messages.Add("Data not found.");
                        return result;
                    }

                    model.MapFrom(_res);
                    db.Update(model, userId);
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
                db.Delete<CoverageConfig>(id, userId);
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
