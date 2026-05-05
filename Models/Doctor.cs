// ============================================================
// ClinicManagement
// Doctor.cs
//
// Mô tả   : Model lưu thông tin chuyên môn của bác sĩ.
//            Liên kết với User (thông tin cá nhân) và Specialty
//            (chuyên khoa). Một bác sĩ chỉ thuộc một chuyên khoa.
// Tác giả  : Nhóm 10 - Thân Thành Đạt
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagement.Models
{
    /// <summary>
    /// Entity lưu thông tin chuyên môn của bác sĩ.
    /// Kết hợp với User để có đầy đủ thông tin cá nhân và chuyên môn.
    /// </summary>
    public class Doctor
    {
        /// <summary>Khóa chính, tự tăng.</summary>
        [Key]
        public int DoctorId { get; set; }

        /// <summary>Khóa ngoại liên kết với bảng Users (quan hệ 1-1).</summary>
        [Required]
        [ForeignKey("User")]
        public int UserId { get; set; }

        /// <summary>Khóa ngoại liên kết với bảng Specialties.</summary>
        [Required]
        [ForeignKey("Specialty")]
        public int SpecialtyId { get; set; }

        /// <summary>
        /// Học vị của bác sĩ.
        /// Ví dụ: "BS" (Bác sĩ), "ThS" (Thạc sĩ), "TS" (Tiến sĩ), "PGS", "GS".
        /// </summary>
        [Required(ErrorMessage = "Học vị là bắt buộc")]
        [StringLength(10)]
        public string Degree { get; set; }

        /// <summary>Số năm kinh nghiệm hành nghề (từ 0 đến 50 năm).</summary>
        [Required(ErrorMessage = "Kinh nghiệm là bắt buộc")]
        [Range(0, 50, ErrorMessage = "Kinh nghiệm phải từ 0 đến 50 năm")]
        public int Experience { get; set; }

        /// <summary>
        /// Giá khám bệnh (đơn vị: VNĐ).
        /// Lưu với 2 chữ số thập phân, phải lớn hơn 0.
        /// </summary>
        [Required(ErrorMessage = "Giá khám là bắt buộc")]
        [Range(1, double.MaxValue, ErrorMessage = "Giá khám phải lớn hơn 0")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ExaminationFee { get; set; }

        /// <summary>
        /// Đường dẫn tương đối đến ảnh đại diện bác sĩ.
        /// Ví dụ: "/img/doctors/doctor_1_abc123.jpg".
        /// Null nếu bác sĩ chưa có ảnh.
        /// </summary>
        [StringLength(500)]
        public string? PhotoUrl { get; set; }

        /// <summary>Tiểu sử / giới thiệu ngắn về bác sĩ (tùy chọn).</summary>
        [StringLength(1000)]
        public string? Bio { get; set; }

        // ==================== NAVIGATION PROPERTIES ====================

        /// <summary>Thông tin tài khoản và cá nhân của bác sĩ (bảng Users).</summary>
        public User User { get; set; }

        /// <summary>Chuyên khoa mà bác sĩ này thuộc về.</summary>
        public Specialty Specialty { get; set; }

        /// <summary>Danh sách tất cả lịch hẹn của bác sĩ.</summary>
        public ICollection<Appointment>? Appointments { get; set; }
    }
}
