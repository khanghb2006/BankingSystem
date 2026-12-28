# Spec branches/01: Xem danh sách và chi tiết chi nhánh

**Module:** `branches` · **Task:** 2 · **Use case:** UC-07 · **Trạng thái:** Xong · **Phụ thuộc:** —

## Mục đích

Ai cũng xem được danh sách chi nhánh và thông tin một chi nhánh.

## Một spec = một commit

- Code: `feat(branches): public branch list`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(branches): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Branches/Dtos/BranchResponseDto.cs` | Response |
| `BankingSystem.Api/Features/Branches/BranchRepository.cs` | `SearchAsync`, `GetByIdAsync` |
| `BankingSystem.Api/Features/Branches/BranchService.cs, IBranchService.cs` | Phân trang bằng `Pagination.Slice` |
| `BankingSystem.Api/Features/Branches/BranchController.cs` | `GET /api/branches`, `GET /api/branches/{id}` |
| `BankingSystem.Tests/Features/Branches/BranchApiTests.cs` | Test |

## Không được sửa

- Endpoint ghi (spec 02–04)
- Phần `Common/` đã dùng chung
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_branch_search` (`@branch_name`, `@status`), `dbo.sp_branch_get_info` · lỗi 53xxx

## Endpoint

`GET /api/branches`, `GET /api/branches/{id}` · Guest

## Quy tắc

- `branchId` `NCHAR(10)` phải `.Trim()`.
- Chi nhánh không tồn tại → `404`.

## Tiêu chí nghiệm thu

- [x] Guest xem được danh sách chi nhánh

## Ca test

`BankingSystem.Tests/Features/Branches/BranchApiTests.cs` (chưa có file ca test riêng)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 3, 5, 6; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
