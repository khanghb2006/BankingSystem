# Module: Xác thực (Auth)

**Feature:** `BankingSystem.Api/Features/Auth/`. Mỗi spec dưới đây là **một commit** với mục đích riêng, kèm danh sách file được đụng và không được sửa. Làm theo thứ tự số; spec sau phụ thuộc spec trước.

| Spec | Việc | Task | Trạng thái | Phụ thuộc |
|---|---|---|---|---|
| [01-register](01-register.md) | Đăng ký tài khoản | 3 | Xong | — |
| [02-otp-request](02-otp-request.md) | Xin mã OTP | 3 | Xong | 01 |
| [03-otp-verify](03-otp-verify.md) | Xác minh mã OTP | 3 | Xong | 02 |
| [04-activate](04-activate.md) | Kích hoạt tài khoản | 3 | Xong | 03 |
| [05-login](05-login.md) | Đăng nhập và cấp JWT | 4 | Xong | 04 |
| [06-jwt-current-user](06-jwt-current-user.md) | Xác thực JWT và người gọi hiện tại | 4 | Xong | 05 |
| [07-change-password](07-change-password.md) | Đổi mật khẩu | 5 | Xong | 06 |
| [08-reset-password](08-reset-password.md) | Đặt lại mật khẩu bằng OTP | 5 | Xong | 03, 07 |
| [09-change-avatar](09-change-avatar.md) | Đổi ảnh đại diện (lưu URL) | 6 | Xong | 06 |
| [10-admin-employee-account](10-admin-employee-account.md) | Admin tạo tài khoản đăng nhập cho nhân viên | 7 | Xong | 06 |

Contract chung: [`docs/api/api_contract.md`](../../docs/api/api_contract.md). Ca test: [`docs/tests/`](../../docs/tests/README.md).
