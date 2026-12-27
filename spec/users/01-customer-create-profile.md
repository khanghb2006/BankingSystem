# Spec users/01: Khách hàng tạo hồ sơ

**Module:** `users` · **Task:** 6 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** auth/04

## Mục đích

Khách đã kích hoạt tạo hồ sơ một lần và nhận mã khách hàng (CIF).

## Một spec = một commit

- Code: `feat(users): create customer profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/CreateCustomerRequestDto.cs, CreateCustomerResponseDto.cs` | Body (không có `accountId`) và `CustomerResponseDto` đã che |
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `CreateProfileAsync`, `ToCustomer` |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `CreateProfileAsync`: chặn `dob` tương lai |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `POST /api/customers` |
| `BankingSystem.Tests/Features/Users/CustomerCreateTests.cs` | Test CUS-xx |

## Không được sửa

- Đăng ký / kích hoạt tài khoản (module auth)
- Proc `sp_create_customer_profile`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_create_customer_profile` · `@account_id`, `@branch_id`, `@full_name`, `@dob`, `@gender`, `@citizen_id`, `@address` · lỗi 72xxx

## Endpoint

`POST /api/customers` · Customer

## Quy tắc

- `accountId` lấy từ token.
- Email, số điện thoại, CCCD trả ra dạng đã che; `customerId` phải `.Trim()`.
- Đã có hồ sơ → `409` / `72003`; CCCD trùng → `409` / `72005`; chi nhánh sai → `404` / `72004`.

## Tiêu chí nghiệm thu

- [x] Tạo hồ sơ một lần → nhận CIF
- [x] Dữ liệu nhạy cảm đã che

## Ca test

`docs/tests/users/customer.md` (CUS-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
