using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class CoverageConfig : IModel
    {
        public Guid Id { get; set; }
        public int MaxChildren { get; set; }
        public bool AllowHusband { get; set; }
        public bool AllowWife { get; set; }
        public bool AllowEmployee { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}
