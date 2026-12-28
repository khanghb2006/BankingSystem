# Spec branches/02: Admin mở chi nhánh

**Module:** `branches` · **Task:** 8 · **Use case:** UC-07 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 01

## Mục đích

Admin tạo chi nhánh mới. Đây cũng là lúc khoá các endpoint ghi của chi nhánh bằng vai trò Admin.

## Một spec = một commit

- Code: `feat(branches): admin creates branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(branches): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Branches/Dtos/CreateBranchRequestDto.cs` | Mới |
| `BankingSystem.Api/Features/Branches/BranchRepository.cs` | `CreateAsync` |
| `BankingSystem.Api/Features/Branches/BranchService.cs, IBranchService.cs` | `CreateAsync` |
| `BankingSystem.Api/Features/Branches/BranchController.cs` | `POST /api/branches` `[Authorize(Roles = "Admin")]` |
| `docs/tests/branches/branch.md` | Ca test, tạo trước khi viết test |
| `BankingSystem.Tests/Features/Branches/BranchAdminTests.cs` | Test viết sau khi API build xanh |

## Không được sửa

- `GET` công khai của spec 01
- Proc `sp_branch_create`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_branch_create` · `@branch_name`, `@address`, `@phone_number` · trả `vw_Branch` · lỗi 51000–51003

## Endpoint

`POST /api/branches` · Admin

## Quy tắc

- Tên, địa chỉ, số điện thoại bắt buộc; thiếu → `400`.
- Không phải Admin → `403`.

## Tiêu chí nghiệm thu

- [ ] Admin mở chi nhánh → xuất hiện trong danh sách
- [ ] Khách hay nhân viên gọi → `403`

## Ca test

`docs/tests/branches/branch.md`

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
