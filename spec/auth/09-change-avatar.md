# Spec auth/09: Đổi ảnh đại diện (lưu URL)

**Module:** `auth` · **Task:** 6 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** 06

## Mục đích

Người dùng lưu đường dẫn ảnh đại diện. Ứng dụng không nhận file: client tự đăng ảnh rồi gửi URL.

## Một spec = một commit

- Code: `feat(auth): change account avatar url`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/ChangeImageRequestDto.cs, ImageUpdatedResponseDto.cs` | Body `imageUrl`; response `accountId`, `imageUrl`, `updatedAt` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `ChangeImageAsync` |
| `BankingSystem.Api/Features/Auth/Account/AccountService.cs, IAccountService.cs` | `ChangeImageAsync` |
| `BankingSystem.Api/Features/Auth/Account/AccountController.cs` | `PUT me/image` |
| `BankingSystem.Tests/Features/Auth/ImageTests.cs` | Test IMG-xx |

## Không được sửa

- Lưu byte ảnh vào SQL Server hay thư mục server
- Proc `sp_account_change_image`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_change_image` · `@account_id`, `@image_url` (≤ 2048) · lỗi 160000 / 160010 / 160020

## Endpoint

`PUT /api/auth/me/image` · mọi vai trò

## Quy tắc

- `imageUrl` chỉ `http` / `https`, ≤ 2048 ký tự, không khoảng trắng (client gắn vào `<img>`).
- `accountId` lấy từ token.

## Tiêu chí nghiệm thu

- [x] Đổi ảnh đại diện → `200` với `accountId`, `imageUrl`, `updatedAt`
- [x] `javascript:` hay URL quá dài → `400`

## Ca test

`docs/tests/users/customer.md` (IMG-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
