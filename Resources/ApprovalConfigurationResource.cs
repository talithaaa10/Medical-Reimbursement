using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ApprovalConfigurationResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        [Mapping("Menu.MenuName")]
        public string MenuName { get; set; }
        public Guid? MenuId { get; set; }
        public bool IsActive { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }

        public List<ApprovalConfigurationDetailResource> Details { get; set; }
    }

    public class ApprovalConfigurationDetailResource
    {
        public Guid Id { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        public int Sequence { get; set; }
        public string Approver { get; set; }
        public string Name { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }
    public class ApprovalConfigurationDetailTempResource
    {
        public Guid Id { get; set; }
        public Guid Key { get; set; }
        public string Name { get; set; }
        public int Sequence { get; set; }
        public string[] Approver { get; set; }

    }
}
