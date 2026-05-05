// ============================================================
// ClinicManagement
// Appointment.cs
//
// Mô tả   : Model đại diện cho lịch hẹn khám bệnh giữa bệnh
//            nhân và bác sĩ. Lưu trữ thời gian, lý do khám và
//            trạng thái xử lý của lịch hẹn.
// Tác giả  : Nhóm 10
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagement.Models
{
    /// <summary>
    /// Entity đại diện cho một lịch hẹn khám bệnh.
    /// Một lịch hẹn kết nối giữa một bệnh nhân (Patient) và một bác sĩ (Doctor).
    /// </summary>
    public class Appointment
    {
        /// <summary>Khóa chính, tự tăng.</summary>
        [Key]
        public int AppointmentId { get; set; }

        /// <summary>Khóa ngoại liên kết với bệnh nhân (User có Role = "Patient").</summary>
        [Required]
        [ForeignKey("Patient")]
        public int PatientId { get; set; }

        /// <summary>Khóa ngoại liên kết với bác sĩ (bảng Doctors).</summary>
        [Required]
        [ForeignKey("Doctor")]
        public int DoctorId { get; set; }

        /// <summary>Ngày khám bệnh (chỉ lấy phần Date, không có giờ).</summary>
        [Required(ErrorMessage = "Ngày hẹn là bắt buộc")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        /// <summary>
        /// Khung giờ khám dưới dạng chuỗi.
        /// Các giá trị hợp lệ: "08:00", "09:00", "10:00", "11:00",
        /// "13:00", "14:00", "15:00", "16:00", "17:00".
        /// </summary>
        [Required(ErrorMessage = "Giờ hẹn là bắt buộc")]
        public string AppointmentTime { get; set; }

        /// <summary>Lý do / triệu chứng bệnh nhân muốn khám.</summary>
        [Required(ErrorMessage = "Lý do khám là bắt buộc")]
        [StringLength(500)]
        public string Reason { get; set; }

        /// <summary>
        /// Trạng thái lịch hẹn:
        /// - "Đã đặt"  : lịch đã được tạo, đang chờ khám
        /// - "Đã khám" : bác sĩ đã khám và lưu kết quả
        /// - "Đã hủy"  : bệnh nhân hoặc admin đã hủy lịch
        /// </summary>
        [Required]
        [StringLength(20)]
        public string Status { get; set; }

        // ==================== NAVIGATION PROPERTIES ====================

        /// <summary>Thông tin bệnh nhân đặt lịch.</summary>
        public User Patient { get; set; }

        /// <summary>Thông tin bác sĩ khám.</summary>
        public Doctor Doctor { get; set; }

        /// <summary>
        /// Hồ sơ y tế kết quả khám (quan hệ 1-1).
        /// Null nếu chưa được khám (Status = "Đã đặt" hoặc "Đã hủy").
        /// </summary>
        public MedicalRecord? MedicalRecord { get; set; }
    }
}
