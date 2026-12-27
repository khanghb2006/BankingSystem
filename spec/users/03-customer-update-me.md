# Spec users/03: Khách hàng sửa hồ sơ của mình

**Module:** `users` · **Task:** 6 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** 02

## Mục đích

Khách sửa một phần hồ sơ; chỉ trường nào gửi mới đổi.

## Một spec = một commit

- Code: `feat(users): update own customer profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdateCustomerRequestDto.cs` | Mọi trường tùy chọn; không có CCCD, chi nhánh, id |
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `UpdateProfileAsync` |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `UpdateProfileAsync`: `dob` tương lai → `400` |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `PUT /api/customers/me` |
| `BankingSystem.Tests/Features/Users/CustomerMeTests.cs` | Test UPD-xx |

## Không được sửa

- Cho khách đổi CCCD hay chi nhánh
- Proc `sp_customer_update_profile`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_update_profile` · `@account_id`, `@full_name`, `@dob`, `@gender`, `@address` (NULL = giữ nguyên) · lỗi 76003 / 76004

## Endpoint

`PUT /api/customers/me` · Customer

## Quy tắc

- Không gửi trường nào → `409` / `76004`.
- Chuỗi rỗng bị chặn bằng `[MinLength(1)]`.

## Tiêu chí nghiệm thu

- [x] Sửa `/api/customers/me` → giá trị mới
- [x] Không gửi trường nào → `409`

## Ca test

`docs/tests/users/customer.md` (UPD-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
