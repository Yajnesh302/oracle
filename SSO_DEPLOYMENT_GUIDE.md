# Production Deployment Guide: SSO Integration

This guide outlines exactly what you must delete, change, and configure when moving the File Share application from your local testing PC to your company's live production server.

## 1. Files to Delete
You no longer need the local testing login simulation. Before deploying to production, completely delete these two files:
- `TestLogin.aspx`
- `TestLogin.aspx.cs`

## 2. Code Changes Required

### A. Update `Default.aspx.cs` (Unauthorized Users)
If a user tries to access your app directly via a bookmark but hasn't logged in yet, they need to be sent to the login screen.
1. Open `Default.aspx.cs`.
2. Go to **Line 25**.
3. Change:
   `Response.Redirect("TestLogin.aspx");`
   **To:**
   `Response.Redirect("http://your-company-domain.com/Login.aspx");` *(This should be the actual login page where they type their AD password)*

### B. Update `app.js` (Logout Behavior)
When a user clicks "Logout" inside the File Share app, what do you want to happen?
1. Open `app.js` to **Line 48**.
2. Change `$window.location.replace('TestLogin.aspx');` to one of the following based on your preference:
   - **Option 1 (Return to Menu):** If you just want them to go back to the list of applications without fully logging out of the company portal, use the URL of that menu page (e.g., `http://.../Applications.aspx`).
   - **Option 2 (Full Logout):** If you want to completely log them out of the company system, use the URL of the portal's logout script (e.g., `http://.../Logout.aspx`).

### C. Update `Web.config` (Database)
The app needs to point to your production MySQL database.
1. Open `Web.config`.
2. Find the `<connectionStrings>` block.
3. Update `Server=127.0.0.1;Database=filesharedb;User=root;Password=;` with your production MySQL Server IP, username, and password.

---

## 3. IIS Configuration (CRITICAL)

For the Single Sign-On (SSO) to work, our `Default.aspx` bridge MUST be able to read the `Session["PCNO"]` memory created by the Main Portal. **ASP.NET only allows Session memory to be shared if the apps are configured correctly in IIS.**

You must host the File Share app using one of these two architectures:

### Option A: Nested Application (Recommended & Easiest)
Deploy the File Share application as a sub-folder *inside* the Main Portal's website in IIS.
1. Open **IIS Manager**.
2. Find the Main Portal's website.
3. Right-click the website and select **Add Application**.
4. Set the Alias to `FileShare` and point the Physical Path to this code folder.
5. Ensure it is using the **SAME Application Pool** as the Main Portal.
*Because they run in the same IIS Application space, they will natively share the same `Session["PCNO"]` memory.*

### Option B: Shared Out-of-Proc Session State
If the File Share app and the Main Portal are hosted on completely different IIS servers, they cannot share RAM.
Your IT Admin must configure a **SQL Server Session State** or a **State Server** in the `Web.config` of BOTH applications. 
They must also share the exact same `<machineKey>` in both `Web.config` files so they can decrypt the Session ID cookie.

---

## 4. Final Security Check
1. **Admins:** The only way someone becomes an Admin is if their exact PC Number exists in the `Users` MySQL table with the role `admin`. 
2. **Default Users:** If an authenticated AD user clicks the app but their PC Number is NOT in the database, the code automatically assigns them the `user` role (view-only mode). They do not need to be manually added to the database.
