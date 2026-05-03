using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Http;
using FileShareBackend.Models;
using Oracle.ManagedDataAccess.Client;

namespace FileShareBackend.Controllers
{
    [RoutePrefix("api/files")]
    public class FilesController : ApiController
    {
        private string _connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
        private string _uploadDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "Uploads");

        public FilesController()
        {
            if (!Directory.Exists(_uploadDirectory))
            {
                Directory.CreateDirectory(_uploadDirectory);
            }
        }

        [HttpGet]
        [Route("folders")]
        [Authorize(Roles = "admin,user")]
        public IHttpActionResult GetFolders()
        {
            var folders = new List<object>();
            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand("SELECT * FROM Folders", conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        folders.Add(new { id = reader["Id"], name = reader["Name"] });
                    }
                }
            }
            return Ok(folders);
        }

        [HttpPost]
        [Route("folders")]
        [Authorize(Roles = "admin")]
        public IHttpActionResult CreateFolder([FromBody] FolderRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("Folder name is required");

            long newId = 0;
            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var checkCmd = new OracleCommand("SELECT COUNT(*) FROM Folders WHERE Name = :name", conn);
                checkCmd.BindByName = true;
                checkCmd.Parameters.Add(new OracleParameter("name", request.Name));
                if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    return BadRequest("Folder already exists.");

                var cmd = new OracleCommand("INSERT INTO Folders (Name) VALUES (:name) RETURNING Id INTO :newId", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("name", request.Name));
                
                var outParam = new OracleParameter("newId", OracleDbType.Decimal);
                outParam.Direction = System.Data.ParameterDirection.Output;
                cmd.Parameters.Add(outParam);
                
                cmd.ExecuteNonQuery();
                newId = Convert.ToInt64(outParam.Value.ToString());
            }
            return Ok(new { message = "Folder created", id = newId });
        }

        [HttpPut]
        [Route("folders/{id}")]
        [Authorize(Roles = "admin")]
        public IHttpActionResult RenameFolder(int id, [FromBody] FolderRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("Folder name is required");

            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand("UPDATE Folders SET Name = :name WHERE Id = :id", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("name", request.Name));
                cmd.Parameters.Add(new OracleParameter("id", id));
                cmd.ExecuteNonQuery();
            }
            return Ok(new { message = "Folder renamed" });
        }

        [HttpDelete]
        [Route("folders/{id}")]
        [Authorize(Roles = "admin")]
        public IHttpActionResult DeleteFolder(int id)
        {
            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();

                // 1. Get all files in the folder to delete them physically
                var getFilesCmd = new OracleCommand("SELECT SavedName FROM Files WHERE FolderId = :id", conn);
                getFilesCmd.BindByName = true;
                getFilesCmd.Parameters.Add(new OracleParameter("id", id));
                
                var filesToDelete = new List<string>();
                using (var reader = getFilesCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        filesToDelete.Add(reader["SavedName"].ToString());
                    }
                }

                // 2. Delete physical files
                foreach (var savedName in filesToDelete)
                {
                    if (!string.IsNullOrEmpty(savedName))
                    {
                        string path = Path.Combine(_uploadDirectory, savedName);
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                        }
                    }
                }

                // 3. Delete folder from database (cascades to Files table if setup correctly, else manual)
                var delCmd = new OracleCommand("DELETE FROM Folders WHERE Id = :id", conn);
                delCmd.BindByName = true;
                delCmd.Parameters.Add(new OracleParameter("id", id));
                delCmd.ExecuteNonQuery();
            }
            return Ok(new { message = "Folder and its files deleted successfully" });
        }

        [HttpGet]
        [Route("folders/{folderId}/files")]
        [Authorize(Roles = "admin,user")]
        public IHttpActionResult GetFiles(int folderId)
        {
            var files = new List<object>();
            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand("SELECT * FROM Files WHERE FolderId = :folderId", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("folderId", folderId));
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        files.Add(new { 
                            id = reader["Id"], 
                            fileName = reader["FileName"], 
                            savedName = reader["SavedName"],
                            contentType = reader["ContentType"]
                        });
                    }
                }
            }
            return Ok(files);
        }

        [HttpPost]
        [Route("folders/{folderId}/upload")]
        [Authorize(Roles = "admin")]
        public async Task<IHttpActionResult> UploadFile(int folderId)
        {
            if (!Request.Content.IsMimeMultipartContent())
            {
                return StatusCode(HttpStatusCode.UnsupportedMediaType);
            }

            var provider = new MultipartMemoryStreamProvider();
            await Request.Content.ReadAsMultipartAsync(provider);

            var file = provider.Contents.FirstOrDefault();
            if (file == null)
            {
                return BadRequest("No file uploaded.");
            }

            var buffer = await file.ReadAsByteArrayAsync();
            if (buffer.Length < 5)
            {
                return BadRequest("File is too small to be a valid PDF.");
            }

            string magic = System.Text.Encoding.ASCII.GetString(buffer, 0, 5);
            if (!magic.StartsWith("%PDF"))
            {
                return BadRequest("Security rejection: Only valid PDF files are allowed. Spoofed extensions are not permitted.");
            }

            var originalName = file.Headers.ContentDisposition.FileName.Trim('\"');
            var extension = Path.GetExtension(originalName);
            var savedName = Guid.NewGuid().ToString() + extension;
            var filePath = Path.Combine(_uploadDirectory, savedName);
            var contentType = file.Headers.ContentType.MediaType;

            File.WriteAllBytes(filePath, buffer);

            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand(
                    "INSERT INTO Files (FolderId, FileName, SavedName, ContentType) VALUES (:folderId, :fileName, :savedName, :contentType)", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("folderId", folderId));
                cmd.Parameters.Add(new OracleParameter("fileName", originalName));
                cmd.Parameters.Add(new OracleParameter("savedName", savedName));
                cmd.Parameters.Add(new OracleParameter("contentType", contentType));
                cmd.ExecuteNonQuery();
            }

            return Ok(new { message = "File uploaded successfully" });
        }

        [HttpPut]
        [Route("files/{id}")]
        [Authorize(Roles = "admin")]
        public IHttpActionResult RenameFile(int id, [FromBody] FileRenameRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.FileName))
                return BadRequest("File name is required");

            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                var cmd = new OracleCommand("UPDATE Files SET FileName = :name WHERE Id = :id", conn);
                cmd.BindByName = true;
                cmd.Parameters.Add(new OracleParameter("name", request.FileName));
                cmd.Parameters.Add(new OracleParameter("id", id));
                cmd.ExecuteNonQuery();
            }
            return Ok(new { message = "File renamed" });
        }

        [HttpGet]
        [Route("download")]
        [Authorize(Roles = "admin,user")]
        public HttpResponseMessage DownloadFile([FromUri] string fileName)
        {
            var path = Path.Combine(_uploadDirectory, fileName);
            if (!File.Exists(path))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            var result = new HttpResponseMessage(HttpStatusCode.OK);
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
            result.Content = new StreamContent(stream);
            result.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
            return result;
        }

        [HttpDelete]
        [Route("files/{id}")]
        [Authorize(Roles = "admin")]
        public IHttpActionResult DeleteFile(int id)
        {
            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();
                string savedName = "";

                var getCmd = new OracleCommand("SELECT SavedName FROM Files WHERE Id = :id", conn);
                getCmd.BindByName = true;
                getCmd.Parameters.Add(new OracleParameter("id", id));
                using (var reader = getCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        savedName = reader["SavedName"].ToString();
                    }
                }

                if (!string.IsNullOrEmpty(savedName))
                {
                    string path = Path.Combine(_uploadDirectory, savedName);
                    if (File.Exists(path))
                        File.Delete(path);

                    var delCmd = new OracleCommand("DELETE FROM Files WHERE Id = :id", conn);
                    delCmd.BindByName = true;
                    delCmd.Parameters.Add(new OracleParameter("id", id));
                    delCmd.ExecuteNonQuery();
                }
            }
            return Ok(new { message = "File deleted successfully" });
        }

        [HttpGet]
        [Route("search")]
        [Authorize(Roles = "admin,user")]
        public IHttpActionResult Search([FromUri] string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return Ok(new { folders = new object[0], files = new object[0] });

            string query = "%" + q + "%";
            var result = new { folders = new List<object>(), files = new List<object>() };

            using (var conn = new OracleConnection(_connectionString))
            {
                conn.Open();

                var fCmd = new OracleCommand("SELECT Id, Name FROM Folders WHERE Name LIKE :q", conn);
                fCmd.BindByName = true;
                fCmd.Parameters.Add(new OracleParameter("q", query));
                using (var reader = fCmd.ExecuteReader())
                {
                    while (reader.Read()) result.folders.Add(new { id = reader["Id"], name = reader["Name"] });
                }

                var fileCmd = new OracleCommand(@"
                    SELECT f.Id, f.FileName, f.SavedName, f.FolderId, fol.Name AS FolderName 
                    FROM Files f 
                    JOIN Folders fol ON f.FolderId = fol.Id 
                    WHERE f.FileName LIKE :q", conn);
                fileCmd.BindByName = true;
                fileCmd.Parameters.Add(new OracleParameter("q", query));
                using (var reader = fileCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.files.Add(new {
                            id = reader["Id"],
                            fileName = reader["FileName"],
                            savedName = reader["SavedName"],
                            folderId = reader["FolderId"],
                            folderName = reader["FolderName"]
                        });
                    }
                }
            }
            return Ok(result);
        }
    }
}
