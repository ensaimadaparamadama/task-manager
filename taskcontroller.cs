using Microsoft.AspNetCore.Mvc;
using System.Data.SQLite;
using TaskManager.Data;
using TaskManager.Models;
namespace TaskManager.Controllers
{
    public class TasksController : Controller
    {
        private readonly DatabaseHelper _db;
        public TasksController(DatabaseHelper db)
        {
            _db = db;
        }
        // GET / — Homepage (task list)
        [HttpGet("/")]
        public IActionResult Index(string filter = "all")
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Redirect("/login");
            using var connection = _db.GetConnection();
            string sql = filter switch
            {
                "active"    => "SELECT id, title, completed, created_at FROM tasks WHERE user_id = @uid AND completed = 0 ORDER BY created_at DESC",
                "completed" => "SELECT id, title, completed, created_at FROM tasks WHERE user_id = @uid AND completed = 1 ORDER BY created_at DESC",
                _           => "SELECT id, title, completed, created_at FROM tasks WHERE user_id = @uid ORDER BY created_at DESC"
            };
            using var command = new SQLiteCommand(sql, connection);
            command.Parameters.AddWithValue("@uid", userId);
            var tasks = new List<TaskItem>();
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tasks.Add(new TaskItem
                {
                    Id        = reader.GetInt32(0),
                    Title     = reader.GetString(1),
                    Completed = reader.GetInt32(2) == 1,
                    CreatedAt = reader.GetDateTime(3)
                });
            }
            // Get summary counts
            string countSql = "SELECT COUNT(*), SUM(CASE WHEN completed = 0 THEN 1 ELSE 0 END), SUM(CASE WHEN completed = 1 THEN 1 ELSE 0 END) FROM tasks WHERE user_id = @uid";
            using var countCmd = new SQLiteCommand(countSql, connection);
            countCmd.Parameters.AddWithValue("@uid", userId);
            using var countReader = countCmd.ExecuteReader();
            countReader.Read();
            ViewBag.Total     = countReader.IsDBNull(0) ? 0 : countReader.GetInt32(0);
            ViewBag.Active    = countReader.IsDBNull(1) ? 0 : countReader.GetInt32(1);
            ViewBag.Completed = countReader.IsDBNull(2) ? 0 : countReader.GetInt32(2);
            ViewBag.Filter    = filter;
            ViewBag.Username  = HttpContext.Session.GetString("Username");
            return View(tasks);
        }
        // POST /tasks/add — Add a new task
        [HttpPost("/tasks/add")]
        public IActionResult Add(string title)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Redirect("/login");
            if (!string.IsNullOrWhiteSpace(title))
            {
                using var connection = _db.GetConnection();
                string sql = "INSERT INTO tasks (user_id, title) VALUES (@uid, @title)";
                using var command = new SQLiteCommand(sql, connection);
                command.Parameters.AddWithValue("@uid", userId);
                command.Parameters.AddWithValue("@title", title.Trim());
                command.ExecuteNonQuery();
            }
            return Redirect("/");
        }
        // POST /tasks/complete — Toggle task completed
        [HttpPost("/tasks/complete")]
        public IActionResult Complete(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Redirect("/login");
            using var connection = _db.GetConnection();
            string sql = "UPDATE tasks SET completed = 1 - completed WHERE id = @id AND user_id = @uid";
            using var command = new SQLiteCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@uid", userId);
            command.ExecuteNonQuery();
            return Redirect("/");
        }
        // POST /tasks/delete — Delete a task
        [HttpPost("/tasks/delete")]
        public IActionResult Delete(int id)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return Redirect("/login");
            using var connection = _db.GetConnection();
            string sql = "DELETE FROM tasks WHERE id = @id AND user_id = @uid";
            using var command = new SQLiteCommand(sql, connection);
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@uid", userId);
            command.ExecuteNonQuery();
            return Redirect("/");
        }
    }
}