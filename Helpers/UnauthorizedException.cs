using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalReimbursement.Helpers
{
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException() : base(ErrorMessage.ErrUnauthorized) { }

        public UnauthorizedException(string message) : base(message) { }
    }
}
