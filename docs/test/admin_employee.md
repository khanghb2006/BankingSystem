# Test: `POST /api/admin/employee-accounts` (Task 7, bước 1)

Liên quan: [`README.md`](README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../api_contract.md`](../api_contract.md) §Admin · proc `dbo.sp_admin_create_employee_account` · view `vw_Account` · DTO `RegisterRequestDto` (dùng lại làm body), `AccountResponseDto`.

Mỗi dòng một ca, mã `ADM-xx`. Bước 2 (`POST /api/employees`, tạo hồ sơ nhân viên) có file riêng khi làm tới.

**Luật của DTO** (giống đăng ký, vì dùng chung `RegisterRequestDto`):
- `username` 3–50 ký tự, chỉ gồm chữ, số, `_`, `.`.
- `email` đúng định dạng email, tối đa 100 ký tự.
- `phoneNumber` 9–20 chữ số.
- `password` 8–128 ký tự.
- **Không có `role` hay `status`**: proc luôn tạo `Employee` / `Active`.

**Hành vi của API:**

| Tình huống | HTTP | `error.code` / `domain` |
|---|---|---|
| Không có token hợp lệ | `401` | `401` / `auth` |
| Token không phải `Admin` | `403` | `403` / `auth` |
| Username trùng | `409` | `170000` / `admin` |
| Email trùng | `409` | `170010` / `admin` |
| Số điện thoại trùng | `409` | `170020` / `admin` |
| Dữ liệu sai định dạng | `400` | `400` / `validation` |
| Thành công | `200` | — |

**Điểm cốt lõi:** chỉ `Admin` tạo được tài khoản nhân viên; vai trò và trạng thái do proc quyết định, client không chọn được; tài khoản tạo xong đăng nhập được ngay (không qua OTP) và không lộ mật khẩu hay hash.

**Tiền điều kiện:** mỗi test tự tạo một tài khoản, đổi role bằng `SetAccountRoleAsync` (Admin / Employee), rồi đăng nhập để lấy token. Role nằm trong token nên phải đăng nhập **sau** khi đổi role.

**Hàm hỗ trợ cần có** (trong `BankingSystem.Tests`):
- tạo tài khoản đã kích hoạt, đổi role, lấy token (đã có `CreateAccountAsync`, `SetAccountRoleAsync`, `LoginForTokenAsync`);
- đọc `password_hash` (đã có `GetPasswordHashAsync`);
- sinh body hợp lệ với giá trị duy nhất (đã có `NewRegisterBody`).

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 7) | Ca test |
|---|---|
| Admin tạo tài khoản nhân viên → nhân viên đăng nhập được với vai trò `Employee` | ADM-01, ADM-02 |
| Khách hàng hoặc nhân viên gọi thao tác quản lý → `403` | ADM-10, ADM-11 |

## 1. Tạo thành công

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ADM-01 | Token `Admin`, body hợp lệ | `200`, `success: true`; `data` có `accountId`, `username`, `email`, `phoneNumber` khớp body, `createdAt`; `role = "Employee"`, `status = "Active"`; `createdAt` không có offset; không key nào chứa `password` hay `hash` | ★ | [x] |
| ADM-02 | Sau ADM-01, đăng nhập bằng username và mật khẩu vừa tạo | `200`, `data.account.role = "Employee"`, có `data.token` | ★ | [x] |
| ADM-03 | Sau ADM-01, đọc `password_hash` | Khác mật khẩu gốc, không rỗng | ★ | [x] |
| ADM-04 | Body gửi thêm `role: "Admin"` và `status: "Pending"` | `200`, vẫn `Employee` / `Active` (proc bỏ qua, client không chọn được) | ★ | [x] |
| ADM-05 | `username` 50 ký tự; `password` 8 và 128 ký tự | `200` | ○ | [x] |

## 2. Bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ADM-06 | `username` trùng tài khoản đã có | `409`, `170000` / `admin` | ★ | [x] |
| ADM-07 | `email` trùng | `409`, `170010` / `admin` | ★ | [x] |
| ADM-08 | `phoneNumber` trùng | `409`, `170020` / `admin` | ★ | [x] |
| ADM-09 | Không có header `Authorization` | `401` | ★ | [x] |
| ADM-10 | Token `Customer` | `403` | ★ | [x] |
| ADM-11 | Token `Employee` | `403` | ★ | [x] |
| ADM-12 | Token bị sửa | `401` | ○ | [x] |

## 3. Dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ADM-13 | Thiếu một trong `username`, `email`, `phoneNumber`, `password`; hoặc chuỗi rỗng | `400` | ★ | [x] |
| ADM-14 | `username` 2 ký tự; 51 ký tự; có khoảng trắng hoặc ký tự lạ | `400` | ★ | [x] |
| ADM-15 | `email` sai định dạng; dài hơn 100 ký tự | `400` | ★ | [x] |
| ADM-16 | `phoneNumber` 8 chữ số; 21 chữ số; có chữ cái | `400` | ★ | [x] |
| ADM-17 | `password` 7 ký tự; 129 ký tự | `400` | ★ | [x] |
| ADM-18 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |
| ADM-19 | Mật khẩu dễ nhận ra gửi kèm `username` sai | `message` của lỗi không chứa mật khẩu | ★ | [x] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Tài khoản `admin` trong seed có hash giả** (`'hashed_password_here'`) nên không đăng nhập được. Đề xuất: test đổi role của một tài khoản mới sang `Admin`, không dùng tài khoản seed.
2. **Chưa có hồ sơ nhân viên sau bước 1.** Tài khoản tạo xong đăng nhập được nhưng chưa có `EMP...` cho tới bước 2. Đề xuất: ghi vào giới hạn, xử lý ở file test của `POST /api/employees`.

## Không test ở Task 7 bước 1

- Admin khoá / mở khoá tài khoản (`PUT /api/admin/accounts/{id}/status`): thuộc phần quản lý tài khoản sau.
- Hai request cùng username chạy song song: có thể chạm ràng buộc `UNIQUE` thay vì `170000`. Ghi nhận, xử lý khi có bài test đồng thời (Task 11).
