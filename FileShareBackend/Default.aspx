<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="FileShareBackend.Default" %>

<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <title>Authenticating...</title>
    <style>
        body { font-family: sans-serif; display: flex; justify-content: center; align-items: center; height: 100vh; background: #f4f6f9; }
        .loader { border: 4px solid #f3f3f3; border-top: 4px solid #0d6efd; border-radius: 50%; width: 40px; height: 40px; animation: spin 1s linear infinite; margin: 0 auto 20px auto; }
        @keyframes spin { 0% { transform: rotate(0deg); } 100% { transform: rotate(360deg); } }
        .text-center { text-align: center; color: #333; }
    </style>
</head>
<body>
    <div class="text-center">
        <div class="loader"></div>
        <h3>Securely authenticating you...</h3>
    </div>

    <script>
        <% if (!string.IsNullOrEmpty(JwtToken)) { %>
            // The C# backend has successfully retrieved the Session and generated a Token!
            localStorage.setItem('jwtToken', '<%= JwtToken %>');
            
            // DEBUG ALERT: Show the user what PC Number was retrieved from Active Directory
            alert("Success! Active Directory assigned you PC Number: <%= Session["PCNO"] %>\nYour Role is: <%= UserRole %>");
            
            // Redirect to appropriate page based on role
            <% if (UserRole == "admin") { %>
                window.location.replace('admin.html');
            <% } else { %>
                window.location.replace('user.html');
            <% } %>
        <% } %>
    </script>
</body>
</html>
