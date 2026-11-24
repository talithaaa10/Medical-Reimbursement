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
    public class ConfigService
    {
        private readonly DataContext db;

        public ConfigService(DataContext db)
        {
            this.db = db;
        }
        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>();
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object Get(Guid Id)
        {
            var data = db.Get<Config, ConfigResource>(Id);
            return data;
        }
        public object GetMasterTypeList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "MASTER_TYPE").Select(x => new { Value = x.StringValue, Order = x.NumericValue }).OrderBy(x => x.Order);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetOrderSupplierImport(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "IMPORT_SUPPLIER").Select(x => new { Value = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetOrderGroup(DataSourceLoadOptions loadOptions, string? supplier)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "ORDER_GROUP" && x.ParentItem == supplier).Select(x => new { Value = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetOrderJhun(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "ORDER_JHUN").Select(x => new { Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public List<ConfigResource> GetJspSetKatashikiCategory()
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>().Where(x => x.ConfigCode == "KATASHIKI_CATEGORY").ToList();
            return data;
        }
        public object GetJspSetKatashikiCategory(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "KATASHIKI_CATEGORY").Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public List<ConfigResource> GetJspSetLine()
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>().Where(x => x.ConfigCode == "Line").ToList();
            return data;
        }
        public object GetJspSetLine(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "Line").Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetJspSetKatashikiType(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "KATASHIKI_TYPE").Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object GetJspSetGroup(DataSourceLoadOptions loadOptions, string? Category)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "JSP_GROUP" && x.ParentItem == Category).Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public List<ConfigResource> GetJspSetGroup(string? Category)
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>().Where(x => x.ConfigCode == "JSP_GROUP" && x.ParentItem == Category).ToList();
            return data;
        }
        public List<ConfigResource> GetJspSetEmissionStd()
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>().Where(x => x.ConfigCode == "EMISSION_STD").ToList();
            return data;
        }
        public object GetJspSetEmissionStd(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "EMISSION_STD").Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }

        public object GetStatus(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "ACTIVE_STATUS").Select(x => new { Display = x.StringValue, Value = x.BoolValue });
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetApprovalStatus(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "APPROVAL_STATUS").Select(x => new { Display = x.StringValue, Value = x.NumericValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetFunctionList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "FUNCTION_NAME").Select(x => new { x.Id, Value = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetCurrencyList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "CURRENCY").Select(x => new { Value = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetDivisionList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "Division").Select(x => new { Value = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public object GetOrderStatusList(DataSourceLoadOptions loadOptions)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "ORDER_STATUS").Select(x => new { Value = x.NumericValue, Text = x.StringValue }).OrderBy(x => x.Value);
            return DataSourceLoader.Load(data, loadOptions);
        }
        public string CheckParentStatus(string MasterType)
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "MASTER_TYPE" && x.StringValue == MasterType).Select(x => x.ParentItem).FirstOrDefault();
            if (data != null)
            {
                return data;
            }
            return "";
        }
        public decimal GetManHourCost()
        {
            var data = Convert.ToDecimal(db.GetQuery<Config>().Where(x => x.ConfigCode == "MAN_HOUR_COST").Select(x => x.NumericValue).FirstOrDefault());
            return data;
        }
        public string? GetImportDivision()
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "IMPORT_DIVISION").FirstOrDefault();
            if (data.IsNotEmpty())
                return data?.StringValue;
            else
                return null;
        }
        public string? GetImportHmsinTo()
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "IMPORT_HMSIN_TO").FirstOrDefault();
            if (data.IsNotEmpty())
                return data?.StringValue;
            else
                return null;
        }
        public List<ConfigResource> GetImportHmsinCc()
        {
            var data = db.GetQuery<Config>().Project().To<ConfigResource>().Where(x => x.ConfigCode == "IMPORT_HMSIN_CC").ToList();
            return data;
        }
        public string? GetImportHmsinAttn()
        {
            var data = db.GetQuery<Config>().Where(x => x.ConfigCode == "IMPORT_HMSIN_ATTN").FirstOrDefault();
            if (data.IsNotEmpty())
                return data?.StringValue;
            else
                return null;
        }
        private void ValidateResource(ConfigResource res, ProcessResultResource result)
        {

            if (res.ConfigCode.IsEmpty())
            {
                result.Status = "Failed";
                result.Messages.Add("Config Code cannot be empty.");
            }
        }
        public ProcessResultResource Create(ConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = new Config();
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
        public ProcessResultResource Update(ConfigResource _res, string userId)
        {
            var result = new ProcessResultResource();

            ValidateResource(_res, result);
            if (result.Status == "Success")
            {
                try
                {
                    var res = db.Config.Find(_res.Id);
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
        public void Delete(Guid? id, string userId)
        {
            var transaction = db.Database.BeginTransaction();
            try
            {
                db.Delete<Config>(id, userId);

                db.SaveChanges();
                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw new BadRequestException(ex.GetBaseException().Message);
            }



        }
    }
}
