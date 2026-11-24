using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class RecapReimbursement
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string EmployeeCode { get; set; } = "-";
        public string EmployeeName { get; set; } = "-";
        public string Division { get; set; } = "-";
        public DateTime? ReceiptFileDate { get; set; }
        public decimal GlassesFrame { get; set; }
        public decimal GlassesLens { get; set; }
        public decimal TotalGlasses { get; set; }

        public decimal OutpatientIHC { get; set; }
        public decimal OutpatientMiracle { get; set; }
        public decimal OutpatientRecom { get; set; }
        public decimal OutpatientMedical { get; set; }
        public decimal TotalOutpatient { get; set; }

        public decimal InpatientMiracle { get; set; }
        public decimal InpatientRS { get; set; }
        public decimal InpatientReimbur { get; set; }
        public decimal InpatientPM { get; set; }

        public decimal TotalInpatient { get; set; }
        public decimal TotalPayToEmployee { get; set; }
        public decimal TotalPayByCompany { get; set; }

        public DateTime? DateCreated { get; set; } = DateTime.Now;
        public string CreatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
