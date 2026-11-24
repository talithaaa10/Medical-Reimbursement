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
    public class FamilyRelationService
    {
        private readonly DataContext db;

        public FamilyRelationService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<FamilyRelation>().Project().To<FamilyRelationResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<FamilyRelation, FamilyRelationResource>(Id);
            return data;
        }
        private void ValidateResource(FamilyRelationResource res, ProcessResultResource result)
        {

            //if (res.Code.IsEmpty())
            //{
            //    result.Status = "Failed";
            //    result.Messages.Add("Code cannot be empty.");
            //}
            if (res.Name.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Name cannot be empty.");
            }
        }
        public ProcessResultResource Create(FamilyRelationResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new FamilyRelation();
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
        public ProcessResultResource Update(FamilyRelationResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.FamilyRelation.Find(_res.Id);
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
                db.Delete<FamilyRelation>(id, userId);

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
            return result  ;
        }
    }
}
