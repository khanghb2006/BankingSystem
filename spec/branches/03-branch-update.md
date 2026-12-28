# Spec branches/03: Admin sửa thông tin chi nhánh

**Module:** `branches` · **Task:** 8 · **Use case:** UC-07 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 02

## Mục đích

Admin sửa tên, địa chỉ, số điện thoại chi nhánh (trường nào gửi mới đổi).

## Một spec = một commit

- Code: `feat(branches): admin updates branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(branches): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Branches/Dtos/UpdateBranchRequestDto.cs` | Mới; trường tùy chọn |
| `BankingSystem.Api/Features/Branches/BranchRepository.cs` | `UpdateAsync` |
| `BankingSystem.Api/Features/Branches/BranchService.cs, IBranchService.cs` | `UpdateAsync` |
| `BankingSystem.Api/Features/Branches/BranchController.cs` | `PUT /api/branches/{id}` `[Authorize(Roles = "Admin")]` |
| `docs/tests/branches/branch.md` | Thêm ca |
| `BankingSystem.Tests/Features/Branches/BranchAdminTests.cs` | Test viết sau khi API build xanh |

## Không được sửa

- Spec 02, 04
- Proc `sp_branch_update`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_branch_update` · `@branch_id`, `@branch_name`, `@address`, `@phone_number` (NULL = giữ nguyên) · trả `vw_Branch` · lỗi 56000–56001

## Endpoint

`PUT /api/branches/{id}` · Admin

## Quy tắc

- Chi nhánh không tồn tại → `404`.

## Tiêu chí nghiệm thu

- [ ] Sửa chi nhánh → xem lại thấy giá trị mới

## Ca test

`docs/tests/branches/branch.md`

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
