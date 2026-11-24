using DevExtreme.AspNet.Data;
using DevExtreme.AspNet.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using MedicalReimbursement.Data;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
// using System.DirectoryServices;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Services
{
    public class UserService
    {
        private readonly DataContext db;
        private readonly IConfiguration configuration;


        public UserService(DataContext db, IConfiguration configuration)
        {
            this.db = db;
            this.configuration = configuration;

        }
        public UserResource Get(Guid? id)
        {
            var userRes = db.Get<User, UserResource>(id);
            userRes.Password = StringEncryptor.Decrypt(userRes.Password);
            userRes.SapPassword = StringEncryptor.Decrypt(userRes.SapPassword);
            return userRes;
        }
        //public UserPlantResource GetUserPlant(Guid? id)
        //{
        //    var userRes = db.Get<UserPlant, UserPlantResource>(id);
        //    return userRes;
        //}
        public UserApprovalResource GetUserApproval(Guid? id)
        {
            var userRes = db.Get<UserApproval, UserApprovalResource>(id);
            return userRes;
        }

        public UserResource Login(string userName, string password)
        {
            var userSc = db.User.Where(x => x.IsDeleted == false && x.UserName == userName.Replace("@hino-motors.co.id", "")).Project().To<UserResource>().FirstOrDefault();
            bool isExist;

            if (userSc == null)
            {
                isExist = false;

                var tempUser = new UserResource
                {
                    UserName = userName.Replace("@hino-motors.co.id", "")                    
                };

                //get config
                var roleName = db.GetQuery<Config>().Where(x=> x.ConfigCode== "ROLE_DEFAULT").Select(x => x.StringValue).FirstOrDefault();
                var roleId=db.GetQuery<Role>().Where(x => x.Name == roleName).Select(x => x.Id).FirstOrDefault();

                var userAD = LoginAD(isExist, tempUser, password);
                if (userAD != null)
                {
                    var res = new User
                    {
                        Id = Guid.NewGuid(),
                        UserName = userAD.UserName,
                        Name = userAD.Name,
                        EmailAddress = userAD.EmailAddress,
                        IsAdUser = true,
                        Division = userAD.Division,
                        RoleId = roleId
                    };
                    db.Create(res, userAD.UserName);
                    db.SaveChanges();

                    return Get(res.Id);
                }
                else
                {
                    throw new BadRequestException("Incorrect User or Password. Please check your credentials and try again.");
                }

            }
            else if (userSc.IsAdUser)
            {
                isExist = true;

                return LoginAD(isExist, userSc, password);
            }
            else
            {
                if (userSc.Password == StringEncryptor.Encrypt(password))
                {
                    return userSc;
                }
                else
                {
                    throw new BadRequestException("Incorrect User or Password. Please check your credentials and try again.");
                }
            }
        }

        public UserResource LoginAD(bool isExist, UserResource res, string password)
        {
            throw new BadRequestException("Active Directory login tidak aktif pada mode standalone. Silakan gunakan user database.");
        }


        public bool IsPasswordExpired(string username)
        {
            var user = db.User.Where(x => x.UserName == username).FirstOrDefault();
            //if (user. == null) return true;

            //return (DateTime.Now - user.LastPasswordChanged.Value).TotalDays >= 90;
            return true;
        }

        public object GetList(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<User>().Project().To<UserResource>();
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }

        //public object GetUserPlantList(DataSourceLoadOptions loadOptions, Guid Id)
        //{
        //    var query = db.GetQuery<UserPlant>().Where(x => x.UserId == Id).Project().To<UserPlantResource>();
        //    var data = DataSourceLoader.Load(query, loadOptions);
        //    return data;
        //}
        //public object GetUserApprovalList(DataSourceLoadOptions loadOptions, Guid Id)
        //{
        //    var query = db.GetQuery<UserApproval>().Where(x => x.UserId == Id).Project().To<UserApprovalResource>();
        //    var data = DataSourceLoader.Load(query, loadOptions);
        //    return data;
        //}

        public object GetLookup(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<User>().Select(x => new { Id = x.Id, x.UserName, x.Name });
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        public object GetLookup2(DataSourceLoadOptions loadOptions)
        {
            var query = db.GetQuery<User>().Select(x => new { Id = x.Id, Description = x.Name + " - " + x.Division });
            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }

        private bool ValidatePassword(string password)
        {
            const int MIN_LENGTH = 8;
            const int MAX_LENGTH = 15;

            if (password == null) throw new ArgumentNullException();

            bool meetsLengthRequirements = password.Length >= MIN_LENGTH && password.Length <= MAX_LENGTH;
            bool hasUpperCaseLetter = false;
            bool hasLowerCaseLetter = false;
            bool hasDecimalDigit = false;


            if (meetsLengthRequirements)
            {
                foreach (char c in password)
                {
                    if (char.IsUpper(c)) hasUpperCaseLetter = true;
                    else if (char.IsLower(c)) hasLowerCaseLetter = true;
                    else if (char.IsDigit(c)) hasDecimalDigit = true;
                }
            }

            bool isValid = meetsLengthRequirements
                                    && hasUpperCaseLetter
                                    && hasLowerCaseLetter
                                    && hasDecimalDigit
                                    ;
            return isValid;

        }
        private void ValidateResource(UserResource userRes)
        {


            if (userRes.UserName.IsEmpty())
                throw new BadRequestException("User Name cannot be empty.");
            if (userRes.Name.IsEmpty())
                throw new BadRequestException("Name cannot be empty.");

            if (userRes.RoleId.IsEmpty())
                throw new BadRequestException("Role cannot be empty.");
            if (userRes.EmailAddress.IsEmpty())
                throw new BadRequestException("Email address cannot be empty.");
            if (!userRes.IsAdUser)
            {
                if (userRes.Password.IsEmpty())
                    throw new BadRequestException("Passsword cannot be empty.");

                if (!ValidatePassword(userRes.Password))
                    throw new BadRequestException("Password not meet minimum required pattren<br>*) Please review for password pattern<br>*)Minimim Lenght:<b>8Digit</b><br>*)Maximum Length:<b>15 Digit</b><br>*)Pattern:<b>Password should be contain Numberic, LowerCase and Upper Case</b>");
            }


            if (db.GetQuery<User>().Any(x => x.Id != userRes.Id && x.UserName == userRes.UserName))
                throw new BadRequestException("User is already exists.");


        }
        public UserResource Create(UserResource _res, string userId)
        {
            ValidateResource(_res);

            var res = new User();
            res.MapFrom(_res);
            res.Password = StringEncryptor.Encrypt(_res.Password);
            res.SapPassword = StringEncryptor.Encrypt(_res.SapPassword);

            db.Create(res, userId);

            db.SaveChanges();

            return Get(res.Id);
        }
        public UserResource Update(UserResource _res, string userId)
        {
            ValidateResource(_res);

            var res = db.User.Find(_res.Id);
            string ttd = res.Signature;
            _res.Signature = ttd;
            res.MapFrom(_res);

            res.Password = StringEncryptor.Encrypt(_res.Password);
            db.Update(res, userId);
            db.SaveChanges();

            return Get(res.Id);
        }

        public void Delete(Guid? id, string userId)
        {
            //if (db.GetQuery<Department>().Any(x => x.DivisionId == id))
            //    throw new BadRequestException("Cannot delete this data, because used in Department");


            db.Delete<User>(id, userId);

            db.SaveChanges();
        }

        //private void ValidateUserPlantResource(UserPlantResource userRes)
        //{


        //    //if (userRes.UserId.IsEmpty())
        //    //    throw new BadRequestException("User cannot be empty.");
        //    //if (userRes.PlantId.IsEmpty())
        //    //    throw new BadRequestException("Plant cannot be empty.");


        //    //if (db.GetQuery<UserPlant>().Any(x => x.Id != userRes.Id && x.UserId == userRes.UserId && x.PlantId == userRes.PlantId))
        //    //    throw new BadRequestException("User plant is already exists.");


        //}
        private void ValidateUserApprovalResource(UserApprovalResource userRes)
        {


            if (userRes.FunctionName.IsEmpty())
                throw new BadRequestException("Function name cannot be empty");
            if (userRes.ApprovalConfigurationId.IsEmpty())
                throw new BadRequestException("Approval cannot be empty");
            //if (userRes.PlantId.IsEmpty())
            //    throw new BadRequestException("Plant cannot be empty.");


            //if (db.GetQuery<UserPlant>().Any(x => x.Id != userRes.Id && x.UserId == userRes.UserId && x.PlantId == userRes.PlantId))
            //    throw new BadRequestException("User plant is already exists.");


        }
        //public UserPlantResource CreateUserPlant(UserPlantResource _res, string userId)
        //{
        //    ValidateUserPlantResource(_res);

        //    var res = new UserPlant();
        //    res.MapFrom(_res);

        //    db.Create(res, userId);

        //    db.SaveChanges();

        //    return GetUserPlant(res.Id);
        //}
        //public UserPlantResource UpdateUserPlant(UserPlantResource _res, string userId)
        //{
        //    ValidateUserPlantResource(_res);

        //    var res = db.UserPlant.Find(_res.Id);
        //    res.MapFrom(_res);
        //    db.Update(res, userId);
        //    db.SaveChanges();

        //    return GetUserPlant(res.Id);
        //    //return null;
        //}

        //public void DeleteUserPlant(Guid? id, string userId)
        //{
        //    db.Delete<UserPlant>(id, userId);

        //    db.SaveChanges();
        //}

        public UserApprovalResource CreateUserApproval(UserApprovalResource _res, string userId)
        {
            ValidateUserApprovalResource(_res);

            var res = new UserApproval();
            res.MapFrom(_res);

            db.Create(res, userId);

            db.SaveChanges();

            //return GetUserApproval(res.Id);
            return null;
        }
        public UserApprovalResource UpdateUserApproval(UserApprovalResource _res, string userId)
        {
            ValidateUserApprovalResource(_res);

            var res = db.UserApproval.Find(_res.Id);
            res.MapFrom(_res);
            db.Update(res, userId);
            db.SaveChanges();
            return null;
            // return GetUserApproval(res.Id);
            //return null;
        }

        public void DeleteUserApproval(Guid? id, string userId)
        {
            db.Delete<UserApproval>(id, userId);

            db.SaveChanges();
        }

        public ProfileResource GetProfile(Guid? userId)
        {
            var user = db.GetQuery<User>().Where(x => x.Id == userId).FirstOrDefault();

            var userSC = db.User.Where(x => x.UserName == user.UserName).FirstOrDefault();
            var profile = new ProfileResource
            {
                // EmailAddress = userSC.Email,

                UserName = userSC.UserName
            };
            return profile;
        }
        public void UpdateProfile(string userId, ProfileResource res, string oldPassword, string newPassword, string confirmation)
        {
            bool pasChange = false;
            var user = db.User.Find(res.Id);
            var userSC = db.User.Where(x => x.UserName == res.UserName).FirstOrDefault();


            if (res.EmailAddress.IsEmpty())
                throw new BadRequestException("Email address cannot blank");

            if (res.Name.IsEmpty())
                throw new BadRequestException("User description cannot blank");

            if (oldPassword.IsNotEmpty() || newPassword.IsNotEmpty() || confirmation.IsNotEmpty())
                pasChange = true;

            if (pasChange)
            {
                //if (newPassword != confirmation)
                //    throw new BadRequestException("New Password and Confirmation did not match.");

                //if (user.Password != StringEncryptor.Encrypt(oldPassword))
                //    throw new BadRequestException("Password did not match.");

                //if (!ValidatePassword(newPassword))
                //    throw new BadRequestException("Password not meet minimum required pattren<br>*) Please review for password pattern<br>*) Minimim Lenght:<b>8Digit</b><br>*) Maximum Length:<b>15 Digit</b><br>*) Pattern:<b>Password should be contain Numberic, LowerCase and Upper Case</b>");

                //user.Password = StringEncryptor.Encrypt(newPassword);
                //user.LastPasswordChanged = DateTime.Now;

                //userSC.Password = StringEncryptor.Encrypt(newPassword); ;
                //userSC.LastPasswordChanged = DateTime.Now;
            }

            user.Name = res.Name;

            db.Update(user, userId);
            db.SaveChanges();
        }


        public object GetUserApproval(DataSourceLoadOptions loadOptions, Guid UserId, string UserName)
        {
            string dbSchema = "Admin";

            string strSQL = $@"INSERT INTO {dbSchema}.UserApproval       
                                           (Id,UserId,ApprovalConfigurationId,Active,IsDeleted,DateCreated,CreatedBy)
                                    SELECT NEWID(),'{UserId}',Id,0,0,GETDATE(),'{UserName}' FROM {dbSchema}.ApprovalConfiguration
                                    WHERE IsDeleted=0 AND Id NOT IN (SELECT ApprovalConfigurationId FROM {dbSchema}.UserApproval WHERE UserId='{UserId}');
                                    DELETE FROM {dbSchema}.UserApproval WHERE ApprovalConfigurationId IN (SELECT Id FROM {dbSchema}.ApprovalConfiguration WHERE IsDeleted=1);";

            db.Database.ExecuteSqlRaw(strSQL);
            var query = db.GetQuery<UserApproval>()
                .Where(x => x.UserId == UserId)
                .Project().To<UserApprovalResource>();

            var data = DataSourceLoader.Load(query, loadOptions);
            return data;
        }
        //public void UpdateUserApproval(Guid key, string values, string userName)
        //{
        //    var item = db.GetQuery<UserApproval>().Where(x => x.Id == key).FirstOrDefault();
        //    var res = Newtonsoft.Json.JsonConvert.DeserializeObject<UserApproval>(values);
        //    item.HasAccess = res.HasAccess;

        //    db.Update(item, userName);
        //    db.SaveChanges();
        //}
        //public object GetUserWarehouse(DataSourceLoadOptions loadOptions, Guid UserId, string UserName)
        //{

        //    string strSQL = $@"INSERT INTO UserWarehouse (Id,UserId,WarehouseId,IsDeleted,DateCreated,CreatedBy,HasAccess)
        //                            SELECT NEWID(),'{UserId}',Id,0,GETDATE(),'{UserName}',0 FROM Warehouse
        //                            WHERE IsDeleted=0 AND Id NOT IN (SELECT WarehouseId FROM UserWarehouse WHERE UserId='{UserId}');
        //                            DELETE FROM UserWarehouse WHERE WarehouseId IN (SELECT Id FROM UserWarehouse WHERE IsDeleted=1);";

        //    db.Database.ExecuteSqlRaw(strSQL);
        //    var query = db.GetQuery<UserWarehouse>()
        //        .Where(x => x.UserId == UserId)
        //        .Project().To<UserWarehouseResource>();

        //    var data = DataSourceLoader.Load(query, loadOptions);
        //    return data;
        //}
        //public void UpdateUserWarehouse(Guid key, string values, string userName)
        //{
        //    var item = db.GetQuery<UserWarehouse>().Where(x => x.Id == key).FirstOrDefault();
        //    var res = Newtonsoft.Json.JsonConvert.DeserializeObject<UserWarehouse>(values);
        //    item.HasAccess = res.HasAccess;

        //    db.Update(item, userName);
        //    db.SaveChanges();
        //}

        //public ProcessResultResource UploadSignature(string FilePath, Guid Id, string userNmae)
        //{
        //    var result = new ProcessResultResource();

        //    if (FilePath.IsEmpty())
        //    {
        //        result.Status = "Failed";
        //        result.Messages.Add(ErrorMessage.SetErrorRequired("File"));
        //    }


        //    if (result.Status == "Success")
        //    {
        //        try
        //        {
        //            var user = db.GetQuery<User>().Where(x => x.Id == Id).FirstOrDefault();
        //            user.Signature = FilePath;
        //            db.Update(user, userNmae);
        //            db.SaveChanges();
        //        }
        //        catch (Exception ex)
        //        {
        //            result.Status = "Failed";
        //            result.Messages.Add(ex.GetBaseException().Message);
        //        }


        //    }
        //    return result;
        //}

    }
}
