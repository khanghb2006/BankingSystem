# Test: nhân viên (Task 7)

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`customer.md`](customer.md) · [`../../api/api_contract.md`](../../api/api_contract.md) §Admin, §Employee · proc `dbo.sp_admin_create_employee_account`, `dbo.sp_employee_create_profile`, `dbo.sp_employee_get_profile`, `dbo.sp_employee_update_profile` · view `vw_Account`, `vw_EmployeeDetails` · DTO `RegisterRequestDto`, `AccountResponseDto`, `CreateEmployeeRequestDto`, `UpdateEmployeeRequestDto`, `EmployeeResponseDto`.

Mỗi endpoint một nhóm mã:

| Nhóm | Endpoint | Ai gọi |
|---|---|---|
| `ADM` | `POST /api/admin/employee-accounts` (bước 1: tạo tài khoản đăng nhập) | `Admin` |
| `EMP` | `POST /api/employees` (bước 2: tạo hồ sơ nhân viên) | `Admin` |
| `EPF` | `GET /api/employees/me` (xem hồ sơ của mình) | `Employee` |
| `EUP` | `PUT /api/employees/me` (sửa hồ sơ của mình) | `Employee` |
| `EPO` | `PUT /api/employees/{accountId}/position` (đổi chức vụ) | `Admin` |
| `EST` | `PUT /api/employees/{accountId}/status` (đổi trạng thái làm việc) | `Admin` |
| `EBR` | `PUT /api/employees/{accountId}/branch` (đổi chi nhánh) | `Admin` |
| `ESR` | `GET /api/employees?citizenId=&fullName=&page=&size=` (tìm nhân viên, bản tóm tắt) | `Admin` |

## Điểm cốt lõi của cả file

- Chỉ `Admin` tạo được tài khoản và hồ sơ nhân viên; vai trò và trạng thái do proc quyết định, client không chọn được.
- Hồ sơ gắn với `accountId` trong body khi Admin tạo (Admin làm thay người khác); khi nhân viên xem / sửa thì `accountId` **luôn lấy từ token**, không bao giờ từ body hay URL.
- Admin **không** xem hay sửa được hồ sơ nhân viên qua `/me` (`403`); Admin chỉ xem danh sách tóm tắt ở phần tìm kiếm sau này.
- Email, số điện thoại, CCCD chỉ ra ngoài dạng đã che; mật khẩu và hash không bao giờ ra ngoài.

## Luật của DTO

**Tạo tài khoản** (`RegisterRequestDto`, dùng chung với đăng ký): `username` 3–50 ký tự chỉ gồm chữ, số, `_`, `.`; `email` đúng định dạng, tối đa 100 ký tự; `phoneNumber` 9–20 chữ số; `password` 8–128 ký tự. **Không có `role` hay `status`**.

**Tạo hồ sơ** (`CreateEmployeeRequestDto`):
- `accountId` ≥ 1. **Nằm trong body** vì Admin tạo hồ sơ cho người khác, token không cung cấp được.
- `branchId` bắt buộc, tối đa 10 ký tự; `fullName` bắt buộc, tối đa 100 ký tự; `address` bắt buộc, tối đa 255 ký tự.
- `dob` bắt buộc, đúng dạng `yyyy-MM-dd`, không sau hôm nay.
- `gender` đúng một trong `Male`, `Female`, `Other` (phân biệt hoa thường).
- `citizenId` 9–20 chữ số.
- `position` đúng một trong `Manager`, `Teller`, `Loan Officer`, `Customer Service` (phân biệt hoa thường).

**Sửa hồ sơ của mình** (`UpdateEmployeeRequestDto`): mọi trường đều tùy chọn, chỉ trường nào gửi mới đổi.
- `fullName` 1–100 ký tự; `address` 1–255 ký tự; `dob` đúng dạng `yyyy-MM-dd`, không sau hôm nay.
- `gender` đúng một trong `Male`, `Female`, `Other`.
- **Không có** `branchId`, `position`, `status`, `citizenId`, `accountId`: nhân viên không tự đổi được.

**Đổi chức vụ** (`UpdateEmployeePositionRequestDto`): chỉ có `position`, bắt buộc, không rỗng, tối đa 50 ký tự. **Không** hard-code danh sách chức vụ ở API: bảng `EmployeePosition` là nguồn sự thật, proc `sp_employee_update_position` kiểm giá trị. `accountId` nằm trong URL.

**Đổi trạng thái** (`UpdateEmployeeStatusRequestDto`): chỉ có `status`, bắt buộc, không rỗng, tối đa 20 ký tự. Danh sách trạng thái (`Active`, `On Leave`, `Resigned`) nằm trong bảng lookup, API không hard-code. `accountId` nằm trong URL.

**Đổi chi nhánh** (`AssignBranchRequestDto`, dùng chung với chuyển chi nhánh khách hàng): chỉ có `branchId`, bắt buộc, không rỗng, tối đa 10 ký tự. API không kiểm chi nhánh có tồn tại, proc kiểm bằng `fn_branch_validate_id`. `accountId` nằm trong URL.

**Tìm nhân viên** (query, không có body): `citizenId` tối đa 20 ký tự, khớp chính xác; `fullName` khớp một phần; phải có ít nhất một trong hai (chuỗi rỗng hoặc toàn khoảng trắng coi như không gửi). `page` mặc định `0`, `size` mặc định `20` (tối đa `100`); tổng số kết quả ở header `X-Total-Count`. Kết quả là `EmployeeSummaryResponseDto` (9 trường: `employeeId`, `fullName`, `position`, `branchId`, `maskedEmail`, `maskedPhone`, `maskedCitizenId`, `hiredAt`, `status`).

## Hành vi của API

| Tình huống | HTTP | `error.code` / `domain` |
|---|---|---|
| Không có token hợp lệ | `401` | `401` / `auth` |
| Tạo tài khoản, tạo hồ sơ: token không phải `Admin` | `403` | `403` / `auth` |
| Xem, sửa `/me`: token không phải `Employee` (kể cả `Admin`) | `403` | `403` / `auth` |
| Tạo tài khoản: username / email / số điện thoại trùng | `409` | `170000` / `170010` / `170020`, domain `admin` |
| Tạo hồ sơ: tài khoản đã có hồ sơ | `409` | `82003` / `employee` |
| Tạo hồ sơ: CCCD đã thuộc nhân viên khác | `409` | `82005` / `employee` |
| Tạo hồ sơ: `accountId` không tồn tại / không phải `Employee` / không còn `Active` / chi nhánh không tồn tại | `404` (message chứa `Invalid`) | `82000` / `82001` / `82002` / `82004`, domain `employee` |
| Xem `/me`: chưa có hồ sơ | `404` | `404` / `employee` |
| Sửa `/me`: không gửi trường nào | `409` | `86002` / `employee` |
| Sửa `/me`: chưa có hồ sơ | `409` | `86003` / `employee` |
| Đổi chức vụ: token không phải `Admin` (kể cả chính nhân viên đó) | `403` | `403` / `auth` |
| Đổi chức vụ: `accountId` không tồn tại | `404` (message chứa `Invalid`) | `85000` / `employee` |
| Đổi chức vụ: tài khoản không phải `Employee` | `409` | `85001` / `employee` |
| Đổi chức vụ: chức vụ không có trong bảng `EmployeePosition` | `404` (message chứa `Invalid`) | `85002` / `employee` |
| Đổi chức vụ: chưa có hồ sơ nhân viên | `409` | `85003` / `employee` |
| Đổi trạng thái: token không phải `Admin` (kể cả chính nhân viên đó) | `403` | `403` / `auth` |
| Đổi trạng thái: `accountId` không tồn tại | `404` (message chứa `Invalid`) | `87000` / `employee` |
| Đổi trạng thái: tài khoản không phải `Employee` | `409` | `87001` / `employee` |
| Đổi trạng thái: trạng thái không có trong bảng lookup | `404` (message chứa `Invalid`) | `87002` / `employee` |
| Đổi trạng thái: chưa có hồ sơ nhân viên | `409` | `87003` / `employee` |
| Đổi chi nhánh: token không phải `Admin` (kể cả chính nhân viên đó) | `403` | `403` / `auth` |
| Đổi chi nhánh: `accountId` không tồn tại / chi nhánh không tồn tại | `404` (message chứa `Invalid`) | `81000` / `81002`, domain `employee` |
| Đổi chi nhánh: tài khoản không phải `Employee` | `409` | `81001` / `employee` |
| Đổi chi nhánh: nhân viên đã thuộc chi nhánh đó | `409` | `81003` / `employee` |
| Đổi chi nhánh: chưa có hồ sơ nhân viên | `409` | `81004` / `employee` |
| Tìm nhân viên: token không phải `Admin` | `403` | `403` / `auth` |
| Tìm nhân viên: không có tiêu chí nào | `400` | `400` / `validation` |
| Dữ liệu sai định dạng | `400` | `400` / `validation` |
| Thành công | `200` | — |

## Tiền điều kiện và hàm hỗ trợ

- Mỗi test tự tạo tài khoản mới, đổi `role` bằng `SetAccountRoleAsync` (`Admin`), rồi **đăng nhập sau khi đổi** vì role nằm trong token.
- Tài khoản nhân viên đi qua luồng thật: `POST /api/admin/employee-accounts` rồi `POST /api/employees`; nhân viên đăng nhập bằng username và mật khẩu của body bước 1.
- Mỗi test sinh CCCD và dữ liệu duy nhất vì DB giữ dữ liệu giữa các lần chạy. Chi nhánh dùng `BR00000001` có sẵn trong seed.
- Hàm hỗ trợ (trong `BankingSystem.Tests`): `CreateAccountAsync`, `SetAccountRoleAsync`, `SetAccountStatusAsync`, `LoginForTokenAsync`, `GetPasswordHashAsync`, `CountEmployeeProfilesAsync` (đã có); `GetEmployeeAddressAsync` (**chưa có**, cần cho EUP vì response không trả `address`, xem "Cần chốt" 2).

## Ánh xạ tiêu chí nghiệm thu của PLAN → ca test

| Tiêu chí (PLAN Task 7) | Ca test |
|---|---|
| Admin tạo tài khoản + hồ sơ nhân viên → nhân viên đăng nhập được với vai trò `Employee` | ADM-01, ADM-02, EMP-01, EMP-03 |
| Khách hàng hoặc nhân viên gọi các thao tác quản lý → `403` | ADM-10, ADM-11, EMP-14, EMP-15 |
| Nhân viên xem và sửa hồ sơ của chính mình | EPF-01, EPF-06, EUP-01 → EUP-04, EUP-06 |
| Đổi chức vụ → phản ánh đúng khi xem lại | EPO-01, EPO-02 |
| Khách hàng hoặc nhân viên gọi đổi chức vụ → `403` | EPO-08 |
| Đổi trạng thái → phản ánh đúng khi xem lại | EST-01, EST-02 |
| Khách hàng hoặc nhân viên gọi đổi trạng thái → `403` | EST-09 |
| Đổi chi nhánh → phản ánh đúng khi xem lại | EBR-01, EBR-02 |
| Khách hàng hoặc nhân viên gọi đổi chi nhánh → `403` | EBR-07 |
| Admin tìm nhân viên theo CCCD hoặc họ tên → thấy kết quả tóm tắt (spec 12) | ESR-01, ESR-02, ESR-03 |
| Khách hàng hoặc nhân viên gọi tìm kiếm → `403` (spec 12) | ESR-10 |
| Nhân viên chuyển khách hàng sang chi nhánh khác | *(chưa làm)* |

## 1. Tạo tài khoản thành công — `POST /api/admin/employee-accounts`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ADM-01 | Token `Admin`, body hợp lệ | `200`, `success: true`; `data` có `accountId`, `username`, `email`, `phoneNumber` khớp body, `createdAt`; `role = "Employee"`, `status = "Active"`; `createdAt` không có offset; không key nào chứa `password` hay `hash` | ★ | [x] |
| ADM-02 | Sau ADM-01, đăng nhập bằng username và mật khẩu vừa tạo | `200`, `data.account.role = "Employee"`, có `data.token` | ★ | [x] |
| ADM-03 | Sau ADM-01, đọc `password_hash` | Khác mật khẩu gốc, không rỗng | ★ | [x] |
| ADM-04 | Body gửi thêm `role: "Admin"` và `status: "Pending"` | `200`, vẫn `Employee` / `Active` (proc bỏ qua, client không chọn được) | ★ | [x] |
| ADM-05 | `username` 50 ký tự; `password` 8 và 128 ký tự | `200` | ○ | [x] |

## 2. Tạo tài khoản bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ADM-06 | `username` trùng tài khoản đã có | `409`, `170000` / `admin` | ★ | [x] |
| ADM-07 | `email` trùng | `409`, `170010` / `admin` | ★ | [x] |
| ADM-08 | `phoneNumber` trùng | `409`, `170020` / `admin` | ★ | [x] |
| ADM-09 | Không có header `Authorization` | `401` | ★ | [x] |
| ADM-10 | Token `Customer` | `403` | ★ | [x] |
| ADM-11 | Token `Employee` | `403` | ★ | [x] |
| ADM-12 | Token bị sửa | `401` | ○ | [x] |

## 3. Tạo tài khoản: dữ liệu sai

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

## 4. Tạo hồ sơ thành công — `POST /api/employees`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EMP-01 | Token `Admin`, `accountId` của tài khoản `Employee` Active chưa có hồ sơ, body hợp lệ | `200`, `data` có đủ 15 key (`employeeId`, `accountId`, `username`, `maskedEmail`, `maskedPhone`, `maskedCitizenId`, `fullName`, `gender`, `dob`, `branchId`, `position`, `hiredAt`, `status`, `createdAt`, `updatedAt`); `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `accountId` đúng body; `status = "Active"`; `position` đúng body; `dob` dạng `yyyy-MM-dd`; DB có đúng 1 hồ sơ | ★ | [ ] |
| EMP-02 | Sau EMP-01, đọc nguyên văn response | CCCD, email, số điện thoại gốc không xuất hiện; `maskedCitizenId` khác CCCD gốc; `hiredAt`, `createdAt` không có offset | ★ | [ ] |
| EMP-03 | Luồng đủ hai bước: tạo tài khoản rồi tạo hồ sơ, sau đó nhân viên đăng nhập | Đăng nhập `200`, `data.account.role = "Employee"` | ★ | [ ] |
| EMP-04 | Lần lượt cả bốn `position` hợp lệ | `200`, `data.position` đúng giá trị gửi | ○ | [ ] |
| EMP-05 | Đúng biên: `citizenId` 9 và 20 chữ số; `fullName` 100 ký tự; `address` 255 ký tự; `dob` đúng hôm nay | `200` | ○ | [ ] |
| EMP-06 | Tạo hai nhân viên liên tiếp | Hai `employeeId` khác nhau, cùng dạng `EMP` + 7 số | ○ | [ ] |

## 5. Tạo hồ sơ bị từ chối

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

## 6. Tạo hồ sơ: dữ liệu sai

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

## 7. Xem hồ sơ của mình — `GET /api/employees/me`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EPF-01 | Token `Employee` đã có hồ sơ | `200`, `data` có đủ 15 key như EMP-01; `accountId` đúng chủ token; `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `fullName`, `position`, `branchId`, `dob` đúng giá trị Admin đã tạo | ★ | [x] |
| EPF-02 | Đọc nguyên văn response | CCCD, email, số điện thoại gốc không xuất hiện; `hiredAt`, `createdAt` không có offset | ★ | [x] |
| EPF-03 | Token `Employee` nhưng Admin chưa tạo hồ sơ | `404`, `404` / `employee` | ★ | [x] |
| EPF-04 | Không có header `Authorization` | `401` | ★ | [x] |
| EPF-05 | Token `Admin`; token `Customer` | `403`, đúng envelope, domain `auth` | ★ | [x] |
| EPF-06 | Hai nhân viên cùng có hồ sơ | Mỗi người chỉ thấy hồ sơ của mình, `accountId` khác nhau | ★ | [x] |
| EPF-07 | Token bị sửa | `401` | ○ | [x] |

## 8. Sửa hồ sơ của mình thành công — `PUT /api/employees/me`

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EUP-01 | Chỉ gửi `fullName` | `200`, `fullName` đổi; `dob`, `gender`, `position`, `branchId` giữ nguyên; `updatedAt` có giá trị | ★ | [x] |
| EUP-02 | Chỉ gửi `address` | `200`; `address` trong DB đổi, các trường khác giữ nguyên (response không trả `address`) | ★ | [x] |
| EUP-03 | Gửi cả bốn trường `fullName`, `dob`, `gender`, `address` | `200`, bốn giá trị đều đổi | ★ | [x] |
| EUP-04 | Sau EUP-03, gọi `GET /api/employees/me` | Trả đúng các giá trị mới | ★ | [x] |
| EUP-05 | Đúng biên: `fullName` 100 ký tự; `address` 255 ký tự; `dob` đúng hôm nay | `200` | ○ | [x] |
| EUP-06 | Body gửi thêm `branchId`, `position`, `status`, `citizenId`, `accountId` của nhân viên khác | `200`, các giá trị đó **không đổi**; hồ sơ nhân viên kia không bị ảnh hưởng (chỉ chủ token được sửa) | ★ | [x] |

## 9. Sửa hồ sơ của mình bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EUP-07 | Body `{}`; body chỉ có các trường `null` | `409`, `86002` / `employee`; hồ sơ không đổi | ★ | [x] |
| EUP-08 | Token `Employee` nhưng Admin chưa tạo hồ sơ | `409`, `86003` / `employee` | ★ | [x] |
| EUP-09 | Không có header `Authorization` | `401` | ★ | [x] |
| EUP-10 | Token `Admin`; token `Customer` | `403`, domain `auth`; hồ sơ không đổi | ★ | [x] |
| EUP-11 | Token bị sửa | `401` | ○ | [x] |

## 10. Sửa hồ sơ của mình: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, hồ sơ không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EUP-12 | `fullName` rỗng; 101 ký tự. `address` rỗng; 256 ký tự | `400` | ★ | [x] |
| EUP-13 | `gender` sai (`male`, `Unknown`) | `400` | ★ | [x] |
| EUP-14 | `dob` ngày mai; `dob` sai định dạng (`25/12/2000`) | `400` | ★ | [x] |
| EUP-15 | Body rỗng (không có ký tự nào); JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |

## 11. Đổi chức vụ thành công — `PUT /api/employees/{accountId}/position`

Tiền điều kiện: nhân viên đã có hồ sơ (chức vụ ban đầu `Teller`), Admin đã đăng nhập.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EPO-01 | Admin đổi `Teller` → `Loan Officer` | `200`, `data.position = "Loan Officer"`; `accountId` đúng URL; `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `fullName`, `branchId`, `status` giữ nguyên; `updatedAt` có giá trị | ★ | [x] |
| EPO-02 | Sau EPO-01, nhân viên đó đăng nhập và `GET /api/employees/me` | `data.position = "Loan Officer"` | ★ | [x] |
| EPO-03 | Lần lượt cả bốn `position` hợp lệ | `200`, `data.position` đúng giá trị gửi | ○ | [x] |
| EPO-04 | Đổi sang đúng chức vụ đang giữ (`Teller` → `Teller`) | `200`, `data.position = "Teller"` | ○ | [x] |
| EPO-05 | Body gửi thêm `branchId`, `status` | `200`, `branchId` và `status` **không đổi** (DTO bỏ qua) | ★ | [x] |
| EPO-06 | Đổi chức vụ nhân viên A, nhân viên B cùng có hồ sơ | Chỉ A đổi; B vẫn `Teller` | ★ | [x] |

## 12. Đổi chức vụ bị từ chối

Mọi ca: chức vụ của nhân viên không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EPO-07 | Không có header `Authorization` | `401` | ★ | [x] |
| EPO-08 | Token `Employee` (chính nhân viên đó); token `Customer` | `403`, domain `auth` | ★ | [x] |
| EPO-09 | Token bị sửa | `401` | ○ | [x] |
| EPO-10 | `accountId` không tồn tại | `404`, `85000` / `employee` | ★ | [x] |
| EPO-11 | `accountId` của tài khoản `Customer` | `409`, `85001` / `employee` | ★ | [x] |
| EPO-12 | Tài khoản `Employee` chưa có hồ sơ | `409`, `85003` / `employee` | ★ | [x] |
| EPO-13 | `position` không có trong bảng (`Director`) | `404`, `85002` / `employee` | ★ | [x] |

## 13. Đổi chức vụ: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, chức vụ không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EPO-14 | Body `{}`; `position` là `null`; chuỗi rỗng; chỉ khoảng trắng | `400` | ★ | [x] |
| EPO-15 | `position` 51 ký tự | `400` | ★ | [x] |
| EPO-16 | Body rỗng (không có ký tự nào); JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |

## 14. Đổi trạng thái thành công — `PUT /api/employees/{accountId}/status`

Tiền điều kiện: nhân viên đã có hồ sơ (trạng thái ban đầu `Active`), Admin đã đăng nhập.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EST-01 | Admin đổi `Active` → `On Leave` | `200`, `data.status = "On Leave"`; `accountId` đúng URL; `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `fullName`, `branchId`, `position` giữ nguyên; `updatedAt` có giá trị | ★ | [x] |
| EST-02 | Sau EST-01, nhân viên đó `GET /api/employees/me` | `data.status = "On Leave"` | ★ | [x] |
| EST-03 | Lần lượt cả ba trạng thái `Active`, `On Leave`, `Resigned` | `200`, `data.status` đúng giá trị gửi | ○ | [x] |
| EST-04 | Đổi sang đúng trạng thái đang giữ (`Active` → `Active`) | `200`, `data.status = "Active"` | ○ | [x] |
| EST-05 | Body gửi thêm `position`, `branchId` | `200`, `position` và `branchId` **không đổi** (DTO bỏ qua) | ★ | [x] |
| EST-06 | Đổi sang `Resigned` rồi kiểm tài khoản đăng nhập | `status` của tài khoản vẫn `Active`; nhân viên vẫn đăng nhập được (khoá tài khoản là việc khác) | ★ | [x] |
| EST-07 | Đổi trạng thái nhân viên A, nhân viên B cùng có hồ sơ | Chỉ A đổi; B vẫn `Active` | ★ | [x] |

## 15. Đổi trạng thái bị từ chối

Mọi ca: trạng thái của nhân viên không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EST-08 | Không có header `Authorization` | `401` | ★ | [x] |
| EST-09 | Token `Employee` (chính nhân viên đó); token `Customer` | `403`, domain `auth` | ★ | [x] |
| EST-10 | Token bị sửa | `401` | ○ | [x] |
| EST-11 | `accountId` không tồn tại | `404`, `87000` / `employee` | ★ | [x] |
| EST-12 | `accountId` của tài khoản `Customer` | `409`, `87001` / `employee` | ★ | [x] |
| EST-13 | Tài khoản `Employee` chưa có hồ sơ | `409`, `87003` / `employee` | ★ | [x] |
| EST-14 | `status` không có trong bảng (`Retired`) | `404`, `87002` / `employee` | ★ | [x] |

## 16. Đổi trạng thái: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, trạng thái không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EST-15 | Body `{}`; `status` là `null`; chuỗi rỗng; chỉ khoảng trắng | `400` | ★ | [x] |
| EST-16 | `status` 21 ký tự | `400` | ★ | [x] |
| EST-17 | Body rỗng (không có ký tự nào); JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |

## 17. Đổi chi nhánh thành công — `PUT /api/employees/{accountId}/branch`

Tiền điều kiện: nhân viên đã có hồ sơ ở `BR00000001`, Admin đã đăng nhập, và một chi nhánh thứ hai do test tạo bằng `CreateBranchAsync` (seed chỉ có một chi nhánh, `POST /api/branches` thuộc Task 8). `branchId` đúng 10 ký tự (`BR` + 8 số) nên không có khoảng trắng đệm.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EBR-01 | Admin chuyển nhân viên từ `BR00000001` sang chi nhánh thứ hai | `200`, `data.branchId` = chi nhánh mới; `accountId` đúng URL; `employeeId` bắt đầu `EMP`, không còn khoảng trắng; `fullName`, `position`, `status` giữ nguyên; `updatedAt` có giá trị | ★ | [x] |
| EBR-02 | Sau EBR-01, nhân viên đó `GET /api/employees/me` | `data.branchId` = chi nhánh mới | ★ | [x] |
| EBR-03 | Chuyển sang chi nhánh thứ hai rồi chuyển lại `BR00000001` | Cả hai lần `200`; `branchId` cuối là `BR00000001` | ○ | [x] |
| EBR-04 | Body gửi thêm `position`, `status` | `200`, `position` và `status` **không đổi** (DTO bỏ qua) | ★ | [x] |
| EBR-05 | Chuyển nhân viên A, nhân viên B cùng có hồ sơ | Chỉ A đổi; B vẫn ở `BR00000001` | ★ | [x] |

## 18. Đổi chi nhánh bị từ chối

Mọi ca: chi nhánh của nhân viên không đổi (vẫn `BR00000001`).

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EBR-06 | Không có header `Authorization` | `401` | ★ | [x] |
| EBR-07 | Token `Employee` (chính nhân viên đó); token `Customer` | `403`, domain `auth` | ★ | [x] |
| EBR-08 | Token bị sửa | `401` | ○ | [x] |
| EBR-09 | `accountId` không tồn tại | `404`, `81000` / `employee` | ★ | [x] |
| EBR-10 | `accountId` của tài khoản `Customer` | `409`, `81001` / `employee` | ★ | [x] |
| EBR-11 | Tài khoản `Employee` chưa có hồ sơ | `409`, `81004` / `employee` | ★ | [x] |
| EBR-12 | `branchId` không tồn tại (`BR99999999`) | `404`, `81002` / `employee` | ★ | [x] |
| EBR-13 | Chuyển sang đúng chi nhánh đang thuộc (`BR00000001`) | `409`, `81003` / `employee` | ★ | [x] |

## 19. Đổi chi nhánh: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`, chi nhánh không đổi.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| EBR-14 | Body `{}`; `branchId` là `null`; chuỗi rỗng; chỉ khoảng trắng | `400` | ★ | [x] |
| EBR-15 | `branchId` 11 ký tự | `400` | ★ | [x] |
| EBR-16 | Body rỗng (không có ký tự nào); JSON hỏng | `400` đúng envelope, không phải `500` | ○ | [x] |

## 20. Tìm nhân viên thành công — `GET /api/employees`

Dữ liệu: mỗi test tạo nhân viên có `fullName` chứa một chuỗi ngẫu nhiên riêng để chỉ tìm ra đúng họ, vì DB giữ dữ liệu giữa các lần chạy. Người gọi là Admin.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ESR-01 | Tìm theo `fullName` đủ chuỗi ngẫu nhiên | `200`, đúng 1 kết quả; có đủ 9 key của `EmployeeSummaryResponseDto`; `employeeId` bắt đầu `EMP`, `employeeId` và `branchId` không còn khoảng trắng; `fullName`, `position` đúng hồ sơ | ★ | [x] |
| ESR-02 | Tìm theo `citizenId` đúng của nhân viên đó | `200`, đúng 1 kết quả, đúng `employeeId` của họ | ★ | [x] |
| ESR-03 | Tìm theo một đoạn giữa của họ tên | `200`, thấy nhân viên đó | ★ | [x] |
| ESR-04 | Sau ESR-01, đọc nguyên văn response | CCCD, email, số điện thoại gốc không xuất hiện; `maskedCitizenId` khác CCCD gốc; `hiredAt` không có offset | ★ | [x] |
| ESR-05 | Gửi cả hai tiêu chí: `citizenId` và `fullName` của cùng một nhân viên; rồi `citizenId` của A với `fullName` của B | Cùng một người: 1 kết quả. Hai người khác nhau: rỗng (các điều kiện kết hợp bằng AND) | ○ | [x] |
| ESR-06 | Tìm chuỗi không ai có | `200`, `data` là danh sách rỗng, `X-Total-Count = 0` (không phải `404`) | ★ | [x] |
| ESR-07 | Tạo 3 nhân viên cùng tiền tố tên ngẫu nhiên; tìm theo tiền tố với `size=2` | `page=0` có 2 kết quả, `page=1` có 1, `page=2` rỗng; `X-Total-Count` luôn là `3` | ○ | [x] |
| ESR-08 | `citizenId` là chuỗi rỗng, `fullName` đúng tên | `200`, vẫn tìm theo tên (chuỗi rỗng coi như không gửi) | ○ | [x] |

## 21. Tìm nhân viên bị từ chối

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ESR-09 | Không có header `Authorization` | `401` | ★ | [x] |
| ESR-10 | Token `Employee`; token `Customer` | `403`, domain `auth` | ★ | [x] |
| ESR-11 | Token bị sửa | `401` | ○ | [x] |

## 22. Tìm nhân viên: dữ liệu sai

Mọi ca: `400`, `error.code = 400`, `error.domain = "validation"`.

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| ESR-12 | Không có tham số nào; cả hai là chuỗi rỗng; cả hai chỉ khoảng trắng | `400` | ★ | [x] |
| ESR-13 | `citizenId` 21 ký tự | `400` | ○ | [x] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Tài khoản `admin` trong seed có hash giả** (`'hashed_password_here'`) nên không đăng nhập được. Đã chốt: test đổi role của một tài khoản mới sang `Admin`, không dùng tài khoản seed.
2. **Nhân viên sửa được `address` nhưng không xem được.** `vw_EmployeeDetails` không có cột `address`, nên `EmployeeResponseDto` và `GET /me` không trả nó; nhân viên đổi xong không thấy lại giá trị. Đề xuất A: giữ nguyên, test đọc `address` thẳng từ DB (`GetEmployeeAddressAsync`). Đề xuất B: thêm `E.address` vào view và `Address` vào DTO (16 key thay vì 15, phải sửa EMP-01 và EPF-01). Mặc định trong file này là A.
3. **Các lỗi tài khoản khi tạo hồ sơ (`82000`, `82001`, `82002`) đều ra `404`** vì message bắt đầu bằng `Invalid`, kể cả khi tài khoản tồn tại nhưng sai role hoặc bị khoá. Đề xuất: giữ nguyên, test theo hành vi hiện tại.
4. **Sửa `/me` khi chưa có hồ sơ ra `409` (`86003`)** chứ không phải `404`, vì `sp_employee_update_profile` không kiểm hồ sơ tồn tại mà chỉ báo "cập nhật thất bại" khi không có dòng nào. Đề xuất: giữ nguyên, test theo `409`.
5. **Chưa có hồ sơ sau bước 1.** Tài khoản tạo xong đăng nhập được nhưng chưa có `EMP…` cho tới bước 2; trong khoảng đó `GET /me` ra `404` (EPF-03).

## Không test ở phần này

- Chuyển chi nhánh cho khách hàng: phần sau của Task 7.
- Ký tự đại diện của `LIKE` (`%`, `_`) trong `fullName`: proc không thoát nên `%` khớp mọi nhân viên. Giới hạn đã biết, giống tìm khách hàng (SRC-09), không test ở đây.
- Biên `page` âm, `size` lớn: `Pagination.Slice` đã dùng cho `/api/branches` và tìm khách hàng, chỉ test cơ bản (ESR-07).
- Admin khoá / mở khoá tài khoản (`PUT /api/admin/accounts/{id}/status`): thuộc phần quản lý tài khoản sau.
- Hai request cùng username, hoặc cùng `accountId` khi tạo hồ sơ, chạy song song: có thể chạm ràng buộc `UNIQUE` thay vì mã lỗi của proc. Ghi nhận, xử lý ở Task 11.
