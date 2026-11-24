using MedicalReimbursement.Resources;
using Newtonsoft.Json;
using System.Security.Claims;

namespace MedicalReimbursement.Helpers
{
    /// <summary>
    /// Konfigurasi login yang dibaca dari appsettings.json (section "Auth").
    /// Dipakai sebagai akun login awal (tanpa database).
    /// </summary>
    public class AuthSettings
    {
        public const string SectionName = "Auth";

        public string Username { get; set; }
        public string Password { get; set; }
        public string Name { get; set; } = "Administrator";
    }

    public static class AuthConfig
    {
        /// <summary>
        /// Id tetap untuk akun admin dari konfigurasi, supaya bisa dikenali oleh RoleService.
        /// </summary>
        public static readonly Guid ConfigAdminId = new Guid("00000000-0000-0000-0000-000000000001");

        public static bool IsConfigAdmin(Guid? userId) => userId.HasValue && userId.Value == ConfigAdminId;

        public static bool IsConfigAdmin(ClaimsPrincipal user)
        {
            var deserialized = user?.Claims.FirstOrDefault(x => x.Type == ClaimTypes.UserData)?.Value;
            if (deserialized == null) return false;
            var userRes = JsonConvert.DeserializeObject<UserResource>(deserialized);
            return userRes != null && IsConfigAdmin(userRes.Id);
        }
    }
}
