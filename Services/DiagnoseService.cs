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
    public class DiagnoseService
    {
        private readonly DataContext db;

        public DiagnoseService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Diagnose>().Project().To<DiagnoseResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Diagnose>().Select(x => new { 
                Id = x.Id, 
                Description = (x.DiseaseCategory != null ? x.DiseaseCategory.Name + " - " : "") + x.Name 
            }).OrderBy(x => x.Description);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<Diagnose, DiagnoseResource>(Id);
            return data;
        }
        private void ValidateResource(DiagnoseResource res, ProcessResultResource result)
        {

            if (res.Name.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Name cannot be empty.");
            }
            if (res.DiseaseCategoryId == null || res.DiseaseCategoryId == Guid.Empty)
            {
                result.Status = "Failed";
                result.Messages.Add("Disease Category cannot be empty.");
            }
        }
        public ProcessResultResource Create(DiagnoseResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new Diagnose();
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
        public ProcessResultResource Update(DiagnoseResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.Diagnose.Find(_res.Id);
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
                db.Delete<Diagnose>(id, userId);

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
