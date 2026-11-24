using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ApprovalRequestResource
    {
        public Guid Id { get; set; }
        public string FunctionName { get; set; }
        public Guid? DocId { get; set; }
        [Mapping("Creator.UserName")]
        public string UserName { get; set; }
        [Mapping("Creator.Name")]
        public string Name { get; set; }
        [Mapping("Creator.EmailAddress")]
        public string Email { get; set; }
        public Guid? CreatorId { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        [NotMappedToModel]
        public bool IsDeleted { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }

    public class ApprovalRequestDetailResource
    {
        public Guid Id { get; set; }
        [Mapping("ApprovalRequest.DocId")]
        public Guid? DocId { get; set; }
        public Guid? ApprovalRequestId { get; set; }
        public int Sequence { get; set; }
        public string Name { get; set; }
        public string Approver { get; set; }
        public string ApproverName { get; set; }
        public bool CanApprove { get; set; }
        public int ApprovalStatus { get; set; }//0:Open;1:Approved;2:Rejected
        public string ApprovalStatusText { get; set; }//0:Waiting;1:Approved;2:Rejected
        public DateTime? ApprovalDate { get; set; }
        public string ApprovalDateText { get; set; }
        public string ApprovedByText { get; set; }
        [Mapping("ApprovedBy.Name")]
        public string ApprovedByName { get; set; }
        public Guid? ApprovedById { get; set; }
        public string Remark { get; set; }
        public string Action { get; set; }
        [NotMappedToModel]
        public bool IsDeleted { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }

    public class ApprovalResponseResource
    {
        public Guid ApprovalDetailId { get; set; }
        public string Status { get; set; }
        public string Comment { get; set; }
        public bool IsRevision { get; set; }
    }
}
