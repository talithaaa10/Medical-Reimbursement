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
    public class CostCodeService
    {
        private readonly DataContext db;

        public CostCodeService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<CostCode>().Project().To<CostCodeResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<CostCode>().Select(x=> new { Id = x.Id, Description = x.Code +  "-" + x.Description   }   ).OrderBy(x=> x.Description);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<CostCode, CostCodeResource>(Id);
            return data;
        }
        private void ValidateResource(CostCodeResource res, ProcessResultResource result)
        {

            if (res.Code.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Code cannot be empty.");
            }
            if (res.Description.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Description cannot be empty.");
            }
        }
        public ProcessResultResource Create(CostCodeResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new CostCode();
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
        public ProcessResultResource Update(CostCodeResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.CostCode.Find(_res.Id);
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
                db.Delete<CostCode>(id, userId);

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
