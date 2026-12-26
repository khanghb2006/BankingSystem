# Spec users/02: Khách hàng xem hồ sơ của mình

**Module:** `users` · **Task:** 6 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** 01

## Mục đích

Khách xem hồ sơ của chính mình.

## Một spec = một commit

- Code: `feat(users): get own customer profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `GetProfileAsync` (null khi 0 dòng) |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `GetProfileAsync`: ném `404` / `customer` khi chưa có hồ sơ |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `GET /api/customers/me` |
| `BankingSystem.Tests/Features/Users/CustomerMeTests.cs` | Test PRF-xx |

## Không được sửa

- Proc `sp_customer_get_profile`
- DTO của spec 01
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_get_profile` · `@account_id` (không ném lỗi, 0 dòng khi chưa có hồ sơ)

## Endpoint

`GET /api/customers/me` · Customer

## Quy tắc

- Hồ sơ của chủ token, không bao giờ của người khác.
- Chưa có hồ sơ → `404`.

## Tiêu chí nghiệm thu

- [x] Xem `/api/customers/me` đúng chủ token

## Ca test

`docs/tests/users/customer.md` (PRF-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
