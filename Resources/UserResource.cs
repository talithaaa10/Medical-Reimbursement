using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class UserResource
    {
        public Guid Id { get; set; }
        public string UserName { get; set; }
        public string Name { get; set; }

        [Mapping("Role.Name")]
        public string Role { get; set; }
        public Guid? RoleId { get; set; }

        [Mapping("Role.SuperUser")]
        public bool IsAdministrator { get; set; }

        [Mapping("Role.IsHelpdesk")]
        public bool IsHelpdesk { get; set; }

        [Mapping("Role.Privileges")]
        public string Privileges { get; set; }

        public string Division { get; set; }
        
        public string Position { get; set; }
        public string EmailAddress { get; set; }
        public bool IsAdUser { get; set; }
       
        public bool AllPlant { get; set; }
        public string Signature { get; set; }
        public string Password { get; set; }
        public string SapUser { get; set; }
        public string SapPassword { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }

    public class EditUserResource
    {
        public Guid Id { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string Name { get; set; }
        public Guid? RoleId { get; set; }
        public Guid? DivisionId { get; set; }
        public string EmailAddress { get; set; }
        public bool IsAdUser { get; set; }
        public string Signature { get; set; }
        public string SapUser { get; set; }
        public string SapPassword { get; set; }
        public string Division { get; set; }

    }

    public class ProfileResource
    {
        public Guid Id { get; set; }
        public string UserName { get; set; }
        public string Name { get; set; }
        public string EmailAddress { get; set; }
        public bool IsAdUser { get; set; }
        public string SapUser { get; set; }
        public string SapPassword { get; set; }
    }

    public class UserApprovalResource
    {
        public Guid Id { get; set; }
        public Guid? UserId { get; set; }
        [Mapping("ApprovalConfiguration.Menu.MenuName")]
        public string FunctionName { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        [Mapping("ApprovalConfiguration.Name")]
        public string ApprovalConfigurationName { get; set; }        
        public bool Active { get; set; }
    }
    public class UserWarehouseResource
    {
        public Guid Id { get; set; }
        public Guid? UserId { get; set; }
        public Guid? WarehouseId { get; set; }
        [Mapping("Warehouse.Name")]
        public string Warehouse { get; set; }
        public bool HasAccess { get; set; }
    }
}
