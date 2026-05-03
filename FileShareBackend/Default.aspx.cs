using System;
using System.Configuration;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Oracle.ManagedDataAccess.Client;

namespace FileShareBackend
{
    public partial class Default : System.Web.UI.Page
    {
        public string JwtToken { get; set; }
        public string UserRole { get; set; }

        protected void Page_Load(object sender, EventArgs e)
        {
            // 1. Check if the Main Portal has set the PC Number in the Session
            string pcno = Session["PCNO"] as string;

            if (string.IsNullOrEmpty(pcno))
            {
                // If the user isn't logged into the main portal, redirect them to the portal login page.
                // For local testing, we redirect to our TestLogin page.
                Response.Redirect("TestLogin.aspx");
                return;
            }

            // 2. The user is logged in. Check if they are an admin in our database.
            UserRole = "user"; // Default to normal user

            string connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
            using (var conn = new OracleConnection(connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand("SELECT Role FROM Users WHERE PcNumber = :pcno", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("pcno", pcno));

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        UserRole = reader["Role"].ToString();
                    }
                }
            }

            // 3. Generate the JWT Token for the AngularJS application
            JwtToken = GenerateJSONWebToken(pcno, UserRole);
        }

        private string GenerateJSONWebToken(string username, string role)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ConfigurationManager.AppSettings["JwtKey"]));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[] {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                ConfigurationManager.AppSettings["JwtIssuer"],
                ConfigurationManager.AppSettings["JwtAudience"],
                claims,
                expires: DateTime.Now.AddMinutes(120),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
