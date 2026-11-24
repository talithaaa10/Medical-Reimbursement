using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class User : IModel
    {
        public Guid Id { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string Name { get; set; }
        public Role Role { get; set; }
        public Guid? RoleId { get; set; }
        public string Position { get; set; }
        public string EmailAddress { get; set; }
        public bool IsAdUser { get; set; }
        public string SapUser { get; set; }
        public string SapPassword { get; set; }
        public string Signature { get; set; }        
        public string Division { get; set; }

        public DateTime? LastPasswordChanged { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }        
        public string CreatedBy { get; set; }        
        public string UpdatedBy { get; set; }
       

    }

    public class UserApproval : IModel
    {
        public Guid Id { get; set; }
        public User User { get; set; }
        public Guid? UserId { get; set; }
        public ApprovalConfiguration ApprovalConfiguration { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        public bool Active { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}
