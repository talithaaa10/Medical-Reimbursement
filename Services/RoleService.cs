using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NPOI.OpenXml4Net.OPC.Internal;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using MedicalReimbursement.Data;
using MedicalReimbursement.Models;
using Microsoft.AspNetCore.Mvc;

namespace MedicalReimbursement.Services
{
    public class RoleService
    {
        private readonly DataContext db;
        //private readonly IActivityLogger activityLogger;

        public RoleService(DataContext db)
        {
            this.db = db;
            //this.activityLogger = activityLogger;
        }
        public RoleResource Get(Guid? id)
        {
            return db.Get<Role, RoleResource>(id);
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<Role>().Project().To<RoleResource>();
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public object LookupRole(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<Role>().Select(x => new { Id = x.Id, Role = x.Name });
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public object GetRoleDetail(DataSourceLoadOptions loadOptions, Guid RoleId)
        {
            var query = db.GetQuery<RoleDetail>()
                .Where(x => x.RoleId == RoleId && !x.Menu.IsDeleted)
                .Where(x => x.Menu.Type == "Menu" || (x.ParentId != null && db.RoleDetail.Any(p => p.Id == x.ParentId && !p.IsDeleted)))
                .Project().To<RoleDetailResource>();
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public List<RoleDetailResource> GetDetail(Guid? id)
        {
            return db.GetQuery<RoleDetail>().Where(x => x.RoleId == id).Project().To<RoleDetailResource>().ToList();
        }
        public List<RoleDetailMenuResource> GetDetailMenu(Guid? id)
        {
            return db.GetQuery<RoleDetail>().Where(x => x.RoleId == id && x.MenuAccess == "Authorized").Project().To<RoleDetailMenuResource>().ToList();
        }
        private void ValidateResource(RoleResource userRes)
        {

            if (userRes.Name.IsEmpty())
            {
                throw new BadRequestException("Role Name cannot be empty.");
            }


            if (db.GetQuery<Role>().Any(x => x.Id != userRes.Id && x.Name == userRes.Name))
            {
                throw new BadRequestException("Role is already exists.");
            }


        }
        public RoleResource Create(RoleResource _res, string userId)
        {
            ValidateResource(_res);

            var res = new Role();
            res.MapFrom(_res);

            db.Create(res, userId);
            //Role Detail
            var allMenus = db.GetQuery<Menu>().ToList();
            var allMenuIds = allMenus.Select(m => m.Id).ToHashSet();
            var menu = allMenus.Where(m => m.Type == "Menu" || (m.ParentId.HasValue && allMenuIds.Contains(m.ParentId.Value))).ToList();
            foreach (var _menu in menu)
            {
                var _roleDetail = new RoleDetail
                {
                    RoleId = res.Id,
                    MenuId = _menu.Id,
                    Active = true,
                    MenuAccess = "Not Authorized",
                    OriParentId = _menu.ParentId,
                };
                db.Create(_roleDetail, userId);
            }
            db.SaveChanges();
            var roldeDetail1 = db.GetQuery<RoleDetail>().Where(x => x.RoleId == res.Id).ToList();
            foreach (var _roleDetail1 in roldeDetail1)
            {
                if (_roleDetail1.OriParentId != null)
                {
                    var parent = roldeDetail1.Where(x => x.MenuId == _roleDetail1.OriParentId).FirstOrDefault();
                    var rd = db.GetQuery<RoleDetail>().Where(x => x.Id == _roleDetail1.Id).FirstOrDefault();
                    if (parent != null)
                    {
                        rd.ParentId = parent.Id;
                    }
                    db.Update(rd, userId);
                    db.SaveChanges();
                }
            }
            db.SaveChanges();

            return Get(res.Id);
        }
        public RoleResource Update(RoleResource _res, string userId)
        {
            ValidateResource(_res);

            var res = db.Role.Find(_res.Id);
            res.MapFrom(_res);

            db.Update(res, userId);

            //Role Detail
            var allMenus = db.GetQuery<Menu>().ToList();
            var allMenuIds = allMenus.Select(m => m.Id).ToHashSet();
            var roldeDetail = db.GetQuery<RoleDetail>().Where(x => x.RoleId == res.Id).Select(x => x.MenuId).ToList();
            var menu = allMenus
                .Where(m => m.Type == "Menu" || (m.ParentId.HasValue && allMenuIds.Contains(m.ParentId.Value)))
                .Where(x => !roldeDetail.Contains(x.Id));
            foreach (var _menu in menu)
            {
                var _roleDetail = new RoleDetail
                {
                    RoleId = res.Id,
                    MenuId = _menu.Id,
                    Active = true,
                    MenuAccess = "Not Authorized",
                    OriParentId = _menu.ParentId,
                };
                db.Create(_roleDetail, userId);
            }
            db.SaveChanges();
            var roldeDetail1 = db.GetQuery<RoleDetail>().Where(x => x.RoleId == res.Id).ToList();
            foreach (var _roleDetail1 in roldeDetail1)
            {
                if (_roleDetail1.OriParentId != null)
                {
                    var parent = roldeDetail1.Where(x => x.MenuId == _roleDetail1.OriParentId).FirstOrDefault();
                    var rd = db.GetQuery<RoleDetail>().Where(x => x.Id == _roleDetail1.Id).FirstOrDefault();
                    if (parent != null)
                    {
                        rd.ParentId = parent.Id;
                    }
                    db.Update(rd, userId);
                    db.SaveChanges();
                }
            }
            db.SaveChanges();

            return Get(res.Id);
        }

        public void Delete(Guid? id, string userId)
        {
            //if (db.GetQuery<Department>().Any(x => x.DivisionId == id))
            //    throw new BadRequestException("Cannot delete this data, because used in Department");


            db.Delete<Role>(id, userId);

            db.SaveChanges();
        }
        public void UpdateRoleDetail(Guid key, string values, string userId)
        {
            var item = db.GetQuery<RoleDetail>().Where(x => x.Id == key).FirstOrDefault();
            var res = Newtonsoft.Json.JsonConvert.DeserializeObject<RoleDetail>(values);
            item.MenuAccess = res.MenuAccess;

            db.Update(item, userId);
            if (item.MenuAccess == "Authorized")
            {
                UpdateParent(item.Id, userId);
            }
            db.SaveChanges();


        }
        private void UpdateParent(Guid Id, string userId)
        {
            var item = db.GetQuery<RoleDetail>().Where(x => x.Id == Id).FirstOrDefault();
            if (item != null && item.ParentId != null)
            {
                var parent = db.GetQuery<RoleDetail>().Where(x => x.Id == item.ParentId).FirstOrDefault();
                if (parent != null)
                {
                    parent.MenuAccess = "Authorized";
                    db.Update(parent, userId);
                    //db.SaveChanges();
                    UpdateParent(parent.Id, userId);
                }
            }
        }

        public List<RoleMenuDto> GetUserRole(ClaimsPrincipal user)
        {
            var deserialized = user.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized == null)
                return new List<RoleMenuDto>();
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            // 1. Jika Administrator atau Config Admin atau RoleId belum diset:
            if (userRes.IsAdministrator || userRes.Id == AuthConfig.ConfigAdminId || userRes.RoleId == null)
            {
                var dbMenus = db.Menu.Where(m => !m.IsDeleted && m.Active).OrderBy(m => m.MenuSeq).ToList();
                if (dbMenus.Any())
                {
                    return dbMenus.Select(m => new RoleMenuDto
                    {
                        Id = m.Id,
                        RoleId = userRes.RoleId ?? Guid.Empty,
                        MenuName = m.MenuName,
                        MenuArea = m.MenuArea,
                        MenuController = m.MenuController,
                        MenuAction = m.MenuAction,
                        MenuIcon = m.MenuIcon,
                        MenuSeq = m.MenuSeq,
                        Type = m.Type,
                        ParentId = m.ParentId,
                        Active = m.Active,
                        SuperUser = true,
                        MenuAccess = "Authorized"
                    }).ToList();
                }

                return GetDefaultSystemMenu();
            }

            // 2. Jika user reguler dengan RoleId: query langsung dari tabel RoleDetail & Menu (hindari missing SQL View UserMenu)
            try
            {
                var query = from rd in db.RoleDetail
                            join m in db.Menu on rd.MenuId equals m.Id
                            join r in db.Role on rd.RoleId equals r.Id
                            where !rd.IsDeleted && !m.IsDeleted && !r.IsDeleted && rd.RoleId == userRes.RoleId
                            select new RoleMenuDto
                            {
                                Id = m.Id,
                                RoleId = rd.RoleId ?? Guid.Empty,
                                MenuName = m.MenuName,
                                MenuArea = m.MenuArea,
                                MenuController = m.MenuController,
                                MenuAction = m.MenuAction,
                                MenuIcon = m.MenuIcon,
                                MenuSeq = m.MenuSeq,
                                Type = m.Type,
                                ParentId = m.ParentId ?? rd.OriParentId,
                                Active = m.Active && rd.Active,
                                SuperUser = r.SuperUser,
                                MenuAccess = rd.MenuAccess
                            };

                return query.Where(x => x.MenuAccess == "Authorized" || x.SuperUser).ToList();
            }
            catch
            {
                return new List<RoleMenuDto>();
            }
        }

        private static List<RoleMenuDto> GetDefaultSystemMenu()
        {
            var list = new List<RoleMenuDto>();
            var rootMr = Guid.Parse("11111111-1111-1111-1111-111111111101");
            var rootAdm = Guid.Parse("11111111-1111-1111-1111-111111111102");

            list.Add(new RoleMenuDto { Id = rootMr, MenuName = "Medical Reimbursement", MenuIcon = "fa fa-medkit", MenuSeq = 1, Type = "Menu", Active = true, SuperUser = true, MenuAccess = "Authorized" });
            list.Add(new RoleMenuDto { Id = rootAdm, MenuName = "Administration", MenuIcon = "fa fa-cogs", MenuSeq = 2, Type = "Menu", Active = true, SuperUser = true, MenuAccess = "Authorized" });

            void AddScreen(Guid parent, string name, string controller, int seq, string icon = "fa fa-circle")
            {
                list.Add(new RoleMenuDto
                {
                    Id = Guid.NewGuid(),
                    ParentId = parent,
                    MenuName = name,
                    MenuController = controller,
                    MenuAction = "Index",
                    MenuArea = "MedicalReimbursement",
                    MenuIcon = icon,
                    MenuSeq = seq,
                    Type = "Screen",
                    Active = true,
                    SuperUser = true,
                    MenuAccess = "Authorized"
                });
            }

            // MR Screens
            AddScreen(rootMr, "Reimbursement Request", "ReimbursementRequest", 1, "fa fa-file-invoice-dollar");
            AddScreen(rootMr, "Reimbursement Recap", "RecapReimbursement", 2, "fa fa-receipt");
            AddScreen(rootMr, "Guarantee Letter", "GuaranteeLetter", 3, "fa fa-envelope-open-text");
            AddScreen(rootMr, "Expatriat", "Expatriat", 4, "fa fa-globe");
            AddScreen(rootMr, "Cost Code", "CostCode", 5, "fa fa-tags");
            AddScreen(rootMr, "Disease Category", "DiseaseCategory", 6, "fa fa-heartbeat");
            AddScreen(rootMr, "Diagnose", "Diagnose", 7, "fa fa-stethoscope");
            AddScreen(rootMr, "Medical Provider", "MedicalProvider", 8, "fa fa-hospital");
            AddScreen(rootMr, "Family Relation", "FamilyRelation", 9, "fa fa-users");
            AddScreen(rootMr, "Employee", "Employee", 10, "fa fa-id-card");
            AddScreen(rootMr, "Employee Family", "EmployeeFamily", 11, "fa fa-user-friends");
            AddScreen(rootMr, "Grade", "Grade", 12, "fa fa-layer-group");
            AddScreen(rootMr, "Data Role", "DataRole", 13, "fa fa-user-shield");
            AddScreen(rootMr, "Reimbursement Limit", "ReimbursementLimit", 14, "fa fa-calculator");
            AddScreen(rootMr, "Medical Budget", "MedicalBudget", 15, "fa fa-wallet");
            AddScreen(rootMr, "Coverage Config", "CoverageConfig", 16, "fa fa-sliders-h");
            AddScreen(rootMr, "Glasses Benefit Config", "GlassesBenefitConfig", 17, "fa fa-glasses");
            AddScreen(rootMr, "Room Entitlement Config", "RoomEntitlementConfig", 18, "fa fa-bed");
            AddScreen(rootMr, "Report Reimbursement", "ReportReimbursement", 19, "fa fa-chart-line");
            AddScreen(rootMr, "Receipt File", "ReceiptFile", 20, "fa fa-file-invoice");

            // Administration Screens
            AddScreen(rootAdm, "Menu Management", "Menu", 1, "fa fa-list");
            AddScreen(rootAdm, "Role Management", "Role", 2, "fa fa-user-tag");
            AddScreen(rootAdm, "User Management", "User", 3, "fa fa-user");

            return list;
        }

        public void AuthorizeMenu(Guid? userId, string module, string userName, string Schema)
        {

            if (userId == AuthConfig.ConfigAdminId) return;
            try
            {
                var user = db.GetQuery<User>().Where(x => x.Id == userId).Project().To<UserResource>().FirstOrDefault();
                if (user == null)
                {
                    //activityLogger.Log("Open Page", Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    throw new UnauthorizedException();
                }
                if (user.IsAdministrator || user.RoleId == null)
                {
                    return;
                }
                //if (user.IsAdUser)
                //{
                //    return;
                //}
                var menu = db.GetQuery<RoleDetail>().Where(x => x.RoleId == user.RoleId)
                                                    .Project().To<RoleDetailResource>()
                                                    .Where(x => x.MenuName == module
                                                             || x.MenuController == module
                                                             || (module == "RecapReimbursement" && x.MenuController == "ReimbursementRecap")).FirstOrDefault();

                if (menu?.SuperUser==true)
                {
                    return;
                }
                if (menu == null)
                {
                   // activityLogger.Log("Open Page", Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    throw new UnauthorizedException();
                }
                if (menu.MenuAccess == "Not Authorized")
                {
                    //activityLogger.Log("Open Page", Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    throw new UnauthorizedException();
                }
            }
            catch (Exception ex)
            {
                //activityLogger.Log("Open Page", Schema, module, userName, ex.GetBaseException().Message, "Failed");
                throw new BadRequestException(ex.GetBaseException().Message);
            }
        }

        public bool AuthorizeAction(Guid? userId, string module, string action, string userName, string Schema)
        {
            if (userId == AuthConfig.ConfigAdminId) return true;
            try
            {
                if (action == "Create") action = "Add";
                if (action == "Approve" || action == "Reject" || action == "Confirm") action = "Update";

                var user = db.GetQuery<User>().Where(x => x.Id == userId).Project().To<UserResource>().FirstOrDefault();
                if (user == null)
                {
                    //activityLogger.Log(action, Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    return false;
                }
                if (user.IsAdministrator || user.RoleId == null)
                    return true;

                var menu = db.GetQuery<Menu>().Where(x => x.MenuController == module).FirstOrDefault();

                var data = db.GetQuery<RoleDetail>().Where(x => x.RoleId == user.RoleId && x.OriParentId == menu.Id)// && x.Menu.MenuName==action)
                                                .Project().To<RoleDetailResource>().Where(x => x.MenuName == action).FirstOrDefault();

                var data3 = db.GetQuery<RoleDetail>().Where(x => x.RoleId == user.RoleId && x.OriParentId == menu.Id)// && x.Menu.MenuName==action)
                                                   .Project().To<RoleDetailResource>().Where(x => x.MenuName == action).FirstOrDefault();


                if (data == null)
                {
                    //activityLogger.Log(action, Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    return false;
                }
                if (data.MenuAccess == "Not Authorized")
                {
                    //activityLogger.Log(action, Schema, module, userName, ErrorMessage.ErrUnauthorized, "Failed");
                    return false;
                }
                else
                    return true;
            }
            catch (Exception ex)
            {
                //activityLogger.Log(action, Schema, module, userName, ex.GetBaseException().Message, "Failed");
                throw new BadRequestException(ex.GetBaseException().Message);
            }
            //end check access
        }

        public List<ButtonPermission> GetButtonPermission(ClaimsPrincipal user, string module, string area)
        {
            var deserialized = user.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized == null)
                return new List<ButtonPermission>();
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            if (userRes.IsAdministrator || userRes.Id == AuthConfig.ConfigAdminId || userRes.RoleId == null)
            {
                return new List<ButtonPermission>
                {
                    new ButtonPermission { ButtonName = "Add", Sequence = 0 },
                    new ButtonPermission { ButtonName = "Update", Sequence = 1 },
                    new ButtonPermission { ButtonName = "Delete", Sequence = 2 }
                };
            }

            try
            {
                var menu = db.GetQuery<Menu>().Where(x => x.MenuController == module && x.MenuArea == area && x.Active).FirstOrDefault();
                if (menu == null)
                    return new List<ButtonPermission>();

                var roles = db.Set<ButtonPermission>().Where(x => x.RoleId == userRes.RoleId && x.OriParentId == menu.Id);
                return roles.ToList();
            }
            catch
            {
                return new List<ButtonPermission>();
            }
        }

        public List<ButtonPermission> GetButtonPermission2(ClaimsPrincipal user, string module)
        {
            var deserialized = user.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized == null)
                return new List<ButtonPermission>();
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            if (userRes.IsAdministrator || userRes.Id == AuthConfig.ConfigAdminId || userRes.RoleId == null)
            {
                return new List<ButtonPermission>
                {
                    new ButtonPermission { ButtonName = "Add", Sequence = 0 },
                    new ButtonPermission { ButtonName = "Update", Sequence = 1 },
                    new ButtonPermission { ButtonName = "Delete", Sequence = 2 }
                };
            }

            try
            {
                var _user = db.GetQuery<User>().Where(x => x.Id == userRes.Id).FirstOrDefault();
                if (_user == null)
                    return new List<ButtonPermission>();

                var menu = db.GetQuery<RoleDetail>().Where(x => x.RoleId == _user.RoleId)
                                                    .Project().To<RoleDetailResource>()
                                                    .Where(x => x.MenuName == module || x.MenuController == module).ToList();

                if (!menu.Any())
                    return new List<ButtonPermission>();

                var data = db.GetQuery<RoleDetail>().Where(x => x.RoleId == _user.RoleId && x.OriParentId == menu.FirstOrDefault().Id)
                                                    .Project().To<RoleDetailResource>()
                                                    .Where(x => x.MenuAccess == "Authorized" || x.SuperUser == true)
                                                    .Select(x => new ButtonPermission
                                                    {
                                                        ButtonName = x.MenuName,
                                                        Sequence = x.MenuSeq
                                                    });

                return data.ToList();
            }
            catch
            {
                return new List<ButtonPermission>();
            }
        }
    }
}