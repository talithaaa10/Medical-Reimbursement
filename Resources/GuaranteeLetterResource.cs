using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class GuaranteeLetterListResource
    {
        public Guid Id { get; set; }
        public string GuaranteeLetterNo { get; set; } = string.Empty;
        public DateTime DateCreated { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
    }

    public class EmployeeLookupResource
    {
        public Guid Id { get; set; }
        public string EmployeeNo { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
    }

    public class PatientLookupResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Relation { get; set; } = string.Empty;
    }

    public class LookupResource
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class GuaranteeLetterCreateResource
    {
        public Guid? Id { get; set; }
        public Guid EmployeeId { get; set; }
        public Guid PatientId { get; set; }
        public Guid MedicalProviderId { get; set; }
        public DateTime DateHospitalized { get; set; }
    }

    public class GuaranteeLetterPrintResource
    {
        public string GuaranteeLetterNo { get; set; } = string.Empty;
        public string EmployeeNo { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public DateTime DateHospitalized { get; set; }
        public string HospitalName { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
    }
}