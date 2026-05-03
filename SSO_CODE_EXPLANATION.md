# Understanding the SSO Bridge Architecture

This document explains the inner workings of `Default.aspx` and `Default.aspx.cs`. These files act as the "Bridge" connecting your company's Main Portal to our AngularJS File Share Application.

---

## 1. The Backend: `Default.aspx.cs`

This C# file is the brain of the SSO process. When a user clicks the link to your app from the Main Portal, this code runs *before* the browser even loads the page.

### A. Reading the Session Memory
```csharp
string pcno = Session["PCNO"] as string;

if (string.IsNullOrEmpty(pcno)) {
    Response.Redirect("TestLogin.aspx"); // (Change to production login URL)
    return;
}
```
*   **What it does:** It looks inside the ASP.NET Server's RAM for the exact memory slot named `PCNO` that your Main Portal created. 
*   **Why it's secure:** Because the PC Number is stored securely in RAM, users cannot fake or spoof it by modifying URLs or cookies. If the memory is empty (meaning they skipped the login portal), it safely kicks them out.

### B. The Database Authorization Check
```csharp
UserRole = "user"; // Default to normal user

using (var conn = new MySqlConnection(connectionString)) {
    var cmd = new MySqlCommand("SELECT Role FROM Users WHERE PcNumber = @pcno", conn);
    // ... code that executes query ...
}
```
*   **What it does:** By default, everyone is assigned the role `"user"` (view-only access). It then queries your MySQL `filesharedb` database. If the PC Number (`pcno`) is found in the `Users` table with the role `"admin"`, it elevates their privileges.
*   **Why it's smart:** You do NOT need to insert hundreds of regular users into your database. The database is strictly used as an "Admin Whitelist".

### C. The JWT Token Generation
```csharp
JwtToken = GenerateJSONWebToken(pcno, UserRole);
```
*   **What it does:** It takes the PC Number and the Role and digitally signs them using a cryptographic key into a JSON Web Token (JWT).
*   **Why we need it:** Our AngularJS frontend is a modern Single Page Application (SPA). SPAs do not use ASP.NET Sessions; they use tokens. This JWT token acts as the secure "VIP Pass" that AngularJS uses to talk to the `FilesController` API.

---

## 2. The Frontend: `Default.aspx`

Once the C# code finishes generating the JWT Token, it sends this HTML file to the user's browser. The user will only see this page for a split second (it displays a spinning loader).

### The JavaScript Injection
```html
<script>
    <% if (!string.IsNullOrEmpty(JwtToken)) { %>
        // 1. Save the Token to the browser
        localStorage.setItem('jwtToken', '<%= JwtToken %>');
        
        // 2. Redirect them instantly
        <% if (UserRole == "admin") { %>
            window.location.replace('admin.html');
        <% } else { %>
            window.location.replace('user.html');
        <% } %>
    <% } %>
</script>
```
*   **What it does:** This is where the magic happens. The `<% ... %>` tags allow C# to dynamically write JavaScript before sending the page to the user.
*   **How it works:** It physically writes the cryptographic JWT token directly into the JavaScript. The JavaScript then saves that token into the browser's `localStorage` (so the browser remembers who they are) and instantly redirects the browser to `admin.html` or `user.html`.

---

## 3. Other Important Architectural Concepts

### A. Why did we delete `index.html`?
In the old architecture, `index.html` was an AngularJS login form that manually asked for a username and password. Because your company's Main Portal already asks for credentials, asking again would frustrate users. We replaced `index.html` entirely with `Default.aspx` so the login process is 100% invisible.

### B. What is `TestLogin.aspx`?
Because your personal PC does not have the company's Main Portal installed, it is normally impossible to test the SSO flow locally. `TestLogin.aspx` is a "Mock Portal". It simulates the exact code your IT team uses to talk to Active Directory and injects the `Session["PCNO"]` memory so that `Default.aspx` has something to read during your local testing. **This must be deleted before moving to production.**

### C. The API Security (`FilesController.cs`)
Even though we changed how users log in, the security of your PDF files has not changed. When the AngularJS app tries to download a PDF, it attaches the JWT Token to the request. The C# `FilesController` cracks open that token, verifies the cryptographic signature, and checks if the role is `"admin"` or `"user"` before allowing the file to stream.
