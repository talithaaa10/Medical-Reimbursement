using Microsoft.EntityFrameworkCore;
using MedicalReimbursement.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Resources
{
    public class ConfigResource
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
        [NotMappedToModel]
        public DateTime? DateCreated { get; set; }
        [NotMappedToModel]
        public DateTime? DateUpdated { get; set; }
        [NotMappedToModel]
        public string CreatedBy { get; set; }
        [NotMappedToModel]
        public string UpdatedBy { get; set; }
    }

    public class EmailTemplateResource
    {
        public string Column { get; set; }
        public string Value { get; set; }
    }
}
