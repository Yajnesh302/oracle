<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="TestLogin.aspx.cs" Inherits="FileShareBackend.TestLogin" %>

<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <title>Mock Portal Login</title>
    <link rel="stylesheet" href="bootstrap.min.css">
    <style>
        body { background-color: #f8f9fa; display: flex; justify-content: center; align-items: center; height: 100vh; margin: 0; }
        .login-card { width: 100%; max-width: 400px; padding: 2rem; border-radius: 10px; background: white; box-shadow: 0 4px 6px rgba(0,0,0,0.1); }
    </style>
</head>
<body>
    <div class="login-card text-center">
        <h3 class="mb-4 text-primary">COMPANY PORTAL (TESTING)</h3>
        <p class="text-muted mb-4">Log in with your Active Directory credentials to access the File Share Application.</p>
        <form runat="server">
            <div class="mb-3">
                <asp:TextBox ID="userid" runat="server" CssClass="form-control" placeholder="AD Username"></asp:TextBox>
            </div>
            <div class="mb-3">
                <asp:TextBox ID="userpwd" runat="server" CssClass="form-control" TextMode="Password" placeholder="AD Password"></asp:TextBox>
            </div>
            <div class="mb-3">
                <asp:Label ID="lblError" runat="server" CssClass="text-danger fw-bold" Visible="false"></asp:Label>
            </div>
            <asp:Button ID="btnLogin" runat="server" Text="Login via Active Directory" CssClass="btn btn-primary w-100" OnClick="Login_Click" />
        </form>
    </div>
</body>
</html>
