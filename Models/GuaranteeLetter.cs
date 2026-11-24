using NPOI.POIFS.Properties;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class GuaranteeLetter
    {
        [Key]
        public Guid Id { get; set; }

        public string? GuaranteeLetterNo { get; set; }
        public Guid EmployeeId { get; set; }

        public Guid PatientId { get; set; }

        public Guid MedicalProviderId { get; set; }
        public DateTime DateHospitalized { get; set; }
        public string Status { get; set; } = "Pending";

        public DateTime DateCreated { get; set; } = DateTime.Now;
        public string? CreatedBy { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string? UpdatedBy { get; set; }

        [ForeignKey("EmployeeId")]
        public virtual Employee? Employee { get; set; }

        [ForeignKey("PatientId")]
        public virtual EmployeeFamily? Patient { get; set; }

        [ForeignKey("MedicalProviderId")]
        public virtual MedicalProvider? MedicalProvider { get; set; }
    }
    }
