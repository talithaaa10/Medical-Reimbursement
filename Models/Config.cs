using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class Config : IModel
    {
        public Guid Id { get; set; }
        public string ConfigCode { get; set; }

        [Precision(18, 2)]
        public decimal? NumericValue { get; set; }
        public string StringValue { get; set; }
        public DateTime? DateValue { get; set; }
        public string ParentItem { get; set; }
        public bool? BoolValue { get; set; }
        public string Option1 { get; set; }
        public string Option2 { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DateCreated { get; set; }
        public DateTime? DateUpdated { get; set; }
        public string CreatedBy { get; set; }
        public string UpdatedBy { get; set; }

    }
}
