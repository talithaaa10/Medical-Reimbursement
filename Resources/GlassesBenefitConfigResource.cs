using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class GlassesBenefitConfigResource
    {
        public Guid Id { get; set; }
        public decimal FrameLimit { get; set; }
        public int FramePeriodYears { get; set; }
        public decimal LensLimit { get; set; }
        public int LensPeriodYears { get; set; }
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
