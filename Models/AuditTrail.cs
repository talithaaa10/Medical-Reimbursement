using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public class AuditTrail
    {
        public Guid Id { get; set; }
        public string ActionType { get; set; }
        public string TableName { get; set; }
        public Guid PrimaryKey { get; set; }
        public string ColumnName { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public DateTime Date { get; set; }
        public string UserId { get; set; }
    }
}
