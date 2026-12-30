# Test: hồ sơ khách hàng (Task 6, Task 7)

Liên quan: [`../README.md`](../README.md) (ký hiệu ★ ○ ◇ ⚠) · [`../../api/api_contract.md`](../../api/api_contract.md) §Customer · proc `dbo.sp_create_customer_profile`, `dbo.sp_customer_get_profile`, `dbo.sp_customer_update_profile`, `dbo.sp_customer_search`, `dbo.sp_customer_get_summary`, `dbo.sp_account_change_image` · view `vw_CustomerDetails`, `vw_CustomerSummary`.

Mỗi endpoint một nhóm mã: `CUS` (tạo), `PRF` (xem `/me`), `UPD` (sửa `/me`), `SRC` (tìm kiếm), `SUM` (tổng quan), `IMG` (ảnh đại diện), `CBR` (chuyển chi nhánh). Hồ sơ **nhân viên** nằm ở [`employee.md`](employee.md).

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
| Nhân viên chuyển khách sang chi nhánh khác → xem lại thấy chi nhánh mới *(Task 7, spec users/13)* | CBR-01, CBR-02 |
| Khách hàng hoặc Admin chuyển chi nhánh → `403` | CBR-07 |
| Khách hoặc chi nhánh không tồn tại → `404`; trùng chi nhánh → `409` | CBR-09 → CBR-11 |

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

## 9. Chuyển chi nhánh cho khách hàng — `PUT /api/customers/{customerId}/branch`

Chỉ `Employee` được gọi. Body `{ "branchId": "BR00000002" }`. Mã nhân viên lấy từ hồ sơ của chủ token. Tiền điều kiện: một nhân viên đã có hồ sơ (tạo qua API của Admin) và một khách hàng đã có hồ sơ ở `BR00000001`. Ca bị từ chối phải kiểm chi nhánh của khách **không đổi** (đọc qua `GET /api/customers/me`).

| Mã | Tình huống | Kỳ vọng | Mức | Test |
|---|---|---|---|---|
| CBR-01 | `Employee` chuyển khách sang chi nhánh mới | `200`; `branchId` mới, id đã trim; các trường khác giữ nguyên; `updatedAt` khác `null`; không có CCCD, email, số điện thoại gốc | ★ | [x] |
| CBR-02 | Sau CBR-01, khách gọi `GET /api/customers/me` | Thấy chi nhánh mới | ★ | [x] |
| CBR-03 | Chuyển đi rồi chuyển về `BR00000001` | Cả hai lần `200` | ○ | [x] |
| CBR-04 | Body nhét thêm `employeeId`, `customerId` của khách khác, `fullName` | `200`; khách trên URL đổi chi nhánh, giữ tên; khách trong body không đổi | ★ | [x] |
| CBR-05 | Không token | `401`; không đổi | ★ | [x] |
| CBR-06 | Token bị sửa chữ ký | `401` / `auth`; không đổi | ○ | [x] |
| CBR-07 | Token `Customer` (chính chủ hồ sơ); token `Admin` | `403` / `auth`; không đổi | ★ | [x] |
| CBR-08 | `Employee` chưa có hồ sơ nhân viên | `404`, `404` / `employee`; không đổi | ★ | [x] |
| CBR-09 | `customerId` không tồn tại | `404`, `71000` / `customer` | ★ | [x] |
| CBR-10 | `branchId` không tồn tại | `404`, `71002` / `customer`; không đổi | ★ | [x] |
| CBR-11 | Chuyển sang chính chi nhánh hiện tại | `409`, `71003` / `customer` | ★ | [x] |
| CBR-12 | `branchId` thiếu, `null`, rỗng, toàn khoảng trắng | `400` / `validation`; không đổi | ★ | [x] |
| CBR-13 | `branchId` 11 ký tự; `customerId` trên URL 11 ký tự | `400` / `validation`; không đổi | ○ | [x] |
| CBR-14 | Body rỗng; JSON hỏng | `400` / `validation`, không phải `500` | ○ | [x] |

## Cần chốt trước khi viết (đánh dấu ⚠)

1. **Xem hồ sơ khi chưa có.** `sp_customer_get_profile` không ném lỗi, chỉ trả 0 dòng. Đề xuất: service ném `ApiException` `404` / `customer` (PRF-02).
2. **Sửa không gửi trường nào.** Proc ném `76004` nên ra `409`; về nghĩa `400` hợp lý hơn. Đề xuất: giữ `409` theo proc, không thêm code (UPD-04).
3. **Tìm kiếm không có tiêu chí.** Proc ném `75000` (`409`), nhưng đây là lỗi đầu vào. Đề xuất: service chặn trước, trả `400` (SRC-04).
4. **`fullName` chứa `%` hoặc `_`** được hiểu là ký tự đại diện của `LIKE`. Hệ quả: khách hàng gõ `%` ra toàn bộ danh sách (nhân viên mới gọi được nên rủi ro thấp). Đề xuất: ghi vào giới hạn, không sửa proc (SRC-09).
5. **Tổng quan chỉ dành cho nhân viên.** Contract ghi `E, A`; proc có mô tả "dashboard của khách hàng" nhưng không dùng cho khách. Đề xuất: theo contract, khách hàng gọi là `403` kể cả của chính mình (SUM-03).
6. **`imageUrl` chỉ nhận `http`/`https`.** Ứng dụng chỉ lưu đường dẫn, nhưng client sẽ gắn nó vào `<img>`; chặn scheme lạ ngay từ API (IMG-03).

## Không test ở Task 6

- Hai request tạo hồ sơ chạy song song cho cùng một tài khoản: có thể chạm ràng buộc `UQ_Customer_Account` thay vì `72003`. Ghi nhận, xử lý khi có bài test đồng thời (Task 11).
- Mã `71001` (mã nhân viên không tồn tại) và `71004` (không cập nhật được): không tạo được tình huống qua API, vì mã nhân viên lấy từ hồ sơ của chủ token.
- `GET /api/customers/statistics`: thuộc Task 20.
- Phân trang kết quả tìm kiếm chỉ test ở mức cơ bản (SRC-14). `Pagination.Slice` đã được dùng cho `/api/branches`, không test lại các biên `page` âm hay `size` lớn.
