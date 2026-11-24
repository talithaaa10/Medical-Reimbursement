using Newtonsoft.Json;
using MedicalReimbursement.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Helpers
{
    public static class Functions
    {
        public static UserResource GetUserResource(ClaimsPrincipal user)
        {

            var deserialized = user.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);

            return userRes;
        }

        public static List<RoleDetailMenuResource> GetUserMenu(ClaimsPrincipal user)
        {

            var deserialized = user.Claims.FirstOrDefault(x => x.Type == ClaimTypes.Role)?.Value;
            var userRole = JsonConvert.DeserializeObject<List<RoleDetailMenuResource>>(deserialized);
            return userRole;

        }
        public static bool HasAccess(UserResource userRes, string module)
        {
            if (userRes == null) return false;

            if (userRes.IsAdministrator) return true;

            if (userRes.Privileges != null)
            {
                var listPrivilege = userRes.Privileges.Split(';');
                if (userRes.IsAdministrator || listPrivilege.Any(x => x == module))
                    return true;
            }

            return false;
        }
        //public static AccessRight GetAccessRight(UserResource userRes, string module)
        //{

        //	if (userRes == null) return new AccessRight();

        //	if (userRes.IsAdministrator) {
        //		var ar = new AccessRight {Create=true,Update=true,Delete=true };
        //		return ar;
        //	}

        //	if (userRes.Privileges != null)
        //	{
        //		var _mod = module.Replace(" ", "");
        //		var ar = new AccessRight {Create=false,Delete=false,Update=false };
        //		string privilages = userRes.Privileges.Replace(" ", "").Replace("-", "");
        //		var listPrivilege = privilages.Split(';').Where (x=> x.Contains(_mod));
        //		foreach(var item in listPrivilege)
        //		{
        //			if (item == _mod + "Create") ar.Create = true; 
        //			if(item== _mod + "Update") ar.Update = true;
        //			if (item == _mod + "Delete") ar.Delete = true; 
        //		}
        //		return ar;
        //		/*if (userRes.IsAdministrator || listPrivilege.Any(x => x == module))
        //			return true;*/
        //	}

        //	return new AccessRight();
        //}

    }
}
