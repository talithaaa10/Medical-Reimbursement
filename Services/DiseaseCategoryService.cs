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
    public class DiseaseCategoryService
    {
        private readonly DataContext db;

        public DiseaseCategoryService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<DiseaseCategory>().Project().To<DiseaseCategoryResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object GetLookup()
        {
            var data = db.GetQuery<DiseaseCategory>().Select(x => new { Id = x.Id, Description = x.Name }).OrderBy(x => x.Description);
            return data.ToList();
        }

        public object Get(Guid Id)
        {
            var data = db.Get<DiseaseCategory, DiseaseCategoryResource>(Id);
            return data;
        }

        private void ValidateResource(DiseaseCategoryResource res, ProcessResultResource result)
        {
            if (res.Name.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Name cannot be empty.");
            }
        }

        public ProcessResultResource Create(DiseaseCategoryResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new DiseaseCategory();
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

        public ProcessResultResource Update(DiseaseCategoryResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.DiseaseCategory.Find(_res.Id);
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
                db.Delete<DiseaseCategory>(id, userId);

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
