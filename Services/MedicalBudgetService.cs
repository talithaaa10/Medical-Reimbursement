using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.EntityFrameworkCore;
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
    public class MedicalBudgetService
    {
        private readonly DataContext db;

        public MedicalBudgetService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<MedicalBudget>().Project().To<MedicalBudgetResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<MedicalBudget, MedicalBudgetResource>(Id);
            return data;
        }
        private void ValidateResource(MedicalBudgetResource res, ProcessResultResource result)
        {

            if (res.MedicalName.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Medical Name cannot be empty.");
            }
            var isOverlap = db.GetQuery<MedicalBudget>()
                            .Any(x =>
                x.MedicalName == res.MedicalName &&
                x.Id != res.Id &&                   
                res.ValidFrom < x.ValidTo &&        
                res.ValidTo > x.ValidFrom           
            );
            if (isOverlap)
            {
                result.Status = "Failed";
                result.Messages.Add("The specified date range overlaps with an existing medical budget for the same medical name.");
            }
        }
        public ProcessResultResource Create(MedicalBudgetResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new MedicalBudget();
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
        public ProcessResultResource Update(MedicalBudgetResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.MedicalBudget.Find(_res.Id);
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
                db.Delete<MedicalBudget>(id, userId);

                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                result.Status = "Failed";
                result.Messages.Add(ex.GetBaseException().Message);
                transaction.Rollback();
                //throw new BadRequestException(ex.GetBaseException().Message);
            }

            return result;

        }
    }
}
