// ============================================================
// ClinicManagement
// ApplicationDbContext.cs
//
// Mô tả   : DbContext trung tâm của ứng dụng, kế thừa từ EF Core
//            DbContext. Khai báo tất cả DbSet (bảng CSDL) và cấu
//            hình mối quan hệ giữa các entity thông qua Fluent API
//            trong phương thức OnModelCreating.
// Tác giả  : Nhóm 10
// Ngày tạo : 2026-01-27
// Phiên bản: 1.0
// ============================================================

using Microsoft.EntityFrameworkCore;
using ClinicManagement.Models;

namespace ClinicManagement.Data
{
    /// <summary>
    /// DbContext chính của ứng dụng ClinicManagement.
    /// Quản lý kết nối CSDL và ánh xạ các entity thành bảng SQL.
    /// </summary>
    public class ApplicationDbContext : DbContext
    {
        /// <summary>
        /// Khởi tạo DbContext với cấu hình kết nối được truyền qua DI.
        /// </summary>
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // ==================== CÁC BẢNG DỮ LIỆU (DbSet) ====================

        /// <summary>Bảng người dùng: lưu tài khoản Admin, Doctor, Patient.</summary>
        public DbSet<User> Users { get; set; }

        /// <summary>Bảng chuyên khoa y tế (Nội, Ngoại, Da liễu, ...).</summary>
        public DbSet<Specialty> Specialties { get; set; }

        /// <summary>Bảng bác sĩ: thông tin chuyên môn liên kết với User.</summary>
        public DbSet<Doctor> Doctors { get; set; }

        /// <summary>Bảng lịch hẹn giữa bệnh nhân và bác sĩ.</summary>
        public DbSet<Appointment> Appointments { get; set; }

        /// <summary>Bảng hồ sơ y tế: kết quả khám, chẩn đoán, lời dặn.</summary>
        public DbSet<MedicalRecord> MedicalRecords { get; set; }

        // ==================== CẤU HÌNH QUAN HỆ (Fluent API) ====================

        /// <summary>
        /// Cấu hình các mối quan hệ giữa entity và các ràng buộc CSDL.
        /// Ghi đè phương thức base để áp dụng cấu hình tùy chỉnh.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // --- Quan hệ Doctor - User (1-1) ---
            // Mỗi bác sĩ có đúng một tài khoản User, dùng chung UserId làm FK
            // DeleteBehavior.Restrict: không cho xóa User nếu còn Doctor liên kết
            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.User)
                .WithOne(u => u.Doctor)
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Quan hệ Doctor - Specialty (N-1) ---
            // Mỗi bác sĩ thuộc một chuyên khoa; mỗi chuyên khoa có nhiều bác sĩ
            modelBuilder.Entity<Doctor>()
                .HasOne(d => d.Specialty)
                .WithMany(s => s.Doctors)
                .HasForeignKey(d => d.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Quan hệ Appointment - Patient/User (N-1) ---
            // Mỗi lịch hẹn thuộc về một bệnh nhân (User có Role = "Patient")
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Patient)
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Quan hệ Appointment - Doctor (N-1) ---
            // Mỗi lịch hẹn thuộc về một bác sĩ
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Quan hệ MedicalRecord - Appointment (1-1) ---
            // Mỗi lịch hẹn chỉ có tối đa một hồ sơ y tế
            modelBuilder.Entity<MedicalRecord>()
                .HasOne(m => m.Appointment)
                .WithOne(a => a.MedicalRecord)
                .HasForeignKey<MedicalRecord>(m => m.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // --- Index duy nhất cho Username ---
            // Đảm bảo không có hai người dùng cùng tên đăng nhập
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // --- Index tổng hợp cho Appointment ---
            // Tăng tốc truy vấn kiểm tra xung đột lịch hẹn (DoctorId + Date + Time)
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.AppointmentTime });
        }
    }
}
