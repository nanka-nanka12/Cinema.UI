using System;
using System.Collections.Generic;
using System.Text;

namespace Cinema.Domain.Models
{
    public class Admin : User
    {
        public Admin() => Role = UserRole.Admin;

        public override string DisplayMenu() => "Admin menu";
    }
}
