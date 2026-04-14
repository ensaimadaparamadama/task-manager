using Microsoft.AspNetCore.Mvc;
using System.Data.SQLite;
using BCrypt.Net;
using TaskManager.Data;
using TaskManager.Models;
namespace TaskManager.Controllers
{
    public class AuthController : Controller
    {
        private readonly DatabaseHelper _db;
        public AuthController(DatabaseHelper db)
        {
            _db = db;
        }
        // GET /login
        [HttpGet("/login")]
        public IActionResult Login()
        {
            // If already logged in, redirect to homepage
            if (HttpContext.Session.GetInt32("UserId") != null)
                return Redirect("/");
            return View();
        }
        // POST /login
        [HttpPost("/login")]
        public IActionResult Login(string username, string password)
        {
            using var connection = _db.GetConnection();
            string sql = "SELECT id, password_hash FROM users WHERE username = @username";
            using var command = new SQLiteCommand(sql, connection);
            command.Parameters.AddWithValue("@username", username);
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }
            int userId = reader.GetInt32(0);
            string storedHash = reader.GetString(1);
            if (!BCrypt.Net.BCrypt.Verify(password, storedHash))
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }
            HttpContext.Session.SetInt32("UserId", userId);
            HttpContext.Session.SetString("Username", username);
            return Redirect("/");
        }
        // GET /register
        [HttpGet("/register")]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
                return Redirect("/");
            return View();
        }
        // POST /register
        [HttpPost("/register")]
        public IActionResult Register(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
            {
                ViewBag.Error = "Username must be at least 3 characters.";
                return View();
            }
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters.";
                return View();
            }
            using var connection = _db.GetConnection();
            // Check if username is taken
            string checkSql = "SELECT COUNT(*) FROM users WHERE username = @username";
            using var checkCmd = new SQLiteCommand(checkSql, connection);
            checkCmd.Parameters.AddWithValue("@username", username);
            long count = (long)checkCmd.ExecuteScalar();
            if (count > 0)
            {
                ViewBag.Error = "Username is already taken.";
                return View();
            }
            // Hash the password and insert user
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
            string insertSql = "INSERT INTO users (username, password_hash) VALUES (@username, @hash); SELECT last_insert_rowid();";
            using var insertCmd = new SQLiteCommand(insertSql, connection);
            insertCmd.Parameters.AddWithValue("@username", username);
            insertCmd.Parameters.AddWithValue("@hash", passwordHash);
            int newUserId = Convert.ToInt32(insertCmd.ExecuteScalar());
            HttpContext.Session.SetInt32("UserId", newUserId);
            HttpContext.Session.SetString("Username", username);
            return Redirect("/");
        }
        // POST /logout
        [HttpPost("/logout")]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return Redirect("/login");
        }
    }
}