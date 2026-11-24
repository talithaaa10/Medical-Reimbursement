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
    public class GlassesBenefitConfigService
    {
        private readonly DataContext db;

        public GlassesBenefitConfigService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<GlassesBenefitConfig>().Project().To<GlassesBenefitConfigResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object Get(Guid Id)
        {
            var data = db.Get<GlassesBenefitConfig, GlassesBenefitConfigResource>(Id);
            return data;
        }

        private void ValidateResource(GlassesBenefitConfigResource res, ProcessResultResource result)
        {
            if (res.FrameLimit < 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Frame Limit cannot be negative.");
            }
            if (res.FramePeriodYears <= 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Frame Period Years must be greater than 0.");
            }
            if (res.LensLimit < 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Lens Limit cannot be negative.");
            }
            if (res.LensPeriodYears <= 0)
            {
                result.Status = "Failed";
                result.Messages.Add("Lens Period Years must be greater than 0.");
            }
        }

        public ProcessResultResource Create(GlassesBenefitConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = new GlassesBenefitConfig();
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

        public ProcessResultResource Update(GlassesBenefitConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();
            ValidateResource(_res, result);

            if (result.Status == "Success")
            {
                try
                {
                    var model = db.GlassesBenefitConfig.Find(_res.Id);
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
                db.Delete<GlassesBenefitConfig>(id, userId);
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
