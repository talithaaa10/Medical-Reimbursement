using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class Role : IModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool SuperUser { get; set; }
        public bool IsHelpdesk { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }        
        public string CreatedBy { get; set; }                
        public string UpdatedBy { get; set; }       
    }
    public class RoleDetail : IModel
    {
        public Guid Id { get; set; }
        public Role Role { get; set; }
        public Guid? RoleId { get; set; }
        public Menu Menu { get; set; }
        public Guid? MenuId { get; set; }
        public Guid? ParentId { get; set; }
        public Guid? OriParentId { get; set; }
        public string MenuAccess { get; set; }
        public bool Active { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }        
        public string CreatedBy { get; set; }        
        public string UpdatedBy { get; set; }
    }
}
