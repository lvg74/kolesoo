using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Data.SqlClient;

namespace KoleSO
{
    internal class DB
    {
        private static string connectionString =
            @"Data Source=ILABSQLW19S1,49172; Initial Catalog=LVG2026; Integrated Security=True";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}