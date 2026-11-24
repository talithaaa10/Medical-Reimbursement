using System;

namespace MedicalReimbursement.Models
{
    public class ReimbursementReportItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid? ReimbursementId { get; set; }
        public string ReimbursementNo { get; set; } = "-";

        public DateTime? ReceiptDate { get; set; }
        public DateTime? ReceiptFileDate { get; set; }
        public DateTime? InvoiceDate { get; set; }

        public string EmployeeCode { get; set; } = "-";
        public string EmployeeName { get; set; } = "-";
        public string Division { get; set; } = "-";
        public string PatientName { get; set; } = "-";
        public string CostCode { get; set; } = "-";
        public string CostCodeDescription { get; set; } = "-";

        public decimal Nominal { get; set; }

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
    }
}
