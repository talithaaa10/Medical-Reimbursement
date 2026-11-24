using MedicalReimbursement.Models;
using System;

namespace MedicalReimbursement.Models
{
    public class DataRole : IModel
    {
        public Guid Id { get; set; }

        public Guid UserId { get; set; }
        public virtual User User { get; set; }

        public string Module { get; set; }

        public string AllowedDepartmentIds { get; set; }
        public string AllowedUserIds { get; set; }

        public bool IsPersonAccess { get; set; }

        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}