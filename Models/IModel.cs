using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Models
{
    public interface IModel
    {
        Guid Id { get; set; }

        bool IsDeleted { get; set; }
        DateTime? DateCreated { get; set; }
        DateTime? DateUpdated { get; set; }
        string CreatedBy { get; set; }
        string UpdatedBy { get; set; }
    }
}
