// ============================================================
// ClinicManagement
// DoctorController.cs
//
// Mô tả   : Controller dành cho bác sĩ trong hệ thống quản lý
//            phòng khám. Cung cấp các chức năng: xem lịch hẹn
//            trong ngày, tiến hành khám bệnh, xem lịch sử bệnh
//            nhân, tạo bệnh nhân mới, đặt lịch hẹn và quản lý
//            hồ sơ cá nhân bác sĩ.
//            Chỉ người dùng có vai trò "Doctor" mới được truy cập.
// Tác giả  : Nhóm 10 - Thân Thành Đạt
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicManagement.Data;
using ClinicManagement.Models;
using ClinicManagement.Models.ViewModels;
using System.Security.Claims;

namespace ClinicManagement.Controllers
{
    /// <summary>
    /// Controller dành riêng cho bác sĩ.
    /// Phân quyền: chỉ tài khoản có Role = "Doctor" mới được truy cập.
    /// </summary>
    [Authorize(Roles = "Doctor")]
    public class DoctorController : Controller
    {
        // DbContext để thao tác CSDL
        private readonly ApplicationDbContext _context;

        // IWebHostEnvironment để lấy đường dẫn wwwroot khi lưu ảnh đại diện
        private readonly IWebHostEnvironment _env;

        /// <summary>
        /// Khởi tạo controller với DbContext và WebHostEnvironment qua DI.
        /// </summary>
        public DoctorController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ==================== HELPER METHODS ====================

        /// <summary>
        /// Lấy DoctorId của bác sĩ đang đăng nhập từ claim UserId.
        /// Được dùng nội bộ trong nhiều action để xác định bác sĩ hiện tại.
        /// </summary>
        /// <returns>DoctorId tương ứng, hoặc 0 nếu không tìm thấy</returns>
        private int GetDoctorId()
        {
            // Lấy UserId từ claim xác thực (được ghi vào cookie khi đăng nhập)
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return _context.Doctors.FirstOrDefault(d => d.UserId == userId)?.DoctorId ?? 0;
        }

        /// <summary>
        /// Lấy đối tượng Doctor đầy đủ của bác sĩ đang đăng nhập,
        /// bao gồm thông tin User và Specialty.
        /// </summary>
        /// <returns>Đối tượng Doctor hoặc null nếu không tìm thấy</returns>
        private Doctor? GetCurrentDoctor()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return _context.Doctors
                .Include(d => d.User)
                .Include(d => d.Specialty)
                .FirstOrDefault(d => d.UserId == userId);
        }

        // ==================== TRANG CHỦ BÁC SĨ ====================

        /// <summary>
        /// Trang chủ của bác sĩ: hiển thị danh sách bệnh nhân hôm nay
        /// kèm thống kê nhanh (đang chờ, đã khám, tháng này, tổng).
        /// </summary>
        public IActionResult Index()
        {
            var doctor = GetCurrentDoctor();
            if (doctor == null) return NotFound();

            // Lấy danh sách lịch hẹn hôm nay của bác sĩ, sắp xếp theo giờ
            var todayAppointments = _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctor.DoctorId && a.AppointmentDate == DateTime.Today)
                .OrderBy(a => a.AppointmentTime).ToList();

            ViewBag.Doctor = doctor;

            // Đếm lịch đang chờ khám (hỗ trợ cả tiếng Việt có dấu và không dấu)
            ViewBag.WaitingCount = todayAppointments.Count(a => a.Status == "Đã đặt" || a.Status == "Da dat");
            ViewBag.DoneCount    = todayAppointments.Count(a => a.Status == "Đã khám" || a.Status == "Da kham");

            // Thống kê tổng lịch hẹn trong tháng hiện tại
            ViewBag.TotalThisMonth = _context.Appointments.Count(a =>
                a.DoctorId == doctor.DoctorId &&
                a.AppointmentDate.Month == DateTime.Today.Month &&
                a.AppointmentDate.Year == DateTime.Today.Year);

            // Tổng tất cả lịch hẹn từ trước đến nay
            ViewBag.TotalAll = _context.Appointments.Count(a => a.DoctorId == doctor.DoctorId);

            return View(todayAppointments);
        }

        // ==================== LỊCH HẸN ====================

        /// <summary>
        /// Hiển thị tất cả lịch hẹn của bác sĩ hiện tại,
        /// có thể lọc theo trạng thái. Sắp xếp từ mới nhất.
        /// </summary>
        /// <param name="status">Trạng thái lọc: "Đã đặt" | "Đã khám" | "Đã hủy" | "" (tất cả)</param>
        public IActionResult MyAppointments(string status = "")
        {
            var doctorId = GetDoctorId();
            var query = _context.Appointments.Include(a => a.Patient)
                .Where(a => a.DoctorId == doctorId).AsQueryable();

            // Lọc theo trạng thái nếu được truyền
            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.Status == status);

            var appointments = query.OrderByDescending(a => a.AppointmentDate)
                                    .ThenByDescending(a => a.AppointmentTime).ToList();
            ViewBag.Status = status;
            return View(appointments);
        }

        // ==================== KHÁM BỆNH ====================

        /// <summary>
        /// Hiển thị form khám bệnh cho một lịch hẹn cụ thể (GET).
        /// Chỉ cho phép khám lịch hẹn có trạng thái "Đã đặt".
        /// </summary>
        /// <param name="id">ID lịch hẹn cần khám</param>
        public IActionResult Examine(int id)
        {
            var appointment = _context.Appointments.Include(a => a.Patient)
                .FirstOrDefault(a => a.AppointmentId == id);

            // Chỉ cho phép khám lịch hẹn đang ở trạng thái "Đã đặt"
            if (appointment == null || (appointment.Status != "Đã đặt" && appointment.Status != "Da dat"))
                return NotFound();

            var model = new ExaminationViewModel { AppointmentId = id, Appointment = appointment };
            return View(model);
        }

        /// <summary>
        /// Xử lý lưu kết quả khám bệnh (POST).
        /// Tạo hồ sơ y tế (MedicalRecord) và cập nhật trạng thái lịch thành "Đã khám".
        /// </summary>
        /// <param name="model">Dữ liệu kết quả khám: triệu chứng, chẩn đoán, lời dặn</param>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult Examine(ExaminationViewModel model)
        {
            // Bỏ qua validation của Appointment (navigation property, không submit từ form)
            ModelState.Remove("Appointment");

            if (ModelState.IsValid)
            {
                var appointment = _context.Appointments.Find(model.AppointmentId);
                if (appointment != null)
                {
                    // Tạo hồ sơ y tế mới liên kết với lịch hẹn này
                    _context.MedicalRecords.Add(new MedicalRecord
                    {
                        AppointmentId   = model.AppointmentId,
                        Symptoms        = model.Symptoms,      // Triệu chứng bệnh nhân mô tả
                        Diagnosis       = model.Diagnosis,     // Chẩn đoán của bác sĩ
                        Advice          = model.Advice,        // Lời dặn / đơn thuốc
                        ExaminationDate = DateTime.Today
                    });

                    // Cập nhật trạng thái lịch hẹn thành "Đã khám"
                    appointment.Status = "Đã khám";
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Lưu kết quả khám thành công!";
                    return RedirectToAction("Index");
                }
            }

            // Nếu validation thất bại, load lại thông tin lịch hẹn để hiển thị form
            model.Appointment = _context.Appointments.Include(a => a.Patient)
                .FirstOrDefault(a => a.AppointmentId == model.AppointmentId);
            return View(model);
        }

        /// <summary>
        /// Xem lịch sử khám bệnh của một bệnh nhân cụ thể.
        /// Hiển thị tất cả hồ sơ y tế, sắp xếp từ mới nhất.
        /// </summary>
        /// <param name="patientId">ID bệnh nhân cần xem lịch sử</param>
        public IActionResult PatientHistory(int patientId)
        {
            var records = _context.MedicalRecords
                .Include(m => m.Appointment).ThenInclude(a => a.Patient)
                .Where(m => m.Appointment.PatientId == patientId)
                .OrderByDescending(m => m.ExaminationDate).ToList();

            // Truyền thông tin bệnh nhân để hiển thị tiêu đề trang
            ViewBag.Patient = _context.Users.Find(patientId);
            return View(records);
        }

        // ==================== THÊM BỆNH NHÂN ====================

        /// <summary>
        /// Hiển thị form tạo bệnh nhân mới (GET).
        /// Sau khi tạo thành công, tự động chuyển sang đặt lịch hẹn cho bệnh nhân đó.
        /// </summary>
        [HttpGet]
        public IActionResult CreatePatient()
        {
            return View();
        }

        /// <summary>
        /// Xử lý tạo bệnh nhân mới từ phía bác sĩ (POST).
        /// Kiểm tra trùng username và email, sau đó chuyển sang màn hình đặt lịch.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePatient(CreatePatientViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng tên đăng nhập
                if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                { ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại"); return View(model); }

                // Kiểm tra trùng email
                if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                { ModelState.AddModelError("Email", "Email đã được sử dụng"); return View(model); }

                var user = new User
                {
                    Username        = model.Username,
                    Password        = model.Password,
                    FullName        = model.FullName,
                    DateOfBirth     = model.DateOfBirth,
                    Gender          = model.Gender,
                    PhoneNumber     = model.PhoneNumber,
                    Email           = model.Email,
                    Address         = model.Address,
                    EmergencyContact = model.EmergencyContact,
                    MedicalHistory  = model.MedicalHistory,
                    Role            = "Patient",
                    CreatedAt       = DateTime.Now
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Thêm bệnh nhân '{user.FullName}' thành công!";
                TempData["NewPatientId"]   = user.UserId;

                // Sau khi tạo bệnh nhân, chuyển thẳng sang màn hình đặt lịch hẹn
                return RedirectToAction(nameof(BookAppointment), new { patientId = user.UserId });
            }
            return View(model);
        }

        // ==================== ĐẶT LỊCH HẸN ====================

        /// <summary>
        /// Hiển thị form đặt lịch hẹn cho bác sĩ (GET).
        /// Tự động điền sẵn bệnh nhân nếu vừa được tạo mới (từ CreatePatient).
        /// </summary>
        /// <param name="patientId">ID bệnh nhân được chọn sẵn (tùy chọn)</param>
        [HttpGet]
        public IActionResult BookAppointment(int? patientId)
        {
            var doctorId = GetDoctorId();
            var doctor   = GetCurrentDoctor();

            // Danh sách bệnh nhân để dropdown chọn
            ViewBag.Patients         = _context.Users.Where(u => u.Role == "Patient").OrderBy(u => u.FullName).ToList();
            ViewBag.DoctorId         = doctorId;
            ViewBag.DoctorName       = doctor?.User?.FullName;
            ViewBag.TimeSlots        = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
            ViewBag.SelectedPatientId = patientId;  // Bệnh nhân được chọn sẵn (nếu vừa tạo mới)

            // Danh sách lịch hẹn hôm nay của bác sĩ để tham khảo khi đặt
            ViewBag.TodayAppointments = _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate == DateTime.Today)
                .OrderBy(a => a.AppointmentTime).ToList();

            return View();
        }

        /// <summary>
        /// Xử lý đặt lịch hẹn mới (POST).
        /// Kiểm tra ngày hẹn không phải quá khứ và không xung đột với lịch hiện có.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult BookAppointment(int patientId, DateTime appointmentDate, string appointmentTime, string reason)
        {
            var doctorId = GetDoctorId();

            // Kiểm tra các trường bắt buộc
            if (patientId == 0 || appointmentDate == default || string.IsNullOrEmpty(appointmentTime) || string.IsNullOrEmpty(reason))
            { TempData["ErrorMessage"] = "Vui lòng điền đầy đủ thông tin!"; return RedirectToAction(nameof(BookAppointment)); }

            // Không cho phép đặt lịch trong quá khứ
            if (appointmentDate.Date < DateTime.Today)
            { TempData["ErrorMessage"] = "Ngày hẹn không được là ngày trong quá khứ!"; return RedirectToAction(nameof(BookAppointment)); }

            // Kiểm tra xung đột lịch hẹn (khung giờ đã bị đặt bởi bệnh nhân khác)
            var conflict = _context.Appointments.Any(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate == appointmentDate.Date &&
                a.AppointmentTime == appointmentTime &&
                a.Status != "Đã hủy");

            if (conflict)
            { TempData["ErrorMessage"] = "Khung giờ này đã có lịch! Vui lòng chọn giờ khác."; return RedirectToAction(nameof(BookAppointment)); }

            _context.Appointments.Add(new Appointment
            {
                PatientId       = patientId,
                DoctorId        = doctorId,
                AppointmentDate = appointmentDate.Date,
                AppointmentTime = appointmentTime,
                Reason          = reason,
                Status          = "Đã đặt"
            });
            _context.SaveChanges();
            TempData["SuccessMessage"] = "Đặt lịch hẹn thành công!";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// API: Trả về danh sách khung giờ còn trống của bác sĩ hiện tại trong một ngày.
        /// Được gọi bằng AJAX khi người dùng chọn ngày để cập nhật dropdown giờ.
        /// </summary>
        /// <param name="date">Ngày cần kiểm tra khung giờ trống</param>
        /// <returns>Mảng JSON các chuỗi giờ còn trống</returns>
        [HttpGet]
        public JsonResult GetAvailableTimeSlots(DateTime date)
        {
            var doctorId = GetDoctorId();
            var allSlots = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };

            // Lấy danh sách giờ đã bị đặt trong ngày đó
            var booked = _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate == date.Date && a.Status != "Đã hủy")
                .Select(a => a.AppointmentTime).ToList();

            return Json(allSlots.Except(booked).ToList());
        }

        // ==================== HỒ SƠ CÁ NHÂN ====================

        /// <summary>
        /// Hiển thị hồ sơ cá nhân của bác sĩ đang đăng nhập.
        /// </summary>
        public IActionResult Profile()
        {
            var doctor = GetCurrentDoctor();
            if (doctor == null) return NotFound();
            return View(doctor);
        }

        /// <summary>
        /// Xử lý cập nhật hồ sơ cá nhân bác sĩ (POST).
        /// Cho phép thay đổi thông tin cá nhân, tiểu sử, mật khẩu và ảnh đại diện.
        /// </summary>
        /// <param name="fullName">Họ tên đầy đủ</param>
        /// <param name="dateOfBirth">Ngày sinh</param>
        /// <param name="gender">Giới tính</param>
        /// <param name="phoneNumber">Số điện thoại</param>
        /// <param name="email">Địa chỉ email</param>
        /// <param name="bio">Tiểu sử / giới thiệu bản thân (tùy chọn)</param>
        /// <param name="newPassword">Mật khẩu mới (để trống nếu không muốn đổi)</param>
        /// <param name="photo">File ảnh đại diện mới (tùy chọn)</param>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(string fullName, DateTime dateOfBirth, string gender, string phoneNumber, string email, string? bio, string? newPassword, IFormFile? photo)
        {
            var doctor = GetCurrentDoctor();
            if (doctor == null) return NotFound();

            // Cập nhật thông tin cá nhân trong bảng User
            doctor.User.FullName    = fullName;
            doctor.User.DateOfBirth = dateOfBirth;
            doctor.User.Gender      = gender;
            doctor.User.PhoneNumber = phoneNumber;
            doctor.User.Email       = email;
            doctor.Bio              = bio;

            // Chỉ cập nhật password khi bác sĩ nhập giá trị mới
            if (!string.IsNullOrEmpty(newPassword)) doctor.User.Password = newPassword;

            // Xử lý cập nhật ảnh đại diện nếu có file mới được upload
            if (photo != null && photo.Length > 0)
            {
                var fileName = $"doctor_{doctor.UserId}_{Guid.NewGuid():N}{Path.GetExtension(photo.FileName)}";
                var savePath = Path.Combine(_env.WebRootPath, "img", "doctors", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using var stream = new FileStream(savePath, FileMode.Create);
                await photo.CopyToAsync(stream);
                doctor.PhotoUrl = $"/img/doctors/{fileName}";
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";
            return RedirectToAction("Profile");
        }
    }
}
