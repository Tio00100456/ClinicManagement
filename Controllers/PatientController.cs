// ============================================================
// ClinicManagement
// PatientController.cs
//
// Mô tả   : Controller dành cho bệnh nhân trong hệ thống quản
//            lý phòng khám. Cung cấp các chức năng: xem lịch
//            hẹn sắp tới, tìm và đặt lịch bác sĩ, hủy lịch hẹn,
//            xem lịch sử khám bệnh và cập nhật hồ sơ cá nhân.
//            Chỉ người dùng có vai trò "Patient" mới được truy cập.
// Tác giả  : Nhóm 10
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
    /// Controller dành riêng cho bệnh nhân (Patient).
    /// Phân quyền: chỉ tài khoản có Role = "Patient" mới được truy cập.
    /// </summary>
    [Authorize(Roles = "Patient")]
    public class PatientController : Controller
    {
        // DbContext để thao tác với CSDL
        private readonly ApplicationDbContext _context;

        /// <summary>
        /// Khởi tạo controller với ApplicationDbContext qua DI.
        /// </summary>
        public PatientController(ApplicationDbContext context) { _context = context; }

        /// <summary>
        /// Lấy UserId của bệnh nhân đang đăng nhập từ claim xác thực.
        /// Được dùng nội bộ trong các action để xác định bệnh nhân hiện tại.
        /// </summary>
        /// <returns>UserId của bệnh nhân hiện tại</returns>
        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ==================== TRANG CHỦ BỆNH NHÂN ====================

        /// <summary>
        /// Trang chủ bệnh nhân: hiển thị danh sách lịch hẹn sắp tới
        /// và thống kê nhanh (tổng lịch, đã khám, đang chờ).
        /// </summary>
        public IActionResult Index()
        {
            var userId = GetUserId();

            // Lấy danh sách lịch hẹn đang chờ khám, sắp xếp gần nhất lên đầu
            var upcomingAppointments = _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
                .Where(a => a.PatientId == userId && a.Status == "Đã đặt")
                .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).ToList();

            var patient = _context.Users.Find(userId);
            ViewBag.Patient = patient;

            // Thống kê nhanh trên dashboard bệnh nhân
            ViewBag.TotalAppointments = _context.Appointments.Count(a => a.PatientId == userId);
            ViewBag.TotalDone         = _context.Appointments.Count(a => a.PatientId == userId && a.Status == "Đã khám");
            ViewBag.TotalWaiting      = _context.Appointments.Count(a => a.PatientId == userId && a.Status == "Đã đặt");

            return View(upcomingAppointments);
        }

        // ==================== TÌM BÁC SĨ ====================

        /// <summary>
        /// Hiển thị danh sách bác sĩ, hỗ trợ lọc theo chuyên khoa và tìm kiếm theo tên.
        /// </summary>
        /// <param name="specialtyId">ID chuyên khoa để lọc (tùy chọn)</param>
        /// <param name="search">Từ khóa tìm kiếm theo tên hoặc chuyên khoa (tùy chọn)</param>
        public IActionResult Doctors(int? specialtyId, string? search)
        {
            var query = _context.Doctors.Include(d => d.User).Include(d => d.Specialty).AsQueryable();

            // Lọc theo chuyên khoa nếu người dùng chọn
            if (specialtyId.HasValue)
                query = query.Where(d => d.SpecialtyId == specialtyId.Value);

            // Tìm kiếm theo tên bác sĩ hoặc tên chuyên khoa
            if (!string.IsNullOrEmpty(search))
                query = query.Where(d => d.User.FullName.Contains(search) || d.Specialty.SpecialtyName.Contains(search));

            ViewBag.Specialties      = _context.Specialties.ToList();
            ViewBag.SelectedSpecialty = specialtyId;
            ViewBag.Search           = search;
            return View(query.ToList());
        }

        // ==================== ĐẶT LỊCH HẸN ====================

        /// <summary>
        /// Hiển thị form đặt lịch hẹn (GET).
        /// Nếu được truyền doctorId, tự động chọn sẵn bác sĩ và chuyên khoa.
        /// </summary>
        /// <param name="doctorId">ID bác sĩ được chọn sẵn (tùy chọn)</param>
        public IActionResult BookAppointment(int? doctorId)
        {
            // Khởi tạo ViewModel với ngày đặt lịch mặc định là ngày mai
            var model = new BookAppointmentViewModel
            {
                Specialties     = _context.Specialties.ToList(),
                AppointmentDate = DateTime.Today.AddDays(1)
            };

            // Nếu có doctorId, tự động điền sẵn chuyên khoa và bác sĩ
            if (doctorId.HasValue)
            {
                var doctor = _context.Doctors.Include(d => d.User).Include(d => d.Specialty)
                    .FirstOrDefault(d => d.DoctorId == doctorId.Value);
                if (doctor != null)
                {
                    model.SpecialtyId = doctor.SpecialtyId;
                    model.DoctorId    = doctor.DoctorId;
                    model.Doctors     = new List<Doctor> { doctor };
                }
            }
            return View(model);
        }

        /// <summary>
        /// API: Trả về danh sách bác sĩ theo chuyên khoa để cập nhật dropdown.
        /// Được gọi bằng AJAX khi người dùng chọn chuyên khoa trong form đặt lịch.
        /// </summary>
        /// <param name="specialtyId">ID chuyên khoa</param>
        /// <returns>Mảng JSON: [{doctorId, fullName, degree, experience, examinationFee, photoUrl}]</returns>
        [HttpGet]
        public JsonResult GetDoctorsBySpecialty(int specialtyId)
        {
            var doctors = _context.Doctors.Include(d => d.User)
                .Where(d => d.SpecialtyId == specialtyId)
                .Select(d => new
                {
                    doctorId       = d.DoctorId,
                    fullName       = d.User.FullName,
                    degree         = d.Degree,
                    experience     = d.Experience,
                    examinationFee = d.ExaminationFee,
                    photoUrl       = d.PhotoUrl
                })
                .ToList();
            return Json(doctors);
        }

        /// <summary>
        /// API: Trả về danh sách khung giờ còn trống của bác sĩ trong một ngày.
        /// Được gọi bằng AJAX khi chọn bác sĩ và ngày để cập nhật dropdown giờ.
        /// </summary>
        /// <param name="doctorId">ID bác sĩ</param>
        /// <param name="date">Ngày cần kiểm tra</param>
        /// <returns>Mảng JSON các chuỗi giờ còn trống</returns>
        [HttpGet]
        public JsonResult GetAvailableTimeSlots(int doctorId, DateTime date)
        {
            var allSlots    = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
            var bookedSlots = _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate == date && a.Status != "Đã hủy")
                .Select(a => a.AppointmentTime).ToList();
            return Json(allSlots.Except(bookedSlots).ToList());
        }

        /// <summary>
        /// Xử lý đặt lịch hẹn mới (POST).
        /// Kiểm tra ngày hẹn hợp lệ và không xung đột với lịch đã đặt.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult BookAppointment(BookAppointmentViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId = GetUserId();

                // Kiểm tra ngày hẹn phải từ hôm nay trở đi
                if (model.AppointmentDate < DateTime.Today)
                {
                    ModelState.AddModelError("AppointmentDate", "Ngày hẹn phải từ hôm nay trở đi");
                    model.Specialties = _context.Specialties.ToList();
                    return View(model);
                }

                // Kiểm tra khung giờ chưa bị đặt bởi bệnh nhân khác
                var isDuplicate = _context.Appointments.Any(a =>
                    a.DoctorId == model.DoctorId &&
                    a.AppointmentDate == model.AppointmentDate &&
                    a.AppointmentTime == model.AppointmentTime &&
                    a.Status != "Đã hủy");

                if (isDuplicate)
                {
                    ModelState.AddModelError("", "Lịch hẹn này đã được đặt. Vui lòng chọn giờ khác.");
                    model.Specialties = _context.Specialties.ToList();
                    return View(model);
                }

                _context.Appointments.Add(new Appointment
                {
                    PatientId       = userId,
                    DoctorId        = model.DoctorId,
                    AppointmentDate = model.AppointmentDate,
                    AppointmentTime = model.AppointmentTime,
                    Reason          = model.Reason,
                    Status          = "Đã đặt"
                });
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Đặt lịch khám thành công!";
                return RedirectToAction("MyAppointments");
            }

            // Reload danh sách chuyên khoa nếu form không hợp lệ
            model.Specialties = _context.Specialties.ToList();
            return View(model);
        }

        // ==================== QUẢN LÝ LỊCH HẸN CÁ NHÂN ====================

        /// <summary>
        /// Hiển thị tất cả lịch hẹn của bệnh nhân hiện tại.
        /// Sắp xếp từ mới nhất đến cũ nhất.
        /// </summary>
        public IActionResult MyAppointments()
        {
            var userId = GetUserId();
            var appointments = _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
                .Where(a => a.PatientId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .ThenBy(a => a.AppointmentTime).ToList();
            return View(appointments);
        }

        /// <summary>
        /// Hủy một lịch hẹn của bệnh nhân (POST).
        /// Quy tắc: chỉ được hủy lịch hẹn có trạng thái "Đã đặt"
        /// và phải hủy trước ngày khám ít nhất 1 ngày.
        /// </summary>
        /// <param name="id">ID lịch hẹn cần hủy</param>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult CancelAppointment(int id)
        {
            var userId = GetUserId();
            var a = _context.Appointments.Find(id);

            // Xác minh lịch hẹn thuộc về bệnh nhân này và đang ở trạng thái chờ
            if (a != null && a.PatientId == userId && a.Status == "Đã đặt")
            {
                // Chỉ cho hủy nếu còn ít nhất 1 ngày trước ngày khám
                if ((a.AppointmentDate - DateTime.Today).Days >= 1)
                {
                    a.Status = "Đã hủy";
                    _context.SaveChanges();
                    TempData["SuccessMessage"] = "Hủy lịch hẹn thành công!";
                }
                else
                {
                    TempData["ErrorMessage"] = "Chỉ có thể hủy lịch trước 1 ngày!";
                }
            }
            return RedirectToAction("MyAppointments");
        }

        // ==================== LỊCH SỬ KHÁM BỆNH ====================

        /// <summary>
        /// Hiển thị lịch sử khám bệnh của bệnh nhân hiện tại.
        /// Bao gồm tất cả hồ sơ y tế, sắp xếp từ gần nhất.
        /// </summary>
        public IActionResult MedicalHistory()
        {
            var userId = GetUserId();
            var records = _context.MedicalRecords
                .Include(m => m.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
                .Include(m => m.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.Specialty)
                .Where(m => m.Appointment.PatientId == userId)
                .OrderByDescending(m => m.ExaminationDate).ToList();
            return View(records);
        }

        /// <summary>
        /// Hiển thị chi tiết một hồ sơ y tế cụ thể của bệnh nhân.
        /// Kiểm tra hồ sơ thuộc về bệnh nhân hiện tại để tránh xem trộm dữ liệu.
        /// </summary>
        /// <param name="id">ID hồ sơ y tế cần xem</param>
        public IActionResult MedicalRecordDetail(int id)
        {
            var userId = GetUserId();
            var record = _context.MedicalRecords
                .Include(m => m.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
                .Include(m => m.Appointment).ThenInclude(a => a.Doctor).ThenInclude(d => d.Specialty)
                // Lọc theo bệnh nhân để đảm bảo chỉ xem hồ sơ của chính mình
                .FirstOrDefault(m => m.RecordId == id && m.Appointment.PatientId == userId);

            if (record == null) return NotFound();
            return View(record);
        }

        // ==================== HỒ SƠ CÁ NHÂN ====================

        /// <summary>
        /// Hiển thị hồ sơ cá nhân của bệnh nhân đang đăng nhập (GET).
        /// Map dữ liệu từ User sang UpdateProfileViewModel để hiển thị form.
        /// </summary>
        public IActionResult Profile()
        {
            var userId  = GetUserId();
            var patient = _context.Users.Find(userId);
            if (patient == null) return NotFound();

            // Map từ entity sang ViewModel
            var model = new UpdateProfileViewModel
            {
                FullName         = patient.FullName,
                DateOfBirth      = patient.DateOfBirth,
                Gender           = patient.Gender,
                PhoneNumber      = patient.PhoneNumber,
                Email            = patient.Email,
                Address          = patient.Address,
                EmergencyContact = patient.EmergencyContact,
                MedicalHistory   = patient.MedicalHistory
            };
            return View(model);
        }

        /// <summary>
        /// Xử lý cập nhật hồ sơ cá nhân của bệnh nhân (POST).
        /// Cho phép thay đổi thông tin cá nhân và mật khẩu.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(UpdateProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userId  = GetUserId();
                var patient = await _context.Users.FindAsync(userId);
                if (patient == null) return NotFound();

                // Cập nhật các trường thông tin cá nhân
                patient.FullName         = model.FullName;
                patient.DateOfBirth      = model.DateOfBirth;
                patient.Gender           = model.Gender;
                patient.PhoneNumber      = model.PhoneNumber;
                patient.Email            = model.Email;
                patient.Address          = model.Address;
                patient.EmergencyContact = model.EmergencyContact;
                patient.MedicalHistory   = model.MedicalHistory;

                // Chỉ cập nhật mật khẩu khi bệnh nhân nhập giá trị mới
                if (!string.IsNullOrEmpty(model.NewPassword)) patient.Password = model.NewPassword;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";
                return RedirectToAction("Profile");
            }
            return View(model);
        }
    }
}
