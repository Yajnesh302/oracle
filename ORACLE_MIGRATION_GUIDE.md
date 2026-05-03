# Oracle Database Migration Guide

If your company's production environment requires an Oracle Database instead of MySQL, you must adapt both the C# code and the database schema. Follow this checklist to complete the migration successfully.

---

## 1. Install the Oracle Driver
You must remove the MySQL driver and replace it with Microsoft's official Oracle driver.
1. Open Visual Studio.
2. Go to **Tools -> NuGet Package Manager -> Manage NuGet Packages for Solution**.
3. **Uninstall:** `MySql.Data`
4. **Install:** `Oracle.ManagedDataAccess`

---

## 2. Update `Web.config` (Connection String)
Open `Web.config` and replace your MySQL connection string with an Oracle connection string.

**Old MySQL String:**
```xml
<add name="DefaultConnection" connectionString="Server=127.0.0.1;Database=filesharedb;User=root;Password=;" providerName="MySql.Data.MySqlClient" />
```

**New Oracle String:**
```xml
<add name="DefaultConnection" connectionString="Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.1.100)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=ORCL)));User Id=yourUsername;Password=yourPassword;" providerName="Oracle.ManagedDataAccess.Client" />
```
*(Replace `HOST`, `SERVICE_NAME`, `User Id`, and `Password` with your company's Oracle details).*

---

## 3. Update C# Code (`Default.aspx.cs`)
You must swap all MySQL objects for Oracle objects. In Oracle, SQL parameters are prefixed with `:` instead of `@`.

1. **At the top of the file:**
   Change: `using MySql.Data.MySqlClient;`
   To: `using Oracle.ManagedDataAccess.Client;`

2. **In the database block (around line 32):**
   Replace the MySQL code with this Oracle equivalent:
   ```csharp
   string connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
   using (var conn = new OracleConnection(connectionString))
   {
       conn.Open();
       // Note the colon ':' instead of '@' for the parameter
       var cmd = new OracleCommand("SELECT Role FROM Users WHERE PcNumber = :pcno", conn);
       cmd.Parameters.Add(new OracleParameter("pcno", pcno));

       using (var reader = cmd.ExecuteReader())
       {
           if (reader.Read())
           {
               UserRole = reader["Role"].ToString();
           }
       }
   }
   ```

---

## 4. Update Database Schema (`database_schema.sql`)
Oracle uses a different SQL dialect than MySQL. You will need to rebuild your tables.
- **Auto Increment:** Oracle does not use `AUTO_INCREMENT`. In modern Oracle (12c+), you use `GENERATED ALWAYS AS IDENTITY`.
- **Data Types:** Use `VARCHAR2` instead of `VARCHAR`. Use `DATE` or `TIMESTAMP` instead of `DATETIME`.
- **Syntax:** Oracle does not natively support `IF NOT EXISTS` for table creation.

**Example Oracle Table for `Users`:**
```sql
CREATE TABLE Users (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    PcNumber VARCHAR2(100) NOT NULL UNIQUE,
    Role VARCHAR2(20) NOT NULL
);

INSERT INTO Users (PcNumber, Role) VALUES ('12345', 'admin');
COMMIT;
```

> [!WARNING]
> Remember to also convert the `Folders` and `Files` tables to Oracle SQL format before your IT admin tries to run the setup script!
