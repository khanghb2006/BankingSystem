# Spec branches/04: Admin đóng hoặc mở lại chi nhánh

**Module:** `branches` · **Task:** 8 · **Use case:** UC-07 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 02

## Mục đích

Admin đổi trạng thái chi nhánh.

## Một spec = một commit

- Code: `feat(branches): admin changes branch status`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(branches): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Branches/Dtos/UpdateBranchStatusRequestDto.cs` | Mới |
| `BankingSystem.Api/Features/Branches/BranchRepository.cs` | `UpdateStatusAsync` |
| `BankingSystem.Api/Features/Branches/BranchService.cs, IBranchService.cs` | `UpdateStatusAsync` |
| `BankingSystem.Api/Features/Branches/BranchController.cs` | `PUT /api/branches/{id}/status` `[Authorize(Roles = "Admin")]` |
| `docs/tests/branches/branch.md` | Thêm ca |
| `BankingSystem.Tests/Features/Branches/BranchAdminTests.cs` | Test viết sau khi API build xanh |

## Không được sửa

- Spec 03
- Proc `sp_branch_update_status`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_branch_update_status` · `@branch_id`, `@new_status` · trả `vw_Branch` · lỗi 55000–55002

## Endpoint

`PUT /api/branches/{id}/status` · Admin

## Quy tắc

- Trạng thái ngoài bảng lookup → `404` / `55001` (message `Invalid status.`); DTO chỉ kiểm bắt buộc và độ dài, không hard-code danh sách trạng thái.
- Chi nhánh không tồn tại → `404` / `55000`.

## Tiêu chí nghiệm thu

- [ ] Đổi trạng thái → xem lại thấy giá trị mới

## Ca test

`docs/tests/branches/branch.md`

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
