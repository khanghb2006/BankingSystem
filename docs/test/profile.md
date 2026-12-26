# Test: hồ sơ khách hàng (Task 6)

Liên quan: [`README.md`](README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../api_contract.md`](../api_contract.md) §Customer · proc `dbo.sp_create_customer_profile`, `dbo.sp_customer_get_profile`, `dbo.sp_customer_update_profile`, `dbo.sp_customer_search`, `dbo.sp_customer_get_summary`, `dbo.sp_account_change_image` · view `vw_CustomerDetails`, `vw_CustomerSummary`.

Mỗi endpoint một nhóm mã: `CUS` (tạo), `PRF` (xem `/me`), `UPD` (sửa `/me`), `SRC` (tìm kiếm), `SUM` (tổng quan), `IMG` (ảnh đại diện). Hồ sơ **nhân viên** (Task 7) nằm ở phần cuối file, mã `EMP`.

**Luật của DTO tạo hồ sơ (`POST /api/customers`):**
- `fullName` bắt buộc, tối đa 100 ký tự; `dob` bắt buộc, đúng dạng `yyyy-MM-dd`, không sau hôm nay.
- `gender` đúng một trong `Male`, `Female`, `Other` (phân biệt hoa thường).
- `citizenId` 9–20 chữ số; `address` bắt buộc, tối đa 255 ký tự; `branchId` bắt buộc, tối đa 10 ký tự.
- **Không có `accountId`**: hồ sơ luôn gắn với chủ token.

**Hành vi của API:**

| Tình huống | HTTP | `error.code` / `domain` |
|---|---|---|
| Không có token hợp lệ | `401` | `401` / `auth` |
| Token không phải `Customer` (tạo, xem, sửa) hoặc không phải `Employee`/`Admin` (tìm kiếm, tổng quan) | `403` | `403` / `auth` |
| Tạo: tài khoản đã có hồ sơ | `409` | `72003` / `customer` |
| Tạo: CCCD đã thuộc hồ sơ khác | `409` | `72005` / `customer` |
| Tạo: tài khoản không còn `Active` | `409` | `72002` / `customer` |
| Tạo: chi nhánh không tồn tại | `404` (message chứa `Invalid`) | `72004` / `customer` |
| Xem, sửa: chưa có hồ sơ | `404` | `404` / `customer` (xem), `76003` / `customer` (sửa) |
| Sửa: không gửi trường nào | `409` | `76004` / `customer` |
| Tổng quan: `customerId` không tồn tại | `404` (message chứa `Invalid`) | `74000` / `customer` |
| Tìm kiếm: không gửi tiêu chí nào | `400` | `400` / `validation` |
| Dữ liệu sai định dạng | `400` | `400` / `validation` |
| Thành công | `200` | — |

**Điểm cốt lõi:** hồ sơ luôn thuộc chủ token (không bao giờ lấy `accountId` từ body hay URL); email, số điện thoại, CCCD chỉ ra ngoài dạng đã che; khách hàng không gọi được các thao tác dành cho nhân viên.

**Tiền điều kiện:** mỗi test tự tạo tài khoản mới, kích hoạt và đăng nhập. Mỗi test sinh CCCD ngẫu nhiên vì DB giữ dữ liệu giữa các lần chạy. Ca của nhân viên đổi `role` của tài khoản trong DB rồi **đăng nhập lại** (role nằm trong token).

**Hàm hỗ trợ cần có** (trong `BankingSystem.Tests`):
- tạo tài khoản `Customer` đã kích hoạt và đăng nhập, trả về `accountId` và token;
- đổi `role` và `status` của tài khoản; đếm số hồ sơ `Customer` của một tài khoản;
- gửi body JSON nguyên văn (để thử thiếu field, JSON hỏng).

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 6) | Ca test |
|---|---|
| Khách hàng đã kích hoạt tạo hồ sơ một lần → nhận CIF | CUS-01, CUS-05 |
| Xem và sửa `/api/customers/me` | PRF-01, UPD-01, UPD-03 |
| Đổi ảnh đại diện | IMG-01 |
| Email, số điện thoại, CCCD trả về dạng đã che | CUS-02, PRF-01, SRC-08, SUM-05 |
| Khách hàng gọi tổng quan của khách hàng khác → `403` | SUM-03 |
| Nhân viên tìm theo CCCD hoặc họ tên → thấy kết quả | SRC-01, SRC-02, SRC-10 → SRC-12 |
| Khách hàng gọi tìm kiếm → `403` | SRC-05 |
| Đổi id sang tài nguyên người khác → không ảnh hưởng *(Review Focus 2)* | CUS-11, PRF-05, UPD-10 |

## 1. Tạo hồ sơ thành công — `POST /api/customers`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CUS-01 | Khách hàng Active, body hợp lệ | `200`, `data` có đúng 13 key (`customerId`, `accountId`, `username`, `maskedEmail`, `maskedPhoneNumber`, `fullName`, `dob`, `gender`, `maskedCitizenId`, `address`, `branchId`, `createdAt`, `updatedAt`); `customerId` bắt đầu bằng `CIF`, không còn khoảng trắng; `accountId` đúng chủ token; `dob` dạng `yyyy-MM-dd`; DB có đúng 1 hồ sơ | ★ | [x] |
| CUS-02 | Sau CUS-01, đọc nguyên văn response | CCCD gốc không xuất hiện; `maskedCitizenId` khác CCCD gốc; timestamp không có offset | ★ | [x] |
| CUS-03 | `dob` đúng hôm nay (đối chứng của CUS-15) | `200` | ○ | [x] |
| CUS-04 | Đúng biên: `citizenId` 9 và 20 chữ số; `fullName` 100 ký tự; `address` 255 ký tự | `200` | ○ | [x] |

## 2. Tạo hồ sơ bị từ chối

Mọi ca: DB không có thêm hồ sơ nào cho tài khoản gọi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CUS-05 | Tạo lần thứ hai cùng một tài khoản | `409`, `72003` / `customer`; DB vẫn đúng 1 hồ sơ | ★ | [x] |
| CUS-06 | Tài khoản B dùng CCCD đã thuộc tài khoản A | `409`, `72005` / `customer` | ★ | [x] |
| CUS-07 | `branchId` không tồn tại | `404`, `72004` / `customer` | ○ | [x] |
| CUS-08 | Tài khoản bị chuyển sang `Locked` sau khi đã có token | `409`, `72002` / `customer` | ○ | [x] |
| CUS-09 | Không có header `Authorization` | `401` | ★ | [x] |
| CUS-10 | Token của `Employee` | `403`, đúng envelope, domain `auth` | ★ | [x] |
| CUS-11 | Token của A, body nhét thêm `accountId` của B | `200`; hồ sơ gắn với A; B vẫn không có hồ sơ | ★ | [x] |

## 3. Tạo hồ sơ: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CUS-12 | `fullName` thiếu; rỗng; toàn khoảng trắng | `400` | ★ | [x] |
| CUS-13 | `dob` thiếu; `"not-a-date"`; `"1990-02-30"` | `400` | ★ | [x] |
| CUS-14 | `gender` = `"Robot"`; `"male"` (sai hoa thường); thiếu | `400` | ★ | [x] |
| CUS-15 | `dob` là ngày mai | `400` | ★ | [x] |
| CUS-16 | `citizenId` 8 chữ số; 21 chữ số; có chữ cái; thiếu | `400` | ★ | [x] |
| CUS-17 | Quá dài: `fullName` 101, `address` 256, `branchId` 11 ký tự | `400` | ○ | [x] |
| CUS-18 | `address` hoặc `branchId` rỗng hoặc thiếu | `400` | ○ | [x] |
| CUS-19 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |

## 4. Xem hồ sơ — `GET /api/customers/me`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| PRF-01 | Khách hàng đã có hồ sơ | `200`, cùng 13 key như CUS-01, dữ liệu khớp lúc tạo; không có email, số điện thoại, CCCD gốc | ★ | [x] |
| PRF-02 | Khách hàng chưa tạo hồ sơ | `404`, domain `customer` | ★ | [x] |
| PRF-03 | Không token | `401` | ★ | [x] |
| PRF-04 | Token `Employee` | `403` | ★ | [x] |
| PRF-05 | Hai khách hàng, mỗi người gọi bằng token của mình | Mỗi người chỉ thấy hồ sơ của mình | ★ | [x] |

## 5. Sửa hồ sơ — `PUT /api/customers/me`

Trường tuỳ chọn: `fullName`, `dob`, `gender`, `address`. Không gửi = giữ nguyên.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| UPD-01 | Chỉ gửi `address` mới | `200`; `address` đổi, các trường khác giữ nguyên, `updatedAt` mới hơn | ★ | [x] |
| UPD-02 | Gửi đủ bốn trường | `200`, cả bốn đổi | ○ | [x] |
| UPD-03 | Sau UPD-01, `GET /me` | Thấy giá trị mới | ★ | [x] |
| UPD-04 | Body `{}` | `409`, `76004` / `customer` | ○ | [x] |
| UPD-05 | Chưa có hồ sơ | `404`, `76003` / `customer` | ★ | [x] |
| UPD-06 | Body nhét `citizenId`, `branchId`, `customerId`, `accountId` | `200`, bốn giá trị này **không đổi** (đọc lại từ DB) | ★ | [x] |
| UPD-07 | `gender` sai; `dob` ngày mai; `fullName` rỗng; `address` 256 ký tự | `400`, domain `validation`; dữ liệu không đổi | ★ | [x] |
| UPD-08 | Không token | `401` | ★ | [x] |
| UPD-09 | Token `Employee` | `403` | ★ | [x] |
| UPD-10 | A sửa hồ sơ của mình | Hồ sơ của B không đổi | ★ | [x] |

## 6. Tìm khách hàng — `GET /api/customers?citizenId=&fullName=`

Dữ liệu: test tạo khách hàng có `fullName` chứa chuỗi ngẫu nhiên để tìm. Query nhận thêm `page` (mặc định `0`) và `size` (mặc định `20`, tối đa `100`); tổng số kết quả nằm ở header `X-Total-Count`. Vai trò được phép: `Employee`, `Admin`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| SRC-01 | `Employee` tìm theo `citizenId` đúng | `200`, đúng 1 kết quả, `customerId` khớp | ★ | [ ] |
| SRC-02 | `Employee` tìm theo một phần `fullName` | `200`, có khách hàng vừa tạo | ★ | [ ] |
| SRC-03 | Tiêu chí không khớp ai | `200`, `data` là mảng rỗng | ○ | [ ] |
| SRC-04 | Không gửi tiêu chí nào | `400`, domain `validation` | ○ | [ ] |
| SRC-05 | Token `Customer` | `403` | ★ | [ ] |
| SRC-06 | Không token | `401` | ★ | [ ] |
| SRC-07 | Token `Admin` | `200` | ○ | [ ] |
| SRC-08 | Mỗi kết quả | Đúng các key `customerId`, `fullName`, `maskedEmail`, `maskedPhoneNumber`, `branchId`, `createdAt`, `status`; không có CCCD, email, số điện thoại gốc | ★ | [ ] |
| SRC-09 | `fullName` = `%` | ⚠ Trả mọi khách hàng (proc không escape ký tự `LIKE`, xem "Cần chốt" 4) | ◇ | [ ] |
| SRC-10 | `citizenId` chỉ là 5 chữ số đầu của CCCD có thật | `200`, `data` rỗng (CCCD khớp chính xác, không khớp một phần) | ○ | [ ] |
| SRC-11 | Gửi cả `citizenId` và `fullName` của cùng một khách hàng; rồi `citizenId` của A với `fullName` của B | Ca đầu `200`, đúng 1 kết quả; ca sau `200`, `data` rỗng (hai tiêu chí là AND) | ○ | [ ] |
| SRC-12 | `fullName` viết thường hoàn toàn so với tên đã tạo | `200`, vẫn thấy khách hàng (không phân biệt hoa thường) | ○ | [ ] |
| SRC-13 | `fullName=` rỗng; `fullName=   ` toàn khoảng trắng; không có `citizenId` | `400`, domain `validation` (coi như không gửi tiêu chí, xem "Cần chốt" 3) | ★ | [ ] |
| SRC-14 | Tạo 3 khách hàng cùng tiền tố tên ngẫu nhiên; tìm theo tiền tố đó với `size=2` | `page=0` có 2 kết quả, `page=1` có 1 kết quả, `page=2` rỗng; header `X-Total-Count` luôn là `3` | ○ | [ ] |
| SRC-15 | Kết quả được sắp theo `fullName` tăng dần (do proc `ORDER BY`) | Thứ tự trong `data` đúng theo tên | ◇ | [ ] |

## 7. Tổng quan khách hàng — `GET /api/customers/{customerId}/summary`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| SUM-01 | `Employee` gọi với CIF có thật | `200`, các key `customerId`, `fullName`, `maskedEmail`, `maskedPhoneNumber`, `numberOfBankingAccounts`, `numberOfCards`; khách mới có hai số đếm bằng `0` | ★ | [ ] |
| SUM-02 | `customerId` không tồn tại | `404`, `74000` / `customer` | ★ | [ ] |
| SUM-03 | Token `Customer` gọi (của người khác, và của chính mình) | `403` | ★ | [ ] |
| SUM-04 | Không token | `401` | ★ | [ ] |
| SUM-05 | Đọc nguyên văn response | Email và số điện thoại gốc không xuất hiện | ★ | [ ] |

## 8. Ảnh đại diện — `PUT /api/auth/me/image`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| IMG-01 | Tài khoản Active, `imageUrl` là URL `https` hợp lệ | `200`, `data` có đúng `accountId`, `imageUrl`, `updatedAt`; `accountId` đúng chủ token | ★ | [ ] |
| IMG-02 | Không token | `401` | ★ | [ ] |
| IMG-03 | `imageUrl` thiếu; rỗng; dài hơn 2048 ký tự; không phải `http`/`https` (`javascript:alert(1)`) | `400`, domain `validation` | ★ | [ ] |
| IMG-04 | Token `Employee` | `200` (mọi vai trò đều có ảnh) | ○ | [ ] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Xem hồ sơ khi chưa có.** `sp_customer_get_profile` không ném lỗi, chỉ trả 0 dòng. Đề xuất: service ném `ApiException` `404` / `customer` (PRF-02).
2. **Sửa không gửi trường nào.** Proc ném `76004` nên ra `409`; về nghĩa `400` hợp lý hơn. Đề xuất: giữ `409` theo proc, không thêm code (UPD-04).
3. **Tìm kiếm không có tiêu chí.** Proc ném `75000` (`409`), nhưng đây là lỗi đầu vào. Đề xuất: service chặn trước, trả `400` (SRC-04).
4. **`fullName` chứa `%` hoặc `_`** được hiểu là ký tự đại diện của `LIKE`. Hệ quả: khách hàng gõ `%` ra toàn bộ danh sách (nhân viên mới gọi được nên rủi ro thấp). Đề xuất: ghi vào giới hạn, không sửa proc (SRC-09).
5. **Tổng quan chỉ dành cho nhân viên.** Contract ghi `E, A`; proc có mô tả "dashboard của khách hàng" nhưng không dùng cho khách. Đề xuất: theo contract, khách hàng gọi là `403` kể cả của chính mình (SUM-03).
6. **`imageUrl` chỉ nhận `http`/`https`.** Ứng dụng chỉ lưu đường dẫn, nhưng client sẽ gắn nó vào `<img>`; chặn scheme lạ ngay từ API (IMG-03).

## Không test ở Task 6

- Hai request tạo hồ sơ chạy song song cho cùng một tài khoản: có thể chạm ràng buộc `UQ_Customer_Account` thay vì `72003`. Ghi nhận, xử lý khi có bài test đồng thời (Task 11).
- Chuyển chi nhánh cho khách hàng (`sp_customer_assign_branch`): dời sang Task 7.
- `GET /api/customers/statistics`: thuộc Task 20.
- Phân trang kết quả tìm kiếm chỉ test ở mức cơ bản (SRC-14). `Pagination.Slice` đã được dùng cho `/api/branches`, không test lại các biên `page` âm hay `size` lớn.


---

# Test: hồ sơ nhân viên (Task 7, bước 2)

Liên quan: [`admin_employee.md`](admin_employee.md) (bước 1: tạo tài khoản) · [`../api_contract.md`](../api_contract.md) §Employee · proc `dbo.sp_employee_create_profile` · view `vw_EmployeeDetails` · DTO `CreateEmployeeRequestDto`, `EmployeeResponseDto`.

Mã ca: `EMP-xx`. Phần này mới có `POST /api/employees`; `GET/PUT /me`, đổi chức vụ / trạng thái / chi nhánh và tìm kiếm thêm vào đây khi làm tới.

**Luật của DTO tạo hồ sơ (`POST /api/employees`):**
- `accountId` ≥ 1. **Nằm trong body** vì Admin tạo hồ sơ cho người khác, token không cung cấp được.
- `branchId` bắt buộc, tối đa 10 ký tự; `fullName` bắt buộc, tối đa 100 ký tự; `address` bắt buộc, tối đa 255 ký tự.
- `dob` bắt buộc, đúng dạng `yyyy-MM-dd`, không sau hôm nay.
- `gender` đúng một trong `Male`, `Female`, `Other` (phân biệt hoa thường).
- `citizenId` 9–20 chữ số.
- `position` đúng một trong `Manager`, `Teller`, `Loan Officer`, `Customer Service` (phân biệt hoa thường).

**Hành vi của API:**

| Tình huống | HTTP | `error.code` / `domain` |
|---|---|---|
| Không có token hợp lệ | `401` | `401` / `auth` |
| Token không phải `Admin` | `403` | `403` / `auth` |
| Tài khoản đã có hồ sơ nhân viên | `409` | `82003` / `employee` |
| `accountId` không tồn tại | `404` (message chứa `Invalid`) | `82000` / `employee` |
| Tài khoản không phải `Employee` | `404` (message chứa `Invalid`) | `82001` / `employee` |
| Tài khoản không còn `Active` | `404` (message chứa `Invalid`) | `82002` / `employee` |
| Chi nhánh không tồn tại | `404` (message chứa `Invalid`) | `82004` / `employee` |
| CCCD đã thuộc nhân viên khác | `409` | `82005` / `employee` |
| Dữ liệu sai định dạng | `400` | `400` / `validation` |
| Thành công | `200` | — |

**Điểm cốt lõi:** chỉ `Admin` tạo được hồ sơ; hồ sơ gắn với `accountId` trong body (không phải với Admin gọi); mỗi tài khoản một hồ sơ; email, số điện thoại, CCCD chỉ ra ngoài dạng đã che.

**Tiền điều kiện:** mỗi test lấy token `Admin` (tạo tài khoản mới, đổi `role` sang `Admin`, đăng nhập sau khi đổi). Tài khoản nhân viên được tạo bằng `POST /api/admin/employee-accounts` rồi mới gọi `POST /api/employees`. Mỗi test sinh CCCD ngẫu nhiên vì DB giữ dữ liệu giữa các lần chạy. Chi nhánh dùng `BR00000001` có sẵn trong seed.

**Hàm hỗ trợ cần có** (trong `BankingSystem.Tests`):
- lấy token `Admin`; tạo tài khoản nhân viên qua API và trả về `accountId`, username, mật khẩu (đã có `CreateAccountAsync`, `SetAccountRoleAsync`, `LoginForTokenAsync`);
- đếm số hồ sơ `Employee` của một tài khoản (**chưa có**, thêm `CountEmployeeProfilesAsync` vào `TestDatabase`); đổi `status` tài khoản (đã có `SetAccountStatusAsync`);
- gửi body JSON nguyên văn (để thử thiếu field, JSON hỏng).

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 7) | Ca test |
|---|---|
| Admin tạo tài khoản + hồ sơ nhân viên → nhân viên đăng nhập được với vai trò `Employee` | EMP-01, EMP-03 |
| Khách hàng hoặc nhân viên gọi các thao tác quản lý → `403` | EMP-14, EMP-15 |

## 9. Tạo hồ sơ nhân viên thành công — `POST /api/employees`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EMP-01 | Token `Admin`, `accountId` của tài khoản `Employee` Active chưa có hồ sơ, body hợp lệ | `200`, `data` có đủ 15 key (`employeeId`, `accountId`, `username`, `maskedEmail`, `maskedPhone`, `maskedCitizenId`, `fullName`, `gender`, `dob`, `branchId`, `position`, `hiredAt`, `status`, `createdAt`, `updatedAt`); `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `accountId` đúng body; `status = "Active"`; `position` đúng body; `dob` dạng `yyyy-MM-dd`; DB có đúng 1 hồ sơ | ★ | [ ] |
| EMP-02 | Sau EMP-01, đọc nguyên văn response | CCCD, email, số điện thoại gốc không xuất hiện; `maskedCitizenId` khác CCCD gốc; `hiredAt`, `createdAt` không có offset | ★ | [ ] |
| EMP-03 | Luồng đủ hai bước: tạo tài khoản rồi tạo hồ sơ, sau đó nhân viên đăng nhập | Đăng nhập `200`, `data.account.role = "Employee"` | ★ | [ ] |
| EMP-04 | Lần lượt cả bốn `position` hợp lệ | `200`, `data.position` đúng giá trị gửi | ○ | [ ] |
| EMP-05 | Đúng biên: `citizenId` 9 và 20 chữ số; `fullName` 100 ký tự; `address` 255 ký tự; `dob` đúng hôm nay | `200` | ○ | [ ] |
| EMP-06 | Tạo hai nhân viên liên tiếp | Hai `employeeId` khác nhau, cùng dạng `EMP` + 7 số | ○ | [ ] |

## 10. Tạo hồ sơ nhân viên bị từ chối

Mọi ca (trừ khi ghi khác): DB không có thêm hồ sơ nào cho `accountId` đã gửi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EMP-07 | Tạo lần thứ hai cùng một `accountId` | `409`, `82003` / `employee`; DB vẫn đúng 1 hồ sơ | ★ | [ ] |
| EMP-08 | Tài khoản B dùng CCCD đã thuộc nhân viên A | `409`, `82005` / `employee` | ★ | [ ] |
| EMP-09 | `branchId` không tồn tại | `404`, `82004` / `employee` | ○ | [ ] |
| EMP-10 | `accountId` không tồn tại | `404`, `82000` / `employee` | ★ | [ ] |
| EMP-11 | `accountId` của tài khoản `Customer` | `404`, `82001` / `employee`; không có hồ sơ nhân viên nào được tạo | ★ | [ ] |
| EMP-12 | Tài khoản nhân viên bị chuyển sang `Locked` trước khi tạo hồ sơ | `404`, `82002` / `employee` | ○ | [ ] |
| EMP-13 | Không có header `Authorization` | `401` | ★ | [ ] |
| EMP-14 | Token `Customer` | `403`, đúng envelope, domain `auth` | ★ | [ ] |
| EMP-15 | Token `Employee` (kể cả nhân viên vừa được tạo hồ sơ) | `403`, domain `auth` | ★ | [ ] |
| EMP-16 | Token bị sửa | `401` | ○ | [ ] |

## 11. Tạo hồ sơ nhân viên: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, DB không có hồ sơ mới.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EMP-17 | Thiếu `accountId`; `accountId` = 0 hoặc âm | `400` | ★ | [ ] |
| EMP-18 | Thiếu hoặc rỗng từng trường `branchId`, `fullName`, `dob`, `gender`, `citizenId`, `address`, `position` | `400` | ★ | [ ] |
| EMP-19 | Quá dài: `branchId` 11 ký tự; `fullName` 101; `address` 256 | `400` | ★ | [ ] |
| EMP-20 | `gender` sai (`male`, `Unknown`); `position` sai (`teller`, `Director`) | `400` | ★ | [ ] |
| EMP-21 | `citizenId` 8 chữ số; 21 chữ số; có chữ cái | `400` | ★ | [ ] |
| EMP-22 | `dob` ngày mai; `dob` sai định dạng (`25/12/2000`) | `400` | ★ | [ ] |
| EMP-23 | Body rỗng; JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [ ] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Đã chốt: CCCD trùng ra `409`.** Message của `82005` trong `sp_employee_create_profile` đổi từ `Invalid citizen ID.` thành `Citizen ID already exists.` để không bị bộ xử lý lỗi hiểu nhầm thành `404` (chữ `Invalid`). Cần chạy lại `deploy.ps1 -Seed` để áp dụng.
2. **Các lỗi tài khoản (`82000`, `82001`, `82002`) đều ra `404`** vì message bắt đầu bằng `Invalid`, kể cả khi tài khoản tồn tại nhưng sai role hoặc bị khoá. Đề xuất: giữ nguyên, test theo hành vi hiện tại.
3. **Chưa có endpoint xem hồ sơ nhân viên** (`GET /api/employees/me` làm ở phần sau), nên các ca kiểm "DB có đúng 1 hồ sơ" đọc thẳng bảng `Employee` qua `CountEmployeeProfilesAsync`.

## Không test ở phần này

- Xem và sửa hồ sơ của chính mình, đổi chức vụ / trạng thái / chi nhánh, tìm kiếm nhân viên, chuyển chi nhánh cho khách hàng: các phần sau của Task 7.
- Hai request tạo hồ sơ cho cùng một `accountId` chạy song song: có thể chạm ràng buộc `UNIQUE` thay vì `82003`. Ghi nhận, xử lý ở Task 11.
