# Test: `POST /api/auth/login` và `GET /api/auth/me`

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../guides/security.md`](../../guides/security.md) · proc `dbo.sp_account_get_credentials`, `dbo.sp_login_history_create` · DTO `LoginRequestDto`.

**Luật của DTO:** `username` bắt buộc, tối đa 50 ký tự; `password` bắt buộc, tối đa 128 ký tự.

**Hành vi của API:**

| Tình huống | HTTP | `error.code` / `domain` | Lịch sử đăng nhập |
|---|---|---|---|
| Username không tồn tại | `401` | `401` / `auth` | Không ghi (không có tài khoản để gắn) |
| Sai mật khẩu | `401` | `401` / `auth` | `Failed` |
| Đúng mật khẩu, tài khoản không `Active` | `403` | `403` / `auth` | `Failed` |
| Đúng mật khẩu, tài khoản `Active` | `200` | — | `Successful` |

**Điểm cốt lõi:** người không biết mật khẩu không được biết username có tồn tại hay không, cũng không được biết trạng thái tài khoản.

**Tiền điều kiện:** mỗi test tự đăng ký tài khoản mới; tuỳ ca mà kích hoạt (register → otp → verify → activate) hoặc để `Pending`.

**Hàm hỗ trợ cần thêm** (trong `BankingSystem.Tests`):
- đọc dòng `LoginHistory` mới nhất của một tài khoản (`login_status`, `ip_address`, `device`);
- đếm số dòng `LoginHistory` của một tài khoản;
- đăng ký và kích hoạt một tài khoản, trả về `accountId` và `username`.

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 4) | Ca test |
|---|---|
| Đúng thông tin + `Active` → `200` + token; lịch sử `Successful` kèm IP và thiết bị | LOG-01, LOG-03 |
| Sai mật khẩu → `401` thông báo chung; lịch sử `Failed` | LOG-06, LOG-07, LOG-08 |
| Tài khoản `Pending` → bị từ chối | LOG-09 |
| `/me` không token → `401`; có token → `200`, không có `password_hash` | ME-01, ME-02 |
| Token hết hạn → `401` | ME-04 |

## 1. Đăng nhập thành công

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| LOG-01 | Tài khoản `Active`, đúng username và mật khẩu | `200`, `success: true`, `data.token` không rỗng, `data.account.username` đúng, `data.account.status = "Active"` | ★ | [ ] |
| LOG-02 | Soi toàn bộ body của LOG-01 | Không chứa mật khẩu, không chứa hash, không có key nào có chữ `password` hay `hash` | ★ | [ ] |
| LOG-03 | Đăng nhập kèm header `User-Agent`, rồi đọc `LoginHistory` | Có dòng `Successful`; `device` đúng bằng `User-Agent`; `ip_address` không rỗng (trong test server là `unknown`) | ★ | [ ] |
| LOG-04 | Giải mã token của LOG-01 | `sub` = `accountId`, có `username`, `role = "Customer"`, đúng `iss` và `aud`; `exp` khoảng 60 phút sau lúc gọi | ★ | [ ] |
| LOG-05 | Không gửi `User-Agent` | `200`; `device = "unknown"` | ○ | [ ] |

## 2. Bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| LOG-06 | Đúng username, sai mật khẩu | `401`, `error.code = 401`, `error.domain = "auth"`, không có token; lịch sử có dòng `Failed` | ★ | [ ] |
| LOG-07 | Username không tồn tại | `401`, cùng code và domain như LOG-06 | ★ | [ ] |
| LOG-08 | So `message` của LOG-06 và LOG-07 | Hai chuỗi giống hệt nhau | ★ | [ ] |
| LOG-09 | Tài khoản `Pending`, đúng mật khẩu | `403`, domain `auth`, không có token; lịch sử `Failed` | ★ | [ ] |
| LOG-10 | Tài khoản `Pending`, sai mật khẩu | `401` như LOG-06 (không lộ trạng thái tài khoản) | ★ | [ ] |
| LOG-11 | Tài khoản bị chuyển sang trạng thái khác `Active` sau khi đã kích hoạt (test sửa `status` trong DB) | `403` | ○ | [ ] |
| LOG-12 | Mật khẩu đúng nhưng khác hoa thường | `401` | ○ | [ ] |
| LOG-13 | Sai mật khẩu 3 lần rồi đúng | 3 lần `401`, lần cuối `200`; lịch sử có 3 `Failed` và 1 `Successful`. Khoá sau nhiều lần sai thuộc Task 21 | ○ | [ ] |

## 3. Dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| LOG-14 | Thiếu `username`; thiếu `password`; chuỗi rỗng | `400` | ★ | [ ] |
| LOG-15 | `username` 51 ký tự | `400` (chặn việc SQL Server âm thầm cắt thành username khác) | ★ | [ ] |
| LOG-16 | `password` 129 ký tự | `400` | ○ | [ ] |
| LOG-17 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [ ] |
| LOG-18 | Mật khẩu dễ nhận ra gửi kèm `username` rỗng | `message` không chứa mật khẩu | ★ | [ ] |

## 4. Tình huống biên và tấn công

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| LOG-19 | `username` là `' OR 1=1 --` | `401`, không bao giờ `200` hay `500` | ★ | [ ] |
| LOG-20 | `User-Agent` dài hơn 100 ký tự | `200`; `device` được cắt còn 100 ký tự | ★ | [ ] |
| LOG-21 | Username khác hoa thường (`Alice` và `alice`) | `200` nếu collation DB không phân biệt hoa thường; `data.account.username` là giá trị lưu trong DB. Xác nhận bằng cách chạy | ◇ | [ ] |
| LOG-22 | Username có khoảng trắng ở cuối | ⚠ SQL Server bỏ qua khoảng trắng cuối khi so sánh nên nhiều khả năng `200`. Chạy để xác nhận rồi chốt | ◇ | [ ] |
| LOG-23 | Đăng nhập hai lần liên tiếp | Cả hai `200`, cả hai token đều dùng được | ○ | [ ] |

## 5. `GET /api/auth/me` (làm ở bước bật xác thực JWT)

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ME-01 | Không có header `Authorization` | `401`, đúng envelope | ★ | [ ] |
| ME-02 | Token hợp lệ từ LOG-01 | `200`, đúng tài khoản, không có `password_hash` | ★ | [ ] |
| ME-03 | Token bị sửa một ký tự ở payload hoặc chữ ký | `401` | ★ | [ ] |
| ME-04 | Token đã hết hạn (test tự ký với `exp` trong quá khứ) | `401` | ★ | [ ] |
| ME-05 | Token ký bằng khoá khác | `401` | ★ | [ ] |
| ME-06 | Token sai `iss` hoặc sai `aud` | `401` | ○ | [ ] |
| ME-07 | Token `alg: none` (không chữ ký) | `401` | ○ | [ ] |
| ME-08 | Header sai dạng: thiếu chữ `Bearer`; chuỗi rác | `401`, không `500` | ○ | [ ] |
| ME-09 | Hai người dùng, mỗi người gọi `/me` bằng token của mình | Mỗi người chỉ thấy hồ sơ của mình | ○ | [ ] |

## Không test ở Task 4

- Chặn sau 5 lần sai và giới hạn tốc độ: **Task 21**.
- Admin khoá tài khoản làm token cũ mất hiệu lực: **Task 19**.
- Xem lịch sử đăng nhập qua API: **Task 19**.
