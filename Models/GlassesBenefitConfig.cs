using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class GlassesBenefitConfig : IModel
    {
        public Guid Id { get; set; }
        [Precision(18, 4)]
        public decimal FrameLimit { get; set; }
        public int FramePeriodYears { get; set; }
        [Precision(18, 4)]
        public decimal LensLimit { get; set; }
        public int LensPeriodYears { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
    }
}
