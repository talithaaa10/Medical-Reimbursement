using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class CoverageConfigResource
    {
        public Guid Id { get; set; }
        public int MaxChildren { get; set; }
        public bool AllowHusband { get; set; }
        public bool AllowWife { get; set; }
        public bool AllowEmployee { get; set; }
        public bool IsActive { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }
}
