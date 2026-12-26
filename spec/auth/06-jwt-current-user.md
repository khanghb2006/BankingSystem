# Spec auth/06: Xác thực JWT và người gọi hiện tại

**Module:** `auth` · **Task:** 4 · **Use case:** UC-02 · **Trạng thái:** Xong · **Phụ thuộc:** 05

## Mục đích

Request sau đăng nhập được tin nhờ JWT; mọi feature lấy người gọi qua `ICurrentUser` thay vì đọc claim. Kèm `GET /api/auth/me`.

## Một spec = một commit

- Code: `feat(auth): validate jwt and expose current user`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Program.cs` | `AddJwtBearer`, thứ tự `UseAuthentication` trước `UseAuthorization`, envelope 401 / 403 |
| `BankingSystem.Api/Common/ICurrentUser.cs, CurrentUser.cs` | `AccountId`, `Role` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `GetCredentialsByIdAsync` |
| `BankingSystem.Api/Features/Auth/Account/AccountService.cs, IAccountService.cs` | `GetAccountAsync` |
| `BankingSystem.Api/Features/Auth/Account/AccountController.cs` | `GET me` |
| `BankingSystem.Tests/Features/Auth/LoginTests.cs` | Ca bảo vệ `/me` bằng JWT |

## Không được sửa

- Phát token (spec 05)
- Policy tự viết: dùng `[Authorize(Roles = ...)]`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_get_credentials` (`@account_id`)

## Endpoint

`GET /api/auth/me` · mọi vai trò

## Quy tắc

- Không token / token sai → `401` envelope JSON, không trả HTML.
- Sai vai trò → `403` envelope.
- Tài khoản bị xoá sau khi cấp token → `401`.

## Tiêu chí nghiệm thu

- [x] Có token → `/me` trả đúng chủ token
- [x] Thiếu hoặc sai token → `401`

## Ca test

`docs/tests/auth/login.md`

## Tuân theo AGENTS.md

- §3 điều 1, 2, 6, 7; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
