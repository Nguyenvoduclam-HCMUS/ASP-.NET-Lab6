# 🛒 SportHub Inventory - Quản lý Cửa hàng Dụng cụ Thể thao

Một ứng dụng web quản lý kho hàng và dụng cụ thể thao được xây dựng bằng **ASP.NET Core MVC**. Dự án này tập trung vào việc áp dụng các kỹ thuật bảo mật, phân quyền người dùng và theo dõi lịch sử hoạt động (Audit Logs) chặt chẽ.

## 👨‍💻 Thông tin tác giả
- **Sinh viên thực hiện:** Nguyễn Võ Đức Lâm
- **Mã số sinh viên:** 22110100
- **Môn học/Hệ thống:** Web ASP.NET Core (Đại học Khoa học Tự nhiên - KHTN HCMUS)

---

## ✨ Tính năng nổi bật

Dự án tích hợp đầy đủ các tính năng của một hệ thống quản lý kho chuyên nghiệp:

*   **Quản lý Sản phẩm (CRUD):** Thêm, xem, sửa, và quản lý hình ảnh dụng cụ thể thao (Upload ảnh an toàn).
*   **Thùng rác & Khôi phục (Soft Delete):** Xóa sản phẩm không làm mất dữ liệu vĩnh viễn, hỗ trợ khôi phục dễ dàng từ giao diện Thùng rác.
*   **Quản lý Tồn kho (Adjust Stock):** Cho phép nhân viên/admin điều chỉnh số lượng hàng hóa nhanh chóng.
*   **Hệ thống Audit Logs (Lịch sử hoạt động):** Tự động ghi nhận mọi thao tác nhạy cảm (Thêm mới, Điều chỉnh kho, Xóa mềm, Khôi phục) kèm theo địa chỉ IP và tên người dùng.
*   **Security & Admin Dashboard:** Bảng điều khiển trực quan thống kê số liệu tổng quan, các hành động truy cập trái phép và bộ lọc tìm kiếm log chi tiết.
*   **Phân quyền (RBAC):** 
    *   **Admin:** Toàn quyền hệ thống, xem Dashboard và Audit Logs.
    *   **Staff:** Quản lý sản phẩm và tồn kho.
    *   **User/Anonymous:** Chỉ xem danh mục công khai.

---

## 🛠 Công nghệ sử dụng

*   **Framework:** .NET 10 / ASP.NET Core MVC
*   **Database:** SQLite (Entity Framework Core)
*   **Giao diện:** HTML5, CSS3, Bootstrap 5
*   **Kiến trúc:** Model-View-Controller (MVC)

---

## 🚀 Hướng dẫn cài đặt và chạy dự án

**Bước 1: Clone dự án về máy**
`git clone https://github.com/your-username/sporthub-inventory.git`
`cd sporthub-inventory`

**Bước 2: Phục hồi các thư viện (Nuget Packages)**
`dotnet restore`

**Bước 3: Cập nhật Cơ sở dữ liệu (Migration)**
`dotnet ef database update`

**Bước 4: Chạy ứng dụng**
`dotnet run`

Truy cập vào trình duyệt với địa chỉ hiển thị trong terminal.

*Dự án được hoàn thiện vào tháng 07/2026 - Nguyễn Võ Đức Lâm*
