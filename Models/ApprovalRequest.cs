using System;

namespace MedicalReimbursement.Models
{
    public class ApprovalRequest : IModel
    {
        public Guid Id { get; set; }
        public string FunctionName { get; set; }
        public Guid? DocId { get; set; }
        public User Creator { get; set; }
        public Guid? CreatorId { get; set; }
        public ApprovalConfiguration ApprovalConfiguration { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
    public class ApprovalRequestDetail : IModel
    {
        public Guid Id { get; set; }
        public ApprovalRequest ApprovalRequest { get; set; }
        public Guid? ApprovalRequestId { get; set; }
        public int Sequence { get; set; }
        public string Name { get; set; }
        public string Approver { get; set; }
        public int ApprovalStatus { get; set; }//0:Open;1:Approved;2:Rejected
        public DateTime? ApprovalDate { get; set; }
        public User ApprovedBy { get; set; }
        public Guid? ApprovedById { get; set; }
        public string Remark { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}
