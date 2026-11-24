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
    public class MenuService
    {
        private readonly DataContext db;

        public MenuService(DataContext db)
        {
            this.db = db;
        }
        public MenuResource Get(Guid? id)
        {            
            return db.Get<Menu, MenuResource>(id);
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {

            var query = db.GetQuery<Menu>().Project().To<MenuResource>();
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public object GetFunctionList(DataSourceLoadOptions loadOptions)
        {

            var query = db.GetQuery<Menu>().Where(x=> x.Type== "Screen").Project().To<MenuResource>();
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public object LookupParent(DataSourceLoadOptions loadOptions, string MenuType)
        {
            var query = db.GetQuery<Menu>();
            if (MenuType == "Button")
                query = query.Where(x => x.Type == "Screen");
            if (MenuType == "Screen")
                query = query.Where(x => x.Type == "Menu");
            if (MenuType == "Menu")
                query = query.Where(x => x.Type == "Menu");
            if (MenuType == null)
                query = query.Where(x => x.Type == "Nothing");

            query = query.Select(x => new Menu { Id = x.Id, MenuName = x.Parent.MenuName + " -> " + x.MenuName });
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        private void ValidateResource(MenuResource userRes)
        {

            if (userRes.MenuName.IsEmpty())
                throw new BadRequestException("Menu Name cannot be empty.");

            if (db.GetQuery<Menu>().Any(x => x.Id != userRes.Id && x.MenuName == userRes.MenuName && x.ParentId == userRes.ParentId))
                throw new BadRequestException("Menu is already exists.");


        }
        public MenuResource Create(MenuResource _res, string userId)
        {
            ValidateResource(_res);

            var res = new Menu();
            res.MapFrom(_res);

            db.Create(res, userId);

            if (res.Type == "Screen")
            {
                var add = new Menu
                {
                    MenuName = "Add",
                    ParentId = res.Id,
                    MenuSeq = 0,
                    Type = "Button"
                };
                db.Create(add, userId);

                var update = new Menu
                {
                    MenuName = "Update",
                    ParentId = res.Id,
                    MenuSeq = 1,
                    Type = "Button"
                };
                db.Create(update, userId);

                var delete = new Menu
                {
                    MenuName = "Delete",
                    ParentId = res.Id,
                    Type = "Button",
                    MenuSeq = 2
                };
                db.Create(delete, userId);

            }
            db.SaveChanges();

            return Get(res.Id);
        }
        public MenuResource Update(MenuResource _res, string userId)
        {
            ValidateResource(_res);

            var res = db.Menu.Find(_res.Id);
            res.MapFrom(_res);

            db.Update(res, userId);

            db.SaveChanges();

            return Get(res.Id);
        }

        public void Delete(Guid? id, string userId)
        {
            if (id.HasValue)
            {
                var childMenus = db.GetQuery<Menu>().Where(x => x.ParentId == id.Value).ToList();
                foreach (var child in childMenus)
                {
                    db.Delete<Menu>(child.Id, userId);
                }
            }

            db.Delete<Menu>(id, userId);

            db.SaveChanges();
        }
    }
}
