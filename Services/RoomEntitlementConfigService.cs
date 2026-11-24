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
    public class RoomEntitlementConfigService
    {
        private readonly DataContext db;

        public RoomEntitlementConfigService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<RoomEntitlementConfig>().Project().To<RoomEntitlementConfigResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object Get(Guid Id)
        {
            var data = db.Get<RoomEntitlementConfig, RoomEntitlementConfigResource>(Id);
            return data;
        }

        private void ValidateResource(RoomEntitlementConfigResource res, ProcessResultResource result)
        {
            if (res.Classification.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Classification cannot be empty.");
            }
            if (res.RoomClass.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Room Class cannot be empty.");
            }
        }

        public ProcessResultResource Create(RoomEntitlementConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = new RoomEntitlementConfig();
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

        public ProcessResultResource Update(RoomEntitlementConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = db.RoomEntitlementConfig.Find(_res.Id);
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
                db.Delete<RoomEntitlementConfig>(id, userId);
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
