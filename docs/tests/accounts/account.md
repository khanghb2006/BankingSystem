# Test: tài khoản ngân hàng (Task 9)

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../api/api_contract.md`](../../api/api_contract.md) §Banking Account · spec [`accounts/01`](../../../spec/accounts/01-open-account.md), [`accounts/02`](../../../spec/accounts/02-account-details.md), [`accounts/03`](../../../spec/accounts/03-account-search.md), [`accounts/04`](../../../spec/accounts/04-account-status.md) · proc `dbo.sp_bank_account_create`, `dbo.sp_bank_account_get_details`, `dbo.sp_bank_account_search`, `dbo.sp_bank_account_update_status` · view `vw_BankAccountDetails`, `vw_BankAccountSummary`.

Nhóm mã: `OPN` (mở tài khoản), `DTL` (xem chi tiết), `LST` (tìm và liệt kê), `STS` (đổi trạng thái).

**Luật của DTO (`POST /api/banking-accounts`):** `accountType` là một trong `Savings`, `Checking`, `Business`; `currency` là một trong `USD`, `EUR`, `GBP`, `JPY`, `VND` (phân biệt hoa thường). **Không có `customerId`**: tài khoản luôn thuộc hồ sơ của chủ token.

**Tiền điều kiện:** mỗi test tự tạo tài khoản đăng nhập và hồ sơ khách hàng qua API. Ca bị từ chối phải kiểm không có tài khoản ngân hàng nào được tạo (đếm trong DB).

## Ánh xạ tiêu chí nghiệm thu → ca test

| Tiêu chí | Ca test |
|---|---|
| Mở tài khoản → `Active`, số dư `"0.00"`, số tài khoản 20 chữ số | OPN-01 |
| Nhân viên, Admin gọi → `403` | OPN-06 |
| Chủ tài khoản và nhân viên xem được | DTL-01, DTL-02 |
| Khách khác xem → `403` | DTL-03 |
| Khách hàng chỉ thấy tài khoản của mình trong danh sách | LST-01, LST-02 |
| Nhân viên đóng băng → `Frozen` | STS-01 |
| Khách hàng tự đổi trạng thái → `403` | STS-07 |
| Còn tiền không đóng được; đã đóng không mở lại được | STS-05, STS-06 |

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

## 3. Xem chi tiết — `GET /api/banking-accounts/{id}`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| DTL-01 | Chủ tài khoản xem | `200`; `data` trùng với lúc mở tài khoản | ★ | [x] |
| DTL-02 | `Employee` xem tài khoản của một khách | `200`, đúng tài khoản | ★ | [x] |
| DTL-03 | Khách khác (có hồ sơ) xem | `403` / `auth`; response không chứa số tài khoản | ★ | [x] |
| DTL-04 | Token `Admin` | `403` / `auth` | ★ | [x] |
| DTL-05 | Không token | `401` | ★ | [x] |
| DTL-06 | `id` không tồn tại (`0`, `-1`, rất lớn), khách và nhân viên | `404`, `320000` / `banking_account` | ★ | [x] |
| DTL-07 | `Customer` chưa có hồ sơ xem tài khoản của người khác | `404`, `404` / `customer` | ○ | [x] |
| DTL-08 | `id` không phải số | `404` | ○ | [x] |

## 4. Tìm và liệt kê — `GET /api/banking-accounts?number=&customerId=&type=&status=&page=&size=`

`number` khớp một phần, chỉ gồm chữ số (tối đa 20); `customerId` tối đa 10 ký tự; `type` và `status` đúng chuỗi trong lookup. Kết quả sắp theo số tài khoản và **không có số dư**.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| LST-01 | Khách hàng không gửi tham số nào | `200`; chỉ có tài khoản của mình, đúng 6 key, không có số dư, id đã trim; `X-Total-Count` đúng | ★ | [x] |
| LST-02 | Khách hàng gửi `customerId` hoặc `number` của khách khác | `200`; không lộ tài khoản của khách kia | ★ | [x] |
| LST-03 | Khách hàng có hồ sơ nhưng chưa mở tài khoản | `200`, `[]`, `X-Total-Count` = `0` | ○ | [x] |
| LST-04 | `Customer` chưa có hồ sơ | `404`, `404` / `customer` | ○ | [x] |
| LST-05 | `Employee`, `Admin` tìm theo `customerId` | `200`, đủ tài khoản của khách đó | ★ | [x] |
| LST-06 | `Employee` tìm theo số đầy đủ và theo một phần số | `200`, có tài khoản đó | ★ | [x] |
| LST-07 | Lọc theo `type`, theo `status` | Chỉ trả tài khoản khớp | ○ | [x] |
| LST-08 | `page`, `size`; trang vượt quá số kết quả | Đúng phần của trang, sắp theo số tài khoản; `X-Total-Count` là tổng | ○ | [x] |
| LST-09 | `Employee`, `Admin` không gửi `number` lẫn `customerId` (hoặc gửi rỗng) | `400` / `validation` | ★ | [x] |
| LST-10 | `number` là `%`, chữ, 21 chữ số; `customerId` 11 ký tự; `type`, `status` sai | `400` / `validation` | ★ | [x] |
| LST-11 | Không token | `401` | ★ | [x] |

## 5. Đổi trạng thái — `PUT /api/banking-accounts/{id}/status`

`Employee`, `Admin`. `status` là `Active`, `Frozen` hoặc `Closed`. `Closed` là trạng thái cuối; chỉ đóng khi `balance` và `availableBalance` bằng 0. Ca bị từ chối phải kiểm trạng thái không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| STS-01 | `Employee` đóng băng tài khoản | `200`; `data` đúng 13 key, `status` = `Frozen`, `closedAt` = `null`; đọc lại vẫn `Frozen` | ★ | [x] |
| STS-02 | `Admin` mở lại tài khoản đang `Frozen` | `200`, `Active` | ○ | [x] |
| STS-03 | Đóng tài khoản số dư 0, từ `Active` hoặc `Frozen` | `200`, `Closed`; `closedAt` có giá trị, không có offset | ★ | [x] |
| STS-04 | Đóng băng tài khoản còn tiền | `200`, `Frozen`, số dư giữ nguyên | ○ | [x] |
| STS-05 | Đổi tài khoản đã `Closed` sang `Active`, `Frozen`, `Closed` | `409`, `340030` / `banking_account` | ★ | [x] |
| STS-06 | Đóng tài khoản còn tiền (kể cả khi `availableBalance` = 0) | `409`, `340040` / `banking_account` | ★ | [x] |
| STS-07 | Khách hàng (chủ tài khoản) đổi trạng thái | `403` / `auth` | ★ | [x] |
| STS-08 | Không token | `401` | ★ | [x] |
| STS-09 | `status` thiếu, rỗng, `frozen`, `Locked` | `400` / `validation` | ★ | [x] |
| STS-10 | `id` không tồn tại | `404`, `340000` / `banking_account` | ★ | [x] |

## Không test

- `EnsureOwnedAsync`: chưa endpoint nào gọi trực tiếp; luật sở hữu được kiểm qua DTL-03, còn lại kiểm ở Task 10.
- Mã `330000`–`330020` của proc: service và controller chặn trước nên không tới được qua API.
- Mã `310000`–`310020` của proc: `customerId` lấy từ hồ sơ và DTO chặn giá trị sai, nên không tới được qua API. `310030` không tạo được tình huống.
- Số tài khoản bắt đầu bằng `0`: proc sinh ngẫu nhiên nên không ép được; OPN-01 kiểm đủ 20 chữ số.
