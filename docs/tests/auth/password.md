# Test: `POST /api/auth/password/change` và `POST /api/auth/password/reset`

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../guides/security.md`](../../guides/security.md) · proc `dbo.sp_account_change_password`, `dbo.sp_account_reset_password` · DTO `ChangePasswordRequestDto`, `ResetPasswordRequestDto`.

**Luật của DTO:**
- Đổi: `oldPassword` bắt buộc, tối đa 128 ký tự; `newPassword` bắt buộc, 8–128 ký tự.
- Đặt lại: `accountId` ≥ 1; `otpCode` đúng 6 chữ số (mã đã verify); `newPassword` bắt buộc, 8–128 ký tự.

**Hành vi của API:**

| Tình huống | HTTP | `error.code` / `domain` |
|---|---|---|
| Đổi: không có token hợp lệ | `401` | `401` / `auth` |
| Đổi: sai mật khẩu cũ | `409` | `409` / `account` |
| Đổi: mật khẩu mới trùng mật khẩu cũ | `409` | `409` / `account` |
| Đặt lại: chưa verify OTP `PasswordReset`, gửi sai mã, hoặc mã đã hết hạn | `409` | `150010` / `account` |
| Đặt lại: tài khoản `Disabled` | `409` | `150015` / `account` |
| Đặt lại: tài khoản không tồn tại | `404` (message chứa `Invalid`) | `150000` / `account` |
| Dữ liệu sai định dạng | `400` | `400` / `validation` |
| Thành công | `200` | — |

**Điểm cốt lõi:** đổi mật khẩu chỉ tác động lên chủ token; đặt lại chỉ được phép khi gửi kèm đúng mã OTP đã verify cho đúng mục đích, và mỗi lần verify chỉ dùng được một lần.

**Tiền điều kiện:** mỗi test tự tạo tài khoản mới và kích hoạt. Ca đổi mật khẩu đăng nhập trước để lấy token. Ca đặt lại đi theo luồng `otp` (`PasswordReset`) → `otp/verify` → `password/reset`.

**Hàm hỗ trợ cần có** (trong `BankingSystem.Tests`):
- đăng ký và kích hoạt một tài khoản, trả về `accountId` và `username`;
- đăng nhập, trả về token;
- đọc mã OTP mới nhất chưa verify; ép `expired_at` của OTP về quá khứ;
- đọc `password_hash`; sửa `status` của tài khoản.

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 5) | Ca test |
|---|---|
| Đổi với mật khẩu cũ sai → bị từ chối | CHG-05, CHG-06 |
| Đổi thành công → mật khẩu cũ không đăng nhập được, mới đăng nhập được | CHG-02 |
| Đặt lại sau khi verify OTP `PasswordReset` → đăng nhập được bằng mật khẩu mới | RST-01, RST-02 |
| Đặt lại khi chưa verify OTP → bị từ chối | RST-04, RST-05 |

## 1. Đổi mật khẩu thành công

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CHG-01 | Token hợp lệ, đúng mật khẩu cũ, mật khẩu mới hợp lệ | `200`, `success: true`, `data.accountId` đúng chủ token, có `data.updatedAt` (không offset); body không có key nào chứa `password` hay `hash` | ★ | [x] |
| CHG-02 | Sau CHG-01, đăng nhập bằng mật khẩu cũ rồi mật khẩu mới | Cũ → `401`; mới → `200` | ★ | [x] |
| CHG-03 | Sau CHG-01, đọc `password_hash` | Khác hash trước đó và khác mật khẩu gốc | ★ | [x] |
| CHG-04 | Sau CHG-01, gọi `GET /api/auth/me` bằng token cũ | ⚠ `200` (JWT không thu hồi được, xem "Cần chốt" 1) | ◇ | [ ] |

## 2. Đổi mật khẩu bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CHG-05 | Sai mật khẩu cũ | `409`, domain `account`; hash trong DB không đổi | ★ | [x] |
| CHG-06 | Mật khẩu cũ đúng nhưng khác hoa thường | `409` | ○ | [x] |
| CHG-07 | Mật khẩu mới trùng mật khẩu cũ | `409`, domain `account`; hash không đổi | ★ | [x] |
| CHG-08 | Không có header `Authorization` | `401`, đúng envelope | ★ | [x] |
| CHG-09 | Token bị sửa hoặc đã hết hạn | `401`; hash không đổi | ○ | [x] |
| CHG-10 | Token ký đúng nhưng `sub` là tài khoản không tồn tại | `401` | ◇ | [ ] |
| CHG-11 | Token của A, body nhét thêm `accountId` của B | `200`; chỉ mật khẩu của A đổi, B vẫn đăng nhập bằng mật khẩu cũ | ★ | [x] |
| CHG-12 | Tài khoản bị chuyển sang `Locked` / `Disabled` sau khi đã có token | ⚠ Code hiện tại trả `200` (xem "Cần chốt" 2) | ◇ | [ ] |

## 3. Đổi mật khẩu: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, hash không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CHG-13 | Thiếu `oldPassword`; thiếu `newPassword`; chuỗi rỗng | `400` | ★ | [x] |
| CHG-14 | `newPassword` 7 ký tự; 129 ký tự (đối chứng: 8 và 128 ký tự → `200`) | `400` | ★ | [x] |
| CHG-15 | `oldPassword` 129 ký tự | `400` | ○ | [x] |
| CHG-16 | `newPassword` toàn khoảng trắng | `400` | ○ | [x] |
| CHG-17 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |
| CHG-18 | Mật khẩu dễ nhận ra gửi kèm trường còn lại sai | `message` không chứa mật khẩu | ★ | [x] |

## 4. Đặt lại mật khẩu thành công

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| RST-01 | Đã verify OTP `PasswordReset`, gửi mã đó và mật khẩu mới hợp lệ, không token | `200`, `data.accountId` đúng, có `data.updatedAt`; body không có key nào chứa `password` hay `hash` | ★ | [x] |
| RST-02 | Sau RST-01, đăng nhập bằng mật khẩu cũ rồi mật khẩu mới | Cũ → `401`; mới → `200` | ★ | [x] |
| RST-03 | Sau RST-01, đọc `password_hash` | Khác hash cũ và khác mật khẩu gốc | ★ | [x] |

## 5. Đặt lại mật khẩu bị từ chối

Mọi ca: hash trong DB không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| RST-04 | Chưa xin OTP, gửi một mã bất kỳ | `409`, `error.code = 150010` | ★ | [x] |
| RST-05 | Đã xin OTP nhưng chưa verify, gửi đúng mã | `409`, `150010` | ★ | [x] |
| RST-06 | Verify sai mã rồi đặt lại | Verify → `422`; đặt lại → `409` | ○ | [x] |
| RST-07 | Verify đúng nhưng OTP đã hết hạn (test ép `expired_at`) | `409`, `150010` | ★ | [x] |
| RST-08 | Chỉ có OTP `Register` đã verify (chưa kích hoạt) | `409`, `150010` | ★ | [x] |
| RST-09 | Đặt lại lần thứ hai bằng cùng lần verify | `409`, `150010` (OTP đã bị xoá) | ★ | [x] |
| RST-10 | A đã verify, gửi mã của A kèm `accountId` của B | `409`; mật khẩu B không đổi | ★ | [x] |
| RST-11 | Tài khoản `Disabled`, đã verify OTP | `409`, `150015` | ○ | [x] |
| RST-12 | `accountId` không tồn tại | `404`, `150000` | ○ | [x] |
| RST-13 | Tài khoản `Locked` hoặc `Pending`, đã verify OTP | ⚠ `200`, `status` giữ nguyên, đăng nhập vẫn `403` (xem "Cần chốt" 2) | ◇ | [ ] |
| RST-14 | Mật khẩu mới trùng mật khẩu hiện tại | ⚠ `200` (proc so hai hash có salt nên không phát hiện được) | ◇ | [ ] |
| RST-18 | Chủ tài khoản đã verify, người khác gửi `accountId` đó với mã sai | `409`, `150010` (ca chặn lỗ hổng chiếm tài khoản) | ★ | [x] |

## 6. Đặt lại mật khẩu: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| RST-15 | Thiếu `accountId`; `accountId` = 0 hoặc âm | `400` | ★ | [x] |
| RST-16 | Thiếu `newPassword`; rỗng; 7 ký tự; 129 ký tự | `400`; OTP đã verify vẫn còn, gọi lại cho đúng → `200` | ★ | [x] |
| RST-17 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |
| RST-19 | Thiếu `otpCode`; 5 chữ số; có chữ cái | `400` | ★ | [x] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Token cũ sau khi đổi / đặt lại mật khẩu vẫn dùng được** đến khi hết hạn (60 phút). Đề xuất: chấp nhận, ghi vào giới hạn.
2. **Trạng thái tài khoản.** `sp_account_change_password` không kiểm `status`; `sp_account_reset_password` chỉ chặn `Disabled`. Đề xuất: giữ nguyên proc, test theo hành vi hiện tại.
3. **Đã chốt (2026-12-14): `password/reset` bắt gửi kèm mã đã verify.** Nếu chỉ có `accountId`, người lạ đoán được id có thể đặt mật khẩu trong lúc OTP của chủ tài khoản còn hạn. `sp_account_reset_password` nhận thêm `@otp_code`.
4. **Người quên mật khẩu không biết `accountId`.** `POST /api/auth/otp` chỉ nhận `accountId`, trong khi `api_contract.md` mô tả màn ForgotPassword nhập email / username. Đề xuất: ghi vào giới hạn, không mở rộng ở Task 5.

## Không test ở Task 5

- Dò mật khẩu cũ hoặc mã OTP bằng cách thử liên tục: **Task 21**.
- Thu hồi phiên đăng nhập sau khi đổi mật khẩu: chưa có trong PLAN.
