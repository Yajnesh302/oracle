-- Oracle SQL Database Schema Setup
-- Note: Oracle does not use 'USE database' commands. 
-- You should run this script while connected to the correct schema/user.

-- Drop tables if they already exist to allow clean re-runs
-- Ignore errors if the tables do not exist yet.
BEGIN
   EXECUTE IMMEDIATE 'DROP TABLE Files CASCADE CONSTRAINTS';
EXCEPTION
   WHEN OTHERS THEN
      IF SQLCODE != -942 THEN
         RAISE;
      END IF;
END;
/

BEGIN
   EXECUTE IMMEDIATE 'DROP TABLE Folders CASCADE CONSTRAINTS';
EXCEPTION
   WHEN OTHERS THEN
      IF SQLCODE != -942 THEN
         RAISE;
      END IF;
END;
/

BEGIN
   EXECUTE IMMEDIATE 'DROP TABLE Users CASCADE CONSTRAINTS';
EXCEPTION
   WHEN OTHERS THEN
      IF SQLCODE != -942 THEN
         RAISE;
      END IF;
END;
/

-- Create Users table (Admins)
-- The admin user is defined by their Active Directory PC Number
CREATE TABLE Users (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    PcNumber VARCHAR2(100) NOT NULL UNIQUE,
    Role VARCHAR2(20) NOT NULL -- 'admin' or 'user'
);

-- Insert default admin user (change '12345' to your actual Admin PC Number from AD)
INSERT INTO Users (PcNumber, Role) VALUES ('12345', 'admin');
INSERT INTO Users (PcNumber, Role) VALUES ('1237', 'user');

-- Create Folders table
CREATE TABLE Folders (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Name VARCHAR2(100) NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Create Files table
CREATE TABLE Files (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    FolderId NUMBER NOT NULL,
    FileName VARCHAR2(255) NOT NULL,
    SavedName VARCHAR2(255) NOT NULL, -- To avoid conflicts on disk
    ContentType VARCHAR2(100),
    UploadedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_folder FOREIGN KEY (FolderId) REFERENCES Folders(Id) ON DELETE CASCADE
);

COMMIT;
