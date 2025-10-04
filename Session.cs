using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ISTN3AS.Helpers
{
    public static class Session
    {
        internal static int UserID;

        public static int UserId { get; set; }
        public static string Username { get; set; }
        public static string Position { get; set; }
        public static int DriverID { get; set; }

    }
}
