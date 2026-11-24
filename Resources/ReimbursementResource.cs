using DevExpress.Portable;
using MedicalReimbursement.Helpers;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ReimbursementResource
    {
        public Guid Id { get; set; }
        public string ReimbursementNo { get; set; }
        public DateTime ReimbursementDate { get; set; }
        public Guid? EmployeeId { get; set; }
        [Mapping("Employee.EmployeeNo")]
        public string EmployeeCode { get; set; }
        [Mapping("Employee.EmployeeName")]
        public string EmployeeName { get; set; }
        [Mapping("Employee.Directorate.Name")]
        public string Directorate { get; set; }
        public Guid? DirectorateId { get; set; }
        [Mapping("Employee.Division.Name")]
        public string Division { get; set; }
        [Mapping("Employee.Department.Name")]
        public string Department { get; set; }
        public decimal ApprovedAmount { get; set; }

        public decimal Amount { get; set; }
        [Mapping("MedicalProvider.Name")]
        public string MedicalProvider { get; set; }
        public Guid? MedicalProviderId { get; set; }
        public int ApprovalStatus { get; set; }
        public string ApprovalStatusText { get; set; }
        public string ApprovalStatusText1 { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }        
        public Guid? ApprovalRequestId { get; set; }
        public string DocStatus { get; set; }
        public DateTime? InvoiceDate { get; set; }
        public DateTime? DiagnoseDate { get; set; }
        public DateTime? VerificationDate { get; set; }
        public string VerificationStatus { get; set; }
        public DateTime? ReceiptFileDate { get; set; }
        public string ReceiptFileBy { get; set; }
        public string ReceiptFileStatus { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }
    
    public class ReimbursementDetailResource
    {
        public Guid Id { get; set; }
        public Guid? ReimbursementId { get; set; }        
        public Guid? MedicalProviderId { get; set; }
        [Mapping("MedicalProvider.Name")]
        public string ProviderName { get; set; }
        [Mapping("Reimbursement.ReimbursementNo")]
        public string ReimbursementNo { get; set; }
        [Mapping("Reimbursement.Employee.EmployeeNo")]
        public string EmployeeCode { get; set; }
        [Mapping("Reimbursement.Employee.EmployeeName")]
        public string EmployeeName { get; set; }
        [Mapping("Reimbursement.Employee.Division.Name")]
        public string EmployeeDivision { get; set; }
        [Mapping("Reimbursement.Employee.Department.Name")]
        public string EmployeeDepartment { get; set; }
        public string AttachmentName { get; set; }
        public string AttachmentPath { get; set; }
        public string InvoiceNumber { get; set; }
        public DateTime InvoiceDate { get; set; }        
        [Mapping("Patient.Name")]
        public string PatientName { get; set; }        
        [Mapping("CostCode.Code")]
        public string CostCode { get; set; }
        public Guid? CostCodeId { get; set; }        
        public Guid? PatientId { get; set; }        
        [Mapping("Patient.FamilyRelation.Code")]
        public string PatientCode { get; set; }
        public string KelasKamarDipilih { get; set; }
        public decimal Amount { get; set; }
        public decimal? ApprovedAmount { get; set; }
        public string Description { get; set; }
        public string Remark { get; set; }
        public Guid? DiagnoseId { get; set; }
        [Mapping("Diagnose.Name")]
        public string DiagnoseName { get; set; }
        public string ClinicDiagnose { get; set; }
        public string DiagnoseRemark { get; set; }
        public string DiagnoseStatus { get; set; }
        public string DiagnoseBy { get; set; }
        public string DiagnoseReject { get; set; }
        public DateTime? DiagnoseDate { get; set; }
        public string VerificationStatus { get; set; }
        public string VerificationBy { get; set; }
        public string RejectReason { get; set; }
        public DateTime? VerificationDate { get; set; }
        public DateTime? ReceiptFileDate { get; set; }
        public string ReceiptFileBy { get; set; }
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
        public bool IsAdminOverride { get; set; }
        public string OverrideReason { get; set; }

    }

}
