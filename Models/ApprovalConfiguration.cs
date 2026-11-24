using System;

namespace MedicalReimbursement.Models
{
    public class ApprovalConfiguration : IModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public Menu Menu { get; set; }
        public Guid? MenuId { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
    public class ApprovalConfigurationDetail : IModel
    {
        public Guid Id { get; set; }
        public ApprovalConfiguration ApprovalConfiguration { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        public int Sequence { get; set; }
        public string Approver { get; set; }
        public string Name { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }

    public class ApprovalConfigurationDetailTemp
    {
        public Guid Id { get; set; }
        public Guid OriId { get; set; }
        public Guid Key { get; set; }
        public int Sequence { get; set; }
        public string Name { get; set; }
        public string Approver { get; set; }        

    }
    public class ApprovalConfigurationDetailTemp1
    {
        public Guid Id { get; set; }
        public Guid OriId { get; set; }
        public Guid Key { get; set; }
        public string Name { get; set; }
        public int Sequence { get; set; }
        public string[] Approver { get; set; }        

    }
}
