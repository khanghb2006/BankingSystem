# Spec <module>/<NN>: <Việc làm>

**Module:** `<module>` · **Task:** <n> · **Use case:** UC-xx · **Trạng thái:** Chưa làm / Đang làm / Xong · **Phụ thuộc:** <spec trước>

## Mục đích

Một đến hai câu: spec này cho ai làm được gì, và vì sao tách riêng.

## Một spec = một commit

- Code: `feat(<scope>): <mô tả>`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(<scope>): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/<X>/...` | ... |

## Không được sửa

- Spec khác, proc `sp_...`, ...
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_...` · `@tham_số`, ... · lỗi: mở file `.sql` lấy mã lỗi

## Endpoint

`METHOD /api/...` · vai trò

## Quy tắc

- Mỗi dòng một ý, nói rõ lỗi trả về khi vi phạm.

## Tiêu chí nghiệm thu

- [ ] Điều kiện kiểm được bằng test

## Ca test

`docs/tests/<module>/<tên>.md` (mã ca)

## Tuân theo AGENTS.md

- §3 điều ...; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
