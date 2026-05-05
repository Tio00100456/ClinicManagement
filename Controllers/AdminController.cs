// ============================================================
// ClinicManagement
// AdminController.cs
//
// Mô tả   : Controller quản trị hệ thống phòng khám.
//            Cung cấp các chức năng: quản lý bác sĩ, bệnh nhân,
//            chuyên khoa, lịch hẹn và xem thống kê tổng quan.
//            Chỉ người dùng có vai trò "Admin" mới được truy cập.
// Tác giả  : Nhóm 10 - Hoàng Hải
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClinicManagement.Data;
using ClinicManagement.Models;
using ClinicManagement.Models.ViewModels;

namespace ClinicManagement.Controllers
{
    /// <summary>
    /// Controller dành riêng cho quản trị viên (Admin).
    /// Phân quyền: chỉ tài khoản có Role = "Admin" mới được vào.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        // DbContext để thao tác với CSDL
        private readonly ApplicationDbContext _context;

        // IWebHostEnvironment để lấy đường dẫn thư mục gốc (wwwroot) khi lưu ảnh
        private readonly IWebHostEnvironment _env;

        /// <summary>
        /// Khởi tạo controller với DbContext và WebHostEnvironment qua DI.
        /// </summary>
        public AdminController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ==================== DASHBOARD ====================

        /// <summary>
        /// Hiển thị trang tổng quan (Dashboard) với các số liệu thống kê nhanh:
        /// tổng số bác sĩ, bệnh nhân, lịch hẹn hôm nay, lịch chờ và đã khám.
        /// </summary>
        public IActionResult Dashboard()
        {
            // Thống kê tổng số lượng các đối tượng chính
            ViewBag.TotalDoctors      = _context.Doctors.Count();
            ViewBag.TotalPatients     = _context.Users.Count(u => u.Role == "Patient");
            ViewBag.TotalAppointments = _context.Appointments.Count();

            // Thống kê lịch hẹn theo ngày hôm nay
            ViewBag.TodayAppointments   = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today);
            ViewBag.PendingAppointments = _context.Appointments.Count(a => a.Status == "Đã đặt");
            ViewBag.CompletedAppointments = _context.Appointments.Count(a => a.Status == "Đã khám");

            // Thống kê chi tiết trong ngày: đang chờ và đã hoàn thành
            ViewBag.TodayWaiting = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today && a.Status == "Đã đặt");
            ViewBag.TodayDone    = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today && a.Status == "Đã khám");

            return View();
        }

        // ==================== BÁC SĨ ====================

        /// <summary>
        /// Hiển thị danh sách bác sĩ, có hỗ trợ tìm kiếm theo tên hoặc chuyên khoa.
        /// </summary>
        /// <param name="search">Từ khóa tìm kiếm (tên bác sĩ hoặc tên chuyên khoa)</param>
        public IActionResult Doctors(string search = "")
        {
            // Lấy danh sách bác sĩ kèm thông tin người dùng và chuyên khoa
            var query = _context.Doctors.Include(d => d.User).Include(d => d.Specialty).AsQueryable();

            // Lọc theo từ khóa nếu có
            if (!string.IsNullOrEmpty(search))
                query = query.Where(d => d.User.FullName.Contains(search) || d.Specialty.SpecialtyName.Contains(search));

            ViewBag.Search = search;
            return View(query.ToList());
        }

        /// <summary>
        /// Hiển thị form tạo bác sĩ mới (GET).
        /// Truyền danh sách chuyên khoa vào ViewBag để hiển thị dropdown.
        /// </summary>
        public IActionResult CreateDoctor()
        {
            ViewBag.Specialties = _context.Specialties.ToList();
            return View();
        }

        /// <summary>
        /// Xử lý tạo bác sĩ mới (POST).
        /// Tạo tài khoản User trước, sau đó tạo bản ghi Doctor liên kết.
        /// Nếu có ảnh đại diện, lưu file vào thư mục wwwroot/img/doctors.
        /// </summary>
        /// <param name="user">Thông tin tài khoản người dùng</param>
        /// <param name="specialtyId">ID chuyên khoa của bác sĩ</param>
        /// <param name="degree">Học vị (BS, ThS, TS, PGS, GS)</param>
        /// <param name="experience">Số năm kinh nghiệm</param>
        /// <param name="examinationFee">Phí khám bệnh</param>
        /// <param name="bio">Tiểu sử/mô tả ngắn (tùy chọn)</param>
        /// <param name="photo">File ảnh đại diện (tùy chọn)</param>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDoctor(User user, int specialtyId, string degree, int experience, decimal examinationFee, string? bio, IFormFile? photo)
        {
            // Gán vai trò và thời gian tạo cho tài khoản bác sĩ
            user.Role = "Doctor";
            user.CreatedAt = DateTime.Now;
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Tạo bản ghi Doctor liên kết với User vừa tạo
            var doctor = new Doctor
            {
                UserId         = user.UserId,
                SpecialtyId    = specialtyId,
                Degree         = degree,
                Experience     = experience,
                ExaminationFee = examinationFee,
                Bio            = bio
            };

            // Xử lý upload ảnh đại diện nếu người dùng có chọn file
            if (photo != null && photo.Length > 0)
            {
                // Tạo tên file duy nhất: doctor_{userId}_{guid}.{ext}
                var fileName = $"doctor_{user.UserId}_{Guid.NewGuid():N}{Path.GetExtension(photo.FileName)}";
                var savePath = Path.Combine(_env.WebRootPath, "img", "doctors", fileName);

                // Tạo thư mục nếu chưa tồn tại
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);

                // Ghi file ảnh lên server
                using var stream = new FileStream(savePath, FileMode.Create);
                await photo.CopyToAsync(stream);

                // Lưu đường dẫn tương đối vào CSDL để dùng trong thẻ <img>
                doctor.PhotoUrl = $"/img/doctors/{fileName}";
            }

            _context.Doctors.Add(doctor);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Thêm bác sĩ thành công!";
            return RedirectToAction("Doctors");
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin bác sĩ (GET).
        /// </summary>
        /// <param name="id">ID bác sĩ cần chỉnh sửa</param>
        public IActionResult EditDoctor(int id)
        {
            // Lấy thông tin bác sĩ kèm User và Specialty để hiển thị form
            var doctor = _context.Doctors.Include(d => d.User).Include(d => d.Specialty).FirstOrDefault(d => d.DoctorId == id);
            if (doctor == null) return NotFound();
            ViewBag.Specialties = _context.Specialties.ToList();
            return View(doctor);
        }

        /// <summary>
        /// Xử lý cập nhật thông tin bác sĩ (POST).
        /// Cho phép cập nhật cả thông tin cá nhân (User) và thông tin chuyên môn (Doctor).
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDoctor(Doctor doctor, IFormFile? photo)
        {
            // Tải bản ghi hiện tại từ CSDL (bao gồm User để cập nhật thông tin cá nhân)
            var existing = _context.Doctors.Include(d => d.User).FirstOrDefault(d => d.DoctorId == doctor.DoctorId);
            if (existing == null) return NotFound();

            // Cập nhật thông tin chuyên môn bác sĩ
            existing.SpecialtyId    = doctor.SpecialtyId;
            existing.Degree         = doctor.Degree;
            existing.Experience     = doctor.Experience;
            existing.ExaminationFee = doctor.ExaminationFee;
            existing.Bio            = doctor.Bio;

            // Cập nhật thông tin cá nhân từ bảng User liên kết
            existing.User.FullName    = doctor.User.FullName;
            existing.User.DateOfBirth = doctor.User.DateOfBirth;
            existing.User.Gender      = doctor.User.Gender;
            existing.User.PhoneNumber = doctor.User.PhoneNumber;
            existing.User.Email       = doctor.User.Email;

            // Xử lý cập nhật ảnh đại diện nếu có file mới
            if (photo != null && photo.Length > 0)
            {
                var fileName = $"doctor_{existing.UserId}_{Guid.NewGuid():N}{Path.GetExtension(photo.FileName)}";
                var savePath = Path.Combine(_env.WebRootPath, "img", "doctors", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                using var stream = new FileStream(savePath, FileMode.Create);
                await photo.CopyToAsync(stream);
                existing.PhotoUrl = $"/img/doctors/{fileName}";
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cập nhật thông tin bác sĩ thành công!";
            return RedirectToAction("Doctors");
        }

        /// <summary>
        /// Xóa bác sĩ và tài khoản người dùng liên kết khỏi hệ thống (POST).
        /// </summary>
        /// <param name="id">ID bác sĩ cần xóa</param>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult DeleteDoctor(int id)
        {
            var doctor = _context.Doctors.Find(id);
            if (doctor != null)
            {
                // Xóa cả tài khoản User liên kết với bác sĩ
                var user = _context.Users.Find(doctor.UserId);
                _context.Doctors.Remove(doctor);
                if (user != null) _context.Users.Remove(user);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Xóa bác sĩ thành công!";
            }
            return RedirectToAction("Doctors");
        }

        // ==================== CHUYÊN KHOA ====================

        /// <summary>Hiển thị danh sách tất cả chuyên khoa.</summary>
        public IActionResult Specialties() => View(_context.Specialties.ToList());

        /// <summary>Hiển thị form tạo chuyên khoa mới (GET).</summary>
        public IActionResult CreateSpecialty() => View();

        /// <summary>
        /// Xử lý tạo chuyên khoa mới (POST).
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult CreateSpecialty(Specialty specialty)
        {
            if (ModelState.IsValid)
            {
                _context.Specialties.Add(specialty);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Thêm chuyên khoa thành công!";
                return RedirectToAction("Specialties");
            }
            return View(specialty);
        }

        /// <summary>
        /// Xóa chuyên khoa khỏi hệ thống (POST).
        /// </summary>
        /// <param name="id">ID chuyên khoa cần xóa</param>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult DeleteSpecialty(int id)
        {
            var s = _context.Specialties.Find(id);
            if (s != null)
            {
                _context.Specialties.Remove(s);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Xóa chuyên khoa thành công!";
            }
            return RedirectToAction("Specialties");
        }

        // ==================== BỆNH NHÂN ====================

        /// <summary>
        /// Hiển thị danh sách bệnh nhân, hỗ trợ tìm kiếm theo tên, SĐT, email, username.
        /// Kết quả sắp xếp theo ngày tạo mới nhất.
        /// </summary>
        /// <param name="search">Từ khóa tìm kiếm</param>
        public async Task<IActionResult> Patients(string search = "")
        {
            var query = _context.Users.Where(u => u.Role == "Patient");

            // Lọc theo nhiều trường: tên, SĐT, email, username
            if (!string.IsNullOrEmpty(search))
                query = query.Where(p =>
                    p.FullName.Contains(search) ||
                    p.PhoneNumber.Contains(search) ||
                    p.Email.Contains(search) ||
                    p.Username.Contains(search));

            // Sắp xếp mới nhất lên đầu, xử lý null cho CreatedAt
            var patients = await query.OrderByDescending(u => u.CreatedAt ?? DateTime.MinValue).ToListAsync();
            ViewBag.Search = search;
            ViewBag.TotalPatients = patients.Count;
            return View(patients);
        }

        /// <summary>Hiển thị form tạo bệnh nhân mới (GET).</summary>
        [HttpGet] public IActionResult CreatePatient() => View();

        /// <summary>
        /// Xử lý tạo bệnh nhân mới (POST).
        /// Kiểm tra trùng username và email trước khi lưu.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePatient(CreatePatientViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng username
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
                return RedirectToAction(nameof(Patients));
            }
            return View(model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin bệnh nhân (GET).
        /// </summary>
        /// <param name="id">ID bệnh nhân cần chỉnh sửa</param>
        [HttpGet]
        public async Task<IActionResult> EditPatient(int id)
        {
            // Chỉ lấy người dùng có vai trò "Patient" để tránh chỉnh sửa nhầm Admin/Doctor
            var patient = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Patient");
            if (patient == null) return NotFound();

            // Map từ User entity sang ViewModel để hiển thị form
            var model = new CreatePatientViewModel
            {
                Username        = patient.Username,
                Password        = patient.Password,
                FullName        = patient.FullName,
                DateOfBirth     = patient.DateOfBirth,
                Gender          = patient.Gender,
                PhoneNumber     = patient.PhoneNumber,
                Email           = patient.Email,
                Address         = patient.Address,
                EmergencyContact = patient.EmergencyContact,
                MedicalHistory  = patient.MedicalHistory
            };
            ViewBag.PatientId   = patient.UserId;
            ViewBag.PatientName = patient.FullName;
            return View(model);
        }

        /// <summary>
        /// Xử lý cập nhật thông tin bệnh nhân (POST).
        /// Kiểm tra email không trùng với tài khoản khác.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPatient(int id, CreatePatientViewModel model)
        {
            if (ModelState.IsValid)
            {
                var patient = await _context.Users.FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Patient");
                if (patient == null) return NotFound();

                // Kiểm tra email không được trùng với tài khoản khác (loại trừ chính bệnh nhân này)
                if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.UserId != id))
                {
                    ModelState.AddModelError("Email", "Email đã được sử dụng bởi tài khoản khác");
                    ViewBag.PatientId   = id;
                    ViewBag.PatientName = patient.FullName;
                    return View(model);
                }

                // Cập nhật các trường thông tin bệnh nhân
                patient.FullName        = model.FullName;
                patient.DateOfBirth     = model.DateOfBirth;
                patient.Gender          = model.Gender;
                patient.PhoneNumber     = model.PhoneNumber;
                patient.Email           = model.Email;
                patient.Address         = model.Address;
                patient.EmergencyContact = model.EmergencyContact;
                patient.MedicalHistory  = model.MedicalHistory;

                // Chỉ cập nhật password khi admin nhập giá trị mới
                if (!string.IsNullOrEmpty(model.Password)) patient.Password = model.Password;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cập nhật thông tin bệnh nhân '{patient.FullName}' thành công!";
                return RedirectToAction(nameof(Patients));
            }
            ViewBag.PatientId = id;
            return View(model);
        }

        /// <summary>
        /// Xóa bệnh nhân khỏi hệ thống (POST).
        /// Không cho phép xóa nếu bệnh nhân đã có lịch hẹn.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePatient(int id)
        {
            // Lấy bệnh nhân kèm danh sách lịch hẹn để kiểm tra ràng buộc
            var patient = await _context.Users.Include(u => u.Appointments)
                .FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Patient");
            if (patient == null) return NotFound();

            // Ngăn xóa nếu bệnh nhân đã có lịch hẹn trong hệ thống
            if (patient.Appointments != null && patient.Appointments.Any())
            {
                TempData["ErrorMessage"] = $"Không thể xóa bệnh nhân '{patient.FullName}' vì đã có lịch hẹn!";
                return RedirectToAction(nameof(Patients));
            }

            _context.Users.Remove(patient);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Xóa bệnh nhân '{patient.FullName}' thành công!";
            return RedirectToAction(nameof(Patients));
        }

        /// <summary>
        /// Hiển thị chi tiết thông tin một bệnh nhân bao gồm toàn bộ lịch sử khám bệnh.
        /// </summary>
        /// <param name="id">ID bệnh nhân</param>
        public async Task<IActionResult> PatientDetail(int id)
        {
            // Load eager: lịch hẹn -> bác sĩ -> người dùng + chuyên khoa + hồ sơ y tế
            var patient = await _context.Users
                .Include(u => u.Appointments).ThenInclude(a => a.Doctor).ThenInclude(d => d.User)
                .Include(u => u.Appointments).ThenInclude(a => a.Doctor).ThenInclude(d => d.Specialty)
                .Include(u => u.Appointments).ThenInclude(a => a.MedicalRecord)
                .FirstOrDefaultAsync(u => u.UserId == id && u.Role == "Patient");
            if (patient == null) return NotFound();
            return View(patient);
        }

        // ==================== LỊCH HẸN ====================

        /// <summary>
        /// Hiển thị danh sách tất cả lịch hẹn với bộ lọc theo trạng thái, ngày, tên bác sĩ.
        /// Kết quả sắp xếp từ mới nhất đến cũ nhất.
        /// </summary>
        /// <param name="status">Trạng thái lịch hẹn: "Đã đặt" | "Đã khám" | "Đã hủy"</param>
        /// <param name="date">Ngày lọc (chuỗi yyyy-MM-dd)</param>
        /// <param name="doctorName">Tên bác sĩ để tìm kiếm</param>
        public IActionResult Appointments(string status = "", string date = "", string doctorName = "")
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
                .AsQueryable();

            // Áp dụng các bộ lọc nếu được truyền vào
            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.Status == status);
            if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out DateTime filterDate))
                query = query.Where(a => a.AppointmentDate == filterDate.Date);
            if (!string.IsNullOrEmpty(doctorName))
                query = query.Where(a => a.Doctor.User.FullName.Contains(doctorName));

            var appointments = query.OrderByDescending(a => a.AppointmentDate)
                                    .ThenBy(a => a.AppointmentTime).ToList();

            ViewBag.Status = status;
            ViewBag.Date = date;
            ViewBag.DoctorName = doctorName;
            return View(appointments);
        }

        /// <summary>
        /// Hiển thị danh sách lịch hẹn trong ngày hôm nay.
        /// Thống kê số lượng: đang chờ, đã khám, đã hủy.
        /// </summary>
        public IActionResult TodayAppointments()
        {
            var today = DateTime.Today;
            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
                .Where(a => a.AppointmentDate == today)
                .OrderBy(a => a.AppointmentTime).ToList();

            // Thống kê phân loại lịch trong ngày
            ViewBag.WaitingCount   = appointments.Count(a => a.Status == "Đã đặt");
            ViewBag.DoneCount      = appointments.Count(a => a.Status == "Đã khám");
            ViewBag.CancelledCount = appointments.Count(a => a.Status == "Đã hủy");
            return View(appointments);
        }

        /// <summary>
        /// Cập nhật trạng thái lịch hẹn (POST).
        /// Dùng để chuyển trạng thái nhanh ngay từ trang lịch hôm nay.
        /// </summary>
        /// <param name="id">ID lịch hẹn</param>
        /// <param name="status">Trạng thái mới</param>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult UpdateAppointmentStatus(int id, string status)
        {
            var a = _context.Appointments.Find(id);
            if (a != null)
            {
                a.Status = status;
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật trạng thái thành công!";
            }
            return RedirectToAction("TodayAppointments");
        }

        /// <summary>
        /// Hiển thị form tạo lịch hẹn mới (GET).
        /// Cung cấp danh sách bệnh nhân, bác sĩ và các khung giờ khám.
        /// </summary>
        [HttpGet]
        public IActionResult CreateAppointment()
        {
            ViewBag.Patients  = _context.Users.Where(u => u.Role == "Patient").OrderBy(u => u.FullName).ToList();
            ViewBag.Doctors   = _context.Doctors.Include(d => d.User).Include(d => d.Specialty).ToList();

            // Các khung giờ khám cố định trong ngày
            ViewBag.TimeSlots = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
            return View();
        }

        /// <summary>
        /// Xử lý tạo lịch hẹn mới (POST).
        /// Kiểm tra xung đột lịch hẹn của bác sĩ trước khi lưu.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult CreateAppointment(int patientId, int doctorId, DateTime appointmentDate, string appointmentTime, string reason)
        {
            // Kiểm tra tất cả trường bắt buộc đã được điền
            if (patientId == 0 || doctorId == 0 || appointmentDate == default || string.IsNullOrEmpty(appointmentTime) || string.IsNullOrEmpty(reason))
            {
                TempData["ErrorMessage"] = "Vui lòng điền đầy đủ thông tin!";
                return RedirectToAction("CreateAppointment");
            }

            // Kiểm tra bác sĩ đã có lịch vào khung giờ này chưa (bỏ qua lịch đã hủy)
            var conflict = _context.Appointments.Any(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate == appointmentDate.Date &&
                a.AppointmentTime == appointmentTime &&
                a.Status != "Đã hủy");

            if (conflict)
            {
                TempData["ErrorMessage"] = "Bác sĩ đã có lịch hẹn vào khung giờ này! Vui lòng chọn giờ khác.";
                return RedirectToAction("CreateAppointment");
            }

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
            TempData["SuccessMessage"] = "Tạo lịch hẹn thành công!";
            return RedirectToAction("Appointments");
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa lịch hẹn (GET).
        /// </summary>
        /// <param name="id">ID lịch hẹn cần chỉnh sửa</param>
        [HttpGet]
        public IActionResult EditAppointment(int id)
        {
            var a = _context.Appointments.Include(x => x.Patient).Include(x => x.Doctor).ThenInclude(d => d.User)
                .FirstOrDefault(x => x.AppointmentId == id);
            if (a == null) return NotFound();

            ViewBag.Patients  = _context.Users.Where(u => u.Role == "Patient").OrderBy(u => u.FullName).ToList();
            ViewBag.Doctors   = _context.Doctors.Include(d => d.User).Include(d => d.Specialty).ToList();
            ViewBag.TimeSlots = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };
            ViewBag.Statuses  = new[] { "Đã đặt", "Đã khám", "Đã hủy" };
            return View(a);
        }

        /// <summary>
        /// Xử lý cập nhật lịch hẹn (POST).
        /// Kiểm tra xung đột lịch, loại trừ chính lịch hẹn đang sửa.
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult EditAppointment(int appointmentId, int patientId, int doctorId, DateTime appointmentDate, string appointmentTime, string reason, string status)
        {
            var a = _context.Appointments.Find(appointmentId);
            if (a == null) return NotFound();

            // Kiểm tra xung đột với các lịch hẹn khác (không tính chính lịch này)
            var conflict = _context.Appointments.Any(x =>
                x.AppointmentId != appointmentId &&
                x.DoctorId == doctorId &&
                x.AppointmentDate == appointmentDate.Date &&
                x.AppointmentTime == appointmentTime &&
                x.Status != "Đã hủy");

            if (conflict)
            {
                TempData["ErrorMessage"] = "Bác sĩ đã có lịch hẹn vào khung giờ này!";
                return RedirectToAction("EditAppointment", new { id = appointmentId });
            }

            // Cập nhật tất cả các trường của lịch hẹn
            a.PatientId       = patientId;
            a.DoctorId        = doctorId;
            a.AppointmentDate = appointmentDate.Date;
            a.AppointmentTime = appointmentTime;
            a.Reason          = reason;
            a.Status          = status;

            _context.SaveChanges();
            TempData["SuccessMessage"] = "Cập nhật lịch hẹn thành công!";
            return RedirectToAction("Appointments");
        }

        /// <summary>
        /// Xóa lịch hẹn và hồ sơ y tế liên kết (nếu có) khỏi hệ thống (POST).
        /// </summary>
        [HttpPost][ValidateAntiForgeryToken]
        public IActionResult DeleteAppointment(int id)
        {
            // Include MedicalRecord để xóa cùng lúc (tránh lỗi khóa ngoại)
            var a = _context.Appointments.Include(x => x.MedicalRecord).FirstOrDefault(x => x.AppointmentId == id);
            if (a != null)
            {
                // Xóa hồ sơ y tế trước nếu tồn tại (quan hệ 1-1 với lịch hẹn)
                if (a.MedicalRecord != null) _context.MedicalRecords.Remove(a.MedicalRecord);
                _context.Appointments.Remove(a);
                _context.SaveChanges();
                TempData["SuccessMessage"] = "Xóa lịch hẹn thành công!";
            }
            return RedirectToAction("Appointments");
        }

        // ==================== API ENDPOINTS (JSON) ====================

        /// <summary>
        /// Trả về danh sách khung giờ còn trống của bác sĩ trong một ngày cụ thể.
        /// Được gọi bằng AJAX từ form tạo/sửa lịch hẹn để cập nhật dropdown giờ.
        /// </summary>
        /// <param name="doctorId">ID bác sĩ</param>
        /// <param name="date">Ngày cần kiểm tra</param>
        /// <returns>Mảng JSON các chuỗi giờ còn trống (VD: ["08:00","10:00"])</returns>
        [HttpGet]
        public JsonResult GetAvailableTimeSlots(int doctorId, DateTime date)
        {
            // Tất cả khung giờ có thể đặt trong ngày
            var allSlots = new[] { "08:00", "09:00", "10:00", "11:00", "13:00", "14:00", "15:00", "16:00", "17:00" };

            // Lấy các khung giờ đã bị đặt (không tính lịch đã hủy)
            var bookedSlots = _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate == date.Date && a.Status != "Đã hủy")
                .Select(a => a.AppointmentTime).ToList();

            // Trả về danh sách khung giờ chưa bị đặt
            return Json(allSlots.Except(bookedSlots).ToList());
        }

        /// <summary>
        /// Trả về danh sách bác sĩ theo chuyên khoa.
        /// Được gọi bằng AJAX khi người dùng chọn chuyên khoa để lọc bác sĩ.
        /// </summary>
        /// <param name="specialtyId">ID chuyên khoa</param>
        /// <returns>Mảng JSON: [{doctorId, fullName, degree}]</returns>
        [HttpGet]
        public JsonResult GetDoctorsBySpecialty(int specialtyId)
        {
            var doctors = _context.Doctors.Include(d => d.User)
                .Where(d => d.SpecialtyId == specialtyId)
                .Select(d => new { doctorId = d.DoctorId, fullName = d.User.FullName, degree = d.Degree })
                .ToList();
            return Json(doctors);
        }

        // ==================== THỐNG KÊ ====================

        /// <summary>
        /// Hiển thị trang thống kê chi tiết:
        /// - Thống kê lịch hẹn theo tháng (12 tháng gần nhất)
        /// - Top 5 bác sĩ có nhiều lịch hẹn nhất
        /// - Tổng hợp số liệu toàn hệ thống
        /// </summary>
        public IActionResult Statistics()
        {
            // Thống kê lịch hẹn nhóm theo năm-tháng, lấy 12 tháng gần nhất
            var monthlyStats = _context.Appointments
                .GroupBy(a => new { a.AppointmentDate.Year, a.AppointmentDate.Month })
                .Select(g => new
                {
                    Year     = g.Key.Year,
                    Month    = g.Key.Month,
                    Total    = g.Count(),
                    Done     = g.Count(x => x.Status == "Đã khám"),
                    Waiting  = g.Count(x => x.Status == "Đã đặt"),
                    Cancelled = g.Count(x => x.Status == "Đã hủy")
                })
                .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month).Take(12).ToList();

            // Top 5 bác sĩ được đặt lịch nhiều nhất
            var topDoctors = _context.Appointments
                .Include(a => a.Doctor).ThenInclude(d => d.User)
                .Include(a => a.Doctor).ThenInclude(d => d.Specialty)
                .GroupBy(a => new { a.Doctor.DoctorId, a.Doctor.User.FullName, SpecialtyName = a.Doctor.Specialty.SpecialtyName })
                .Select(g => new
                {
                    DoctorName      = g.Key.FullName,
                    SpecialtyName   = g.Key.SpecialtyName,
                    AppointmentCount = g.Count(),
                    DoneCount       = g.Count(x => x.Status == "Đã khám")
                })
                .OrderByDescending(x => x.AppointmentCount).Take(5).ToList();

            // Tổng hợp số liệu toàn hệ thống
            ViewBag.TotalAppointments = _context.Appointments.Count();
            ViewBag.TotalDone         = _context.Appointments.Count(a => a.Status == "Đã khám");
            ViewBag.TotalWaiting      = _context.Appointments.Count(a => a.Status == "Đã đặt");
            ViewBag.TotalCancelled    = _context.Appointments.Count(a => a.Status == "Đã hủy");

            // Thống kê riêng cho ngày hôm nay
            ViewBag.TodayTotal   = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today);
            ViewBag.TodayDone    = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today && a.Status == "Đã khám");
            ViewBag.TodayWaiting = _context.Appointments.Count(a => a.AppointmentDate == DateTime.Today && a.Status == "Đã đặt");

            ViewBag.MonthlyStats = monthlyStats;
            ViewBag.TopDoctors   = topDoctors;
            return View();
        }
    }
}
