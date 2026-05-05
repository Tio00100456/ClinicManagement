// ============================================================
// ClinicManagement
// AccountController.cs
//
// Mô tả   : Controller xử lý xác thực người dùng trong hệ thống
//            quản lý phòng khám. Bao gồm đăng nhập, đăng ký,
//            đăng xuất và điều hướng theo vai trò (Admin/Doctor/Patient).
// Tác giả  : Nhóm 10 - Nguyễn Thành Đạt
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using ClinicManagement.Data;
using ClinicManagement.Models;
using ClinicManagement.Models.ViewModels;

namespace ClinicManagement.Controllers
{
    /// <summary>
    /// Controller quản lý xác thực người dùng.
    /// Hỗ trợ đăng nhập bằng cookie, đăng ký tài khoản bệnh nhân,
    /// và đăng xuất khỏi hệ thống.
    /// </summary>
    public class AccountController : Controller
    {
        // Dependency: DbContext để truy vấn thông tin người dùng từ CSDL
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Khởi tạo controller với ApplicationDbContext được inject qua DI.
        /// </summary>
        /// <param name="context">Đối tượng DbContext kết nối CSDL</param>
        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ==================== ĐĂNG NHẬP ====================

        /// <summary>
        /// Hiển thị trang đăng nhập (GET).
        /// </summary>
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        /// <summary>
        /// Xử lý đăng nhập (POST).
        /// Kiểm tra thông tin đăng nhập, tạo cookie xác thực,
        /// rồi điều hướng người dùng đến trang tương ứng với vai trò.
        /// </summary>
        /// <param name="model">Dữ liệu form đăng nhập (username, password, rememberMe)</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            // Kiểm tra dữ liệu đầu vào hợp lệ
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Tìm người dùng theo username và password trong CSDL
            var user = _context.Users.FirstOrDefault(u => u.Username == model.Username && u.Password == model.Password);

            if (user == null)
            {
                // Thông báo lỗi nếu không tìm thấy tài khoản
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View(model);
            }

            // Tạo danh sách claims lưu thông tin người dùng vào cookie
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Role, user.Role),        // Dùng để phân quyền theo [Authorize(Roles="...")]
                new Claim("FullName", user.FullName)           // Claim tùy chỉnh để hiển thị tên người dùng
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            // Cấu hình thời hạn cookie: lưu lâu nếu người dùng chọn "Ghi nhớ"
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe
            };

            // Đăng nhập và ghi cookie xác thực vào trình duyệt
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            // Điều hướng đến trang chủ tương ứng với vai trò của người dùng
            return user.Role switch
            {
                "Admin"   => RedirectToAction("Dashboard", "Admin"),
                "Doctor"  => RedirectToAction("Index", "Doctor"),
                "Patient" => RedirectToAction("Index", "Patient"),
                _         => RedirectToAction("Index", "Home")   // Vai trò không xác định
            };
        }

        // ==================== ĐĂNG KÝ ====================

        /// <summary>
        /// Hiển thị trang đăng ký tài khoản (GET).
        /// </summary>
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        /// <summary>
        /// Xử lý đăng ký tài khoản mới (POST).
        /// Kiểm tra tên đăng nhập trùng, tạo tài khoản với vai trò "Patient".
        /// </summary>
        /// <param name="model">Dữ liệu form đăng ký</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra tên đăng nhập đã tồn tại trong hệ thống chưa
            if (_context.Users.Any(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại");
                return View(model);
            }

            // Tạo đối tượng User mới với vai trò mặc định là "Patient"
            var user = new User
            {
                Username    = model.Username,
                Password    = model.Password, // TODO: Cần mã hóa password trước khi lưu (production)
                FullName    = model.FullName,
                DateOfBirth = model.DateOfBirth,
                Gender      = model.Gender,
                PhoneNumber = model.PhoneNumber,
                Email       = model.Email,
                Role        = "Patient"        // Tất cả tài khoản tự đăng ký đều là bệnh nhân
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        // ==================== ĐĂNG XUẤT ====================

        /// <summary>
        /// Xử lý đăng xuất: xóa cookie xác thực và chuyển về trang chủ.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            // Xóa cookie xác thực khỏi trình duyệt
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Hiển thị trang thông báo khi người dùng bị từ chối truy cập.
        /// </summary>
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
