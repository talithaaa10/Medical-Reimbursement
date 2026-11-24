using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Data
{
  

    public static class DataContextExtensions
    {
        public static void Create<TModel>(this DataContext db, TModel model, string createdById)
            where TModel : class, IModel, new()
        {
            model.Id = Guid.NewGuid();
            model.IsDeleted = false;
            model.DateCreated = DateTime.Now;
            model.CreatedBy = createdById;
            db.Set<TModel>().Add(model);
        }

        public static void Insert<TModel>(this DataContext db, TModel model)
            where TModel : class
        {
            db.Set<TModel>().Add(model);
            db.SaveChanges();
        }

        public static void Update<TModel>(this DataContext db, TModel model, string modifiedById)
            where TModel : class, IModel, new()
        {
            model.DateUpdated = DateTime.Now;
            if (modifiedById != null)
            {
                model.UpdatedBy = modifiedById;
            }
        }

        public static void Delete<TModel>(this DataContext db, Guid? id, string deletedById)
            where TModel : class, IModel, new()
        {
            var model = db.Set<TModel>().Find(id);
            model.IsDeleted = true;
            model.DateUpdated = DateTime.Now;
            model.UpdatedBy = deletedById;
        }

        public static void Delete<TModel>(this DataContext db, Expression<Func<TModel, bool>> criteria, string deletedById)
            where TModel : class, IModel, new()
        {
            var listId = db.Set<TModel>().Where(criteria).Select(x => x.Id);
            foreach (var id in listId)
            {
                var model = db.Set<TModel>().Find(id);
                model.IsDeleted = true;
                model.DateUpdated = DateTime.Now;
                model.UpdatedBy = deletedById;
            }
        }

        public static void Remove<TModel>(this DataContext db, Guid? id)
            where TModel : class, IModel, new()
        {
            var model = db.Set<TModel>().Find(id);
            db.Set<TModel>().Remove(model);
        }

        public static void Remove<TModel>(this DataContext db, Expression<Func<TModel, bool>> criteria)
            where TModel : class, IModel, new()
        {
            var listId = db.Set<TModel>().Where(criteria).Select(x => x.Id);
            foreach (var id in listId)
            {
                var model = db.Set<TModel>().Find(id);
                db.Set<TModel>().Remove(model);
            }
        }

        public static TResult Get<TModel, TResult>(this DataContext db, Guid? id)
            where TModel : class, IModel, new()
        {
            return db.Set<TModel>()
                    .Where(x => x.Id == id)
                    .Project().To<TResult>()
                    .FirstOrDefault();
        }

        public static List<TResult> GetList<TModel, TResult>(this DataContext db) where TModel : class, IModel, new()
        {
            return db.Set<TModel>()
                    .Where(x => x.IsDeleted == false)
                    .Project().To<TResult>()
                    .ToList();
        }

        public static IQueryable<TModel> GetQuery<TModel>(this DataContext db) where TModel : class, IModel, new()
        {
            return db.Set<TModel>().Where(x => x.IsDeleted == false);
        }

        public static StampInfo GetStampInfo<TModel>(this DataContext db, Guid? id)
            where TModel : class, IModel, new()
        {
            var model = db.Set<TModel>().Find(id);

            if (model == null) return null;

            var stampInfo = new StampInfo();
            stampInfo.CreatedBy = model.CreatedBy;
            stampInfo.UpdatedBy = model.UpdatedBy;
            stampInfo.DateCreated = model.DateCreated;
            stampInfo.DateUpdated = model.DateUpdated;

            stampInfo.CreatedBy = db.User.Where(x => x.Name == model.CreatedBy).Select(x => x.UserName).FirstOrDefault();
            stampInfo.UpdatedBy = db.User.Where(x => x.Name == model.UpdatedBy).Select(x => x.UserName).FirstOrDefault();

            return stampInfo;
        }
    }

    public class StampInfo
    {
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }

        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }

        //public string CreatedBy { get; set; }
        //public string UpdatedBy { get; set; }
    }
}
