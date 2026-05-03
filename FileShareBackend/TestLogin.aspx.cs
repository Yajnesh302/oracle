using System;
using System.Configuration;
using System.DirectoryServices;

namespace FileShareBackend
{
    public partial class TestLogin : System.Web.UI.Page
    {
        protected System.Web.UI.WebControls.TextBox userid;
        protected System.Web.UI.WebControls.TextBox userpwd;
        protected System.Web.UI.WebControls.Label lblError;
        protected System.Web.UI.WebControls.Button btnLogin;

        protected void Page_Load(object sender, EventArgs e)
        {
        }

        private string authenticate(string username, string password, out string errorMessage)
        {
            string pcno = null;
            errorMessage = null;
            string strCommu = ConfigurationManager.AppSettings["AdLdapPath"]; // "LDAP://192.168.1.101/dc=ad01,dc=yajnesh,dc=com"

            try
            {
                using (DirectoryEntry entry = new DirectoryEntry(strCommu, username, password))
                {
                    // Force authentication to happen
                    object nativeObject = entry.NativeObject;

                    using (DirectorySearcher search = new DirectorySearcher(entry))
                    {
                        // Clean up the username for search if they included domain (e.g. AD01\user -> user)
                        string searchUser = username.Contains("\\") ? username.Split('\\')[1] : username;
                        searchUser = searchUser.Contains("@") ? searchUser.Split('@')[0] : searchUser;

                        search.Filter = "(sAMAccountName=" + searchUser + ")";
                        search.PropertiesToLoad.Add("EmployeeID");

                        SearchResult result = search.FindOne();

                        if (result != null)
                        {
                            if (result.Properties.Contains("EmployeeID") && result.Properties["EmployeeID"].Count > 0)
                            {
                                pcno = result.Properties["EmployeeID"][0].ToString();
                            }
                            else
                            {
                                pcno = "USER_" + searchUser;
                            }
                        }
                        else
                        {
                            errorMessage = "User authenticated, but sAMAccountName not found in AD.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                pcno = null;
                errorMessage = ex.Message;
            }

            return pcno;
        }

        protected void Login_Click(object sender, EventArgs e)
        {
            string adError;
            string getPCNO = authenticate(userid.Text.Trim(), userpwd.Text.Trim(), out adError);

            if (string.IsNullOrEmpty(getPCNO))
            {
                lblError.Text = "Login Failed: " + (adError ?? "Unknown error");
                lblError.Visible = true;
            }
            else
            {
                // This perfectly mimics the Main Portal setting the session!
                Session["PCNO"] = getPCNO;
                Session.Timeout = 1440;

                // Redirect them to our application's real entry point
                Response.Redirect("Default.aspx");
            }
        }
    }
}
