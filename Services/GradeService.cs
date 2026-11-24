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
    public class GradeService
    {
        private readonly DataContext db;

        public GradeService(DataContext db)
        {
            this.db = db;
        }

        public object GetList(DataSourceLoadOptions loadOptions, bool _selectBox)
        {
            var data = db.GetQuery<Grade>().Project().To<GradeResource>();
            if (_selectBox)
            {
                data = data.OrderBy(x => x.Name);
            }

            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetClasification()
        {
            var data = db.GetQuery<Grade>().GroupBy(x => x.Classification).Select(g => new { Classification = g.Key });

            data = data.OrderBy(x => x.Classification);


            return data;
        }

        public object Get(Guid Id)
        {
            var data = db.Get<Grade, GradeResource>(Id);
            return data;
        }

        private void ValidateResource(GradeResource res, ProcessResultResource result)
        {
            if (res.Name.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Grade Name cannot be empty.");
            }
        }

        public ProcessResultResource Create(GradeResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new Grade();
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

        public ProcessResultResource Update(GradeResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.Grade.Find(_res.Id);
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
                db.Delete<Grade>(id, userId);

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
