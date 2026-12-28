# Spec branches/05: Nhân viên xem tổng quan chi nhánh

**Module:** `branches` · **Task:** 8 · **Use case:** UC-07 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 01

## Mục đích

Nhân viên và Admin xem tổng quan một chi nhánh.

## Một spec = một commit

- Code: `feat(branches): branch summary for staff`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(branches): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Branches/Dtos/BranchSummaryResponseDto.cs` | Mới; xem cột trong `sp_branch_get_summary` |
| `BankingSystem.Api/Features/Branches/BranchRepository.cs` | `GetSummaryAsync` |
| `BankingSystem.Api/Features/Branches/BranchService.cs, IBranchService.cs` | `GetSummaryAsync` |
| `BankingSystem.Api/Features/Branches/BranchController.cs` | `GET /api/branches/{id}/summary` `[Authorize(Roles = "Employee,Admin")]` |
| `docs/tests/branches/branch.md` | Thêm ca |
| `BankingSystem.Tests/Features/Branches/BranchAdminTests.cs` | Test viết sau khi API build xanh |

## Không được sửa

- Spec 02–04
- Proc `sp_branch_get_summary`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_branch_get_summary` · `@branch_id` · lỗi 52000

## Endpoint

`GET /api/branches/{id}/summary` · Employee, Admin

## Quy tắc

- Khách hoặc Guest gọi → `401` / `403`.
- Chi nhánh không tồn tại → `404` / `52000`.

## Tiêu chí nghiệm thu

- [ ] Nhân viên xem tổng quan chi nhánh

## Ca test

`docs/tests/branches/branch.md`

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
