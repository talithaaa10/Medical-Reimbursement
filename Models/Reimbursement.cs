using Microsoft.EntityFrameworkCore;
using NPOI.HSSF.Record.Chart;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public  class Reimbursement:IModel
    {
        public Guid Id { get; set; }
        public string ReimbursementNo { get; set; } 
        public DateTime ReimbursementDate { get; set; }
        public Employee Employee { get; set; }
        public Guid? EmployeeId { get; set; }
       
        [Precision(18, 4)]
        public decimal Amount { get; set; }
        public string AttachmentName { get; set; }
        public string AttachmentPath { get; set; }
        public int ApprovalStatus { get; set; }
        public ApprovalConfiguration ApprovalConfiguration { get; set; }
        public Guid? ApprovalConfigurationId { get; set; }
        public ApprovalRequest ApprovalRequest { get; set; }
        public Guid? ApprovalRequestId { get; set; }
        public string DocStatus { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
        public decimal ApprovedAmount { get; set; }
        public DateTime? ReceiptFileDate { get; set; }
        public string ReceiptFileBy { get; set; }
        public string ReceiptFileStatus { get; set; }

    }
    public class ReimbursementDetail : IModel
    {
        public Guid Id { get; set; }
        public Reimbursement Reimbursement { get; set; }
        public Guid? ReimbursementId { get; set; }
        public MedicalProvider MedicalProvider { get; set; }
        public Guid? MedicalProviderId { get; set; }
        public string InvoiceNumber { get; set; }
        public DateTime InvoiceDate { get; set; }        
        public EmployeeFamily Patient { get; set; }
        public Guid? PatientId { get; set; }
        public CostCode CostCode { get; set; }
        public Guid? CostCodeId { get; set; }        
        [Precision(18, 4)]
        public decimal Amount { get; set; }
        public decimal? ApprovedAmount { get; set; }         
        
        public string Description { get; set; }
        public string Remark { get; set; }
        public Diagnose Diagnose { get; set; }
        public Guid? DiagnoseId { get; set; }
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
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }
        public string AttachmentName { get; set; }
        public string AttachmentPath { get; set; }
    }
}
