// ============================================================
// ClinicManagement
// MedicalRecord.cs
//
// Mô tả   : Model lưu trữ kết quả khám bệnh sau khi bác sĩ
//            hoàn thành buổi khám. Liên kết 1-1 với Appointment.
//            Bao gồm triệu chứng, chẩn đoán và lời dặn của bác sĩ.
// Tác giả  : Nhóm 10
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClinicManagement.Models
{
    /// <summary>
    /// Entity lưu kết quả khám bệnh (hồ sơ y tế).
    /// Được tạo bởi bác sĩ khi hoàn thành khám, liên kết 1-1 với Appointment.
    /// Bệnh nhân có thể xem lại trong phần lịch sử khám bệnh.
    /// </summary>
    public class MedicalRecord
    {
        /// <summary>Khóa chính, tự tăng.</summary>
        [Key]
        public int RecordId { get; set; }

        /// <summary>
        /// Khóa ngoại liên kết với lịch hẹn tương ứng (quan hệ 1-1).
        /// Một lịch hẹn chỉ có tối đa một hồ sơ y tế.
        /// </summary>
        [Required]
        [ForeignKey("Appointment")]
        public int AppointmentId { get; set; }

        /// <summary>
        /// Triệu chứng mà bệnh nhân mô tả và bác sĩ ghi nhận.
        /// Ví dụ: "Đau đầu, sốt cao 39°C, mệt mỏi".
        /// </summary>
        [Required(ErrorMessage = "Triệu chứng là bắt buộc")]
        [StringLength(1000)]
        public string Symptoms { get; set; }

        /// <summary>
        /// Chẩn đoán của bác sĩ sau khi thăm khám.
        /// Ví dụ: "Viêm họng cấp tính", "Cảm cúm thông thường".
        /// </summary>
        [Required(ErrorMessage = "Chẩn đoán là bắt buộc")]
        [StringLength(1000)]
        public string Diagnosis { get; set; }

        /// <summary>
        /// Lời dặn, hướng dẫn điều trị và đơn thuốc của bác sĩ.
        /// Ví dụ: "Uống nhiều nước, nghỉ ngơi, tái khám sau 3 ngày".
        /// </summary>
        [Required(ErrorMessage = "Lời dặn là bắt buộc")]
        [StringLength(1000)]
        public string Advice { get; set; }

        /// <summary>Ngày thực hiện khám bệnh (chỉ lấy phần Date).</summary>
        [Required]
        [DataType(DataType.Date)]
        public DateTime ExaminationDate { get; set; }

        // ==================== NAVIGATION PROPERTIES ====================

        /// <summary>Lịch hẹn tương ứng với hồ sơ y tế này.</summary>
        public Appointment Appointment { get; set; }
    }
}
