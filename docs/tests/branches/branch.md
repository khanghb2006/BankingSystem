# Test: quản trị chi nhánh (Task 8)

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../api/api_contract.md`](../../api/api_contract.md) §Branch · spec [`branches/02`](../../../spec/branches/02-branch-create.md) · proc `dbo.sp_branch_create` · view `vw_Branch`.

Nhóm mã: `BCR` (mở chi nhánh).

**Luật của DTO (`POST /api/branches`):** `branchName` và `address` bắt buộc, tối đa 100 ký tự; `phoneNumber` bắt buộc, 9–20 chữ số. `branchId` và `status` do proc đặt.

**Tiền điều kiện:** mỗi test tự tạo tài khoản, đổi `role` rồi đăng nhập lại. Tên chi nhánh chứa chuỗi ngẫu nhiên để tìm lại được; ca bị từ chối mà body còn tên hợp lệ thì kiểm không có chi nhánh nào mang tên đó.

## Ánh xạ tiêu chí nghiệm thu → ca test

| Tiêu chí | Ca test |
|---|---|
| Admin mở chi nhánh → `201`, có trong danh sách công khai | BCR-01, BCR-02 |
| Khách hay nhân viên gọi → `403` | BCR-08 |
| Thiếu tên, địa chỉ, số điện thoại → `400` | BCR-10 → BCR-12 |

## 1. Mở chi nhánh — `POST /api/branches`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| BCR-01 | `Admin`, body hợp lệ | `201`; `data` đúng 7 key (`branchId`, `branchName`, `address`, `phoneNumber`, `createdAt`, `updatedAt`, `status`); `branchId` bắt đầu bằng `BR`, đã trim; `status` = `Active`; `updatedAt` bằng `createdAt` (cột có `DEFAULT GETDATE()`); không có offset | ★ | [x] |
| BCR-02 | Sau khi tạo, khách vãng lai xem danh sách và chi tiết | Thấy chi nhánh vừa tạo | ★ | [x] |
| BCR-03 | Tạo hai lần cùng một body | Cả hai `201`, hai `branchId` khác nhau (proc không cấm trùng tên) | ◇ | [x] |
| BCR-04 | Body nhét thêm `branchId`, `status` = `Closed` | `201`; id do proc sinh, `status` = `Active` | ★ | [x] |
| BCR-05 | Đúng biên: tên 100, địa chỉ 100 ký tự; số điện thoại 9 và 20 chữ số | `201`, không bị cắt | ○ | [x] |
| BCR-06 | Tên và địa chỉ có dấu tiếng Việt | `201`, giữ nguyên dấu | ○ | [x] |
| BCR-07 | Không token; token bị sửa chữ ký | `401`; không tạo | ★ | [x] |
| BCR-08 | Token `Customer`; token `Employee` | `403` / `auth`; không tạo | ★ | [x] |

## 2. Dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| BCR-10 | `branchName` thiếu, rỗng, toàn khoảng trắng | `400` | ★ | [x] |
| BCR-11 | `address` thiếu, rỗng, toàn khoảng trắng | `400`; không tạo | ★ | [x] |
| BCR-12 | `phoneNumber` thiếu, rỗng | `400`; không tạo | ★ | [x] |
| BCR-13 | `phoneNumber` 8 chữ số, 21 chữ số, có chữ cái | `400`; không tạo | ○ | [x] |
| BCR-14 | `branchName` hoặc `address` 101 ký tự | `400`; không tạo (không cắt ngầm) | ○ | [x] |
| BCR-15 | Body rỗng; JSON hỏng | `400`, không phải `500` | ○ | [x] |

## Không test

- Mã `51000`–`51002` của proc: DTO chặn trước nên không tới được qua API. `51003` không tạo được tình huống.
