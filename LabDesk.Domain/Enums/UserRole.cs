namespace LabDesk.Domain.Enums;

public enum UserRole
{
    Reporter,     // Giảng viên hoặc sinh viên gửi phiếu báo hỏng
    Technician,   // Kỹ thuật viên tiếp nhận và xử lý sự cố
    Admin         // Quản trị viên quản lý phòng máy, thiết bị và phân công
}