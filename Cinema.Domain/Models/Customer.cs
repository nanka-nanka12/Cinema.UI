using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    public class Customer : User
    {
        public Customer() => Role = UserRole.User;

        public override string DisplayMenu() => "Customer menu";
    }
}
