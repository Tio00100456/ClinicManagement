// ============================================================
// ClinicManagement
// User.cs
//
// Mô tả   : Model đại diện cho người dùng trong hệ thống.
//            Lưu trữ thông tin tài khoản và thông tin cá nhân
//            cho ba vai trò: Admin, Doctor và Patient.
// Tác giả  : Nhóm 10
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagement.Models
{
    /// <summary>
    /// Entity đại diện cho tài khoản người dùng trong hệ thống.
    /// Dùng chung cho ba loại: Admin, Doctor (bác sĩ), Patient (bệnh nhân).
    /// Vai trò được phân biệt qua trường Role.
    /// </summary>
    public class User
    {
        /// <summary>Khóa chính, tự tăng.</summary>
        [Key]
        public int UserId { get; set; }

        /// <summary>Tên đăng nhập, phải là duy nhất trong hệ thống.</summary>
        [Required(ErrorMessage = "Ten dang nhap la bat buoc")]
        [StringLength(50)]
        public string Username { get; set; }

        /// <summary>
        /// Mật khẩu người dùng.
        /// Lưu ý: trong môi trường production nên mã hóa (hash) trước khi lưu.
        /// </summary>
        [Required(ErrorMessage = "Mat khau la bat buoc")]
        [StringLength(255)]
        public string Password { get; set; }

        /// <summary>Họ và tên đầy đủ của người dùng.</summary>
        [Required(ErrorMessage = "Ho ten la bat buoc")]
        [StringLength(100)]
        public string FullName { get; set; }

        /// <summary>Ngày sinh, dùng để tính tuổi và lưu trong hồ sơ.</summary>
        [Required(ErrorMessage = "Ngay sinh la bat buoc")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        /// <summary>Giới tính: "Nam" hoặc "Nữ".</summary>
        [Required(ErrorMessage = "Gioi tinh la bat buoc")]
        [StringLength(10)]
        public string Gender { get; set; }

        /// <summary>
        /// Số điện thoại liên hệ.
        /// Phải có đúng 10 chữ số (áp dụng cho SĐT Việt Nam).
        /// </summary>
        [Required(ErrorMessage = "So dien thoai la bat buoc")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "So dien thoai phai co 10 so")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "So dien thoai phai co 10 chu so")]
        public string PhoneNumber { get; set; }

        /// <summary>Địa chỉ email, dùng để liên lạc và xác minh tài khoản.</summary>
        [Required(ErrorMessage = "Email la bat buoc")]
        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Email khong hop le")]
        public string Email { get; set; }

        /// <summary>
        /// Vai trò trong hệ thống: "Admin" | "Doctor" | "Patient".
        /// Dùng để phân quyền với [Authorize(Roles = "...")].
        /// </summary>
        [Required(ErrorMessage = "Vai tro la bat buoc")]
        [StringLength(20)]
        public string Role { get; set; }

        /// <summary>Địa chỉ cư trú (tùy chọn, chủ yếu dùng cho bệnh nhân).</summary>
        [StringLength(200)]
        public string? Address { get; set; }

        /// <summary>Người liên hệ khẩn cấp (tên và SĐT, tùy chọn).</summary>
        [StringLength(100)]
        public string? EmergencyContact { get; set; }

        /// <summary>Tiền sử bệnh án: các bệnh mãn tính, dị ứng thuốc (tùy chọn).</summary>
        public string? MedicalHistory { get; set; }

        /// <summary>
        /// Thời gian tạo tài khoản.
        /// Nullable để tương thích với các bản ghi cũ trước khi thêm cột này.
        /// </summary>
        public DateTime? CreatedAt { get; set; }

        // ==================== NAVIGATION PROPERTIES ====================

        /// <summary>
        /// Thông tin bác sĩ liên kết (chỉ có giá trị nếu Role = "Doctor").
        /// Quan hệ 1-1 với bảng Doctor.
        /// </summary>
        public Doctor? Doctor { get; set; }

        /// <summary>
        /// Danh sách lịch hẹn của bệnh nhân (chỉ có giá trị nếu Role = "Patient").
        /// Quan hệ 1-N với bảng Appointment.
        /// </summary>
        public ICollection<Appointment>? Appointments { get; set; }
    }
}
