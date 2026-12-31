# Test: tài khoản ngân hàng (Task 9)

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../api/api_contract.md`](../../api/api_contract.md) §Banking Account · spec [`accounts/01`](../../../spec/accounts/01-open-account.md) · proc `dbo.sp_bank_account_create` · view `vw_BankAccountDetails`.

Nhóm mã: `OPN` (mở tài khoản).

**Luật của DTO (`POST /api/banking-accounts`):** `accountType` là một trong `Savings`, `Checking`, `Business`; `currency` là một trong `USD`, `EUR`, `GBP`, `JPY`, `VND` (phân biệt hoa thường). **Không có `customerId`**: tài khoản luôn thuộc hồ sơ của chủ token.

**Tiền điều kiện:** mỗi test tự tạo tài khoản đăng nhập và hồ sơ khách hàng qua API. Ca bị từ chối phải kiểm không có tài khoản ngân hàng nào được tạo (đếm trong DB).

## Ánh xạ tiêu chí nghiệm thu → ca test

| Tiêu chí | Ca test |
|---|---|
| Mở tài khoản → `Active`, số dư `"0.00"`, số tài khoản 20 chữ số | OPN-01 |
| Nhân viên, Admin gọi → `403` | OPN-06 |

## 1. Mở tài khoản — `POST /api/banking-accounts`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| OPN-01 | Khách hàng có hồ sơ, body hợp lệ | `201`; `data` đúng 13 key; `bankAccountNumber` đúng 20 chữ số; `balance`, `availableBalance` là chuỗi `"0.00"`; `status` = `Active`; `closedAt` = `null`; `customerId`, `branchId` theo hồ sơ; id đã trim; `openedAt` không có offset | ★ | [x] |
| OPN-02 | Từng loại tài khoản và từng loại tiền | `201`, trả đúng giá trị đã gửi | ○ | [x] |
| OPN-03 | Cùng một khách mở hai lần | Hai số tài khoản khác nhau | ○ | [x] |
| OPN-04 | Body nhét `customerId` của khách khác, `balance`, `status` | `201`; tài khoản thuộc chủ token, số dư `"0.00"`, `Active`; khách kia không có tài khoản | ★ | [x] |
| OPN-05 | Không token | `401`; không tạo | ★ | [x] |
| OPN-06 | Token `Employee`; token `Admin` | `403` / `auth` | ★ | [x] |
| OPN-07 | Tài khoản `Customer` chưa có hồ sơ | `404`, `404` / `customer` | ★ | [x] |

## 2. Dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, không tạo tài khoản.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| OPN-08 | `accountType` thiếu, rỗng, `savings`, `Gold` | `400` | ★ | [x] |
| OPN-09 | `currency` thiếu, rỗng, `usd`, `BTC` | `400` | ★ | [x] |
| OPN-10 | Body rỗng; JSON hỏng | `400`, không phải `500` | ○ | [x] |

## Không test

- Mã `310000`–`310020` của proc: `customerId` lấy từ hồ sơ và DTO chặn giá trị sai, nên không tới được qua API. `310030` không tạo được tình huống.
- Số tài khoản bắt đầu bằng `0`: proc sinh ngẫu nhiên nên không ép được; OPN-01 kiểm đủ 20 chữ số.
