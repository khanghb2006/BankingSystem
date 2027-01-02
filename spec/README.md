# Spec theo module

Mỗi module một thư mục; mỗi thư mục gồm các **spec nhỏ, mỗi spec là một commit** với một mục đích riêng. Spec nói rõ: được đụng vào file nào, không được sửa gì, proc và endpoint nào, quy tắc nào, và khi nào coi là xong. Định dạng JSON và mã lỗi chi tiết vẫn ở [`docs/api/api_contract.md`](../docs/api/api_contract.md), không chép lại.

| Module | Thư mục | Use case | Task (PLAN) | Số spec |
|---|---|---|---|---|
| Xác thực | [`auth/`](auth/README.md) | UC-01, UC-02, UC-03, UC-06 (bước 1) | 3, 4, 5, 6, 7 | 10 (xong) |
| Người dùng | [`users/`](users/README.md) | UC-04, UC-05, UC-06 | 6, 7 | 13 (12 xong, 1 chưa làm) |
| Chi nhánh | [`branches/`](branches/README.md) | UC-07 | 2, 8 | 5 (2 xong, 3 bỏ) |
| Tài khoản ngân hàng | [`accounts/`](accounts/README.md) | UC-08, UC-09 | 9 | 4 (xong) |
| Giao dịch | [`transactions/`](transactions/README.md) | UC-10, UC-13 | 10 | 4 (chưa làm) |

Module sau (thẻ, vay, tiết kiệm, thông báo, thống kê) **chưa có thư mục**: tạo khi bắt đầu task tương ứng, mỗi spec theo [`_template.md`](_template.md).

## Quy ước

- Tên file `NN-<slug>.md`; số `NN` là thứ tự làm trong module, spec sau phụ thuộc spec trước.
- **Một spec = một commit code** (`feat(...)`), kèm một commit test riêng sau khi ca test đã ghi vào `docs/tests/`. Việc ngoài danh sách "Chỉ được đụng vào" thì tách spec khác.
- "Không được sửa" là hàng rào: nếu thấy cần chạm vào đó, dừng lại và hỏi, đừng tự mở rộng spec.
- Thứ tự một spec: spec → người dùng gõ code → ca test vào `docs/tests/<module>/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
- Tuân theo [`AGENTS.md`](../AGENTS.md) §3 (mỗi spec ghi các điều áp dụng).
- Đổi quyết định thì sửa spec trước, rồi mới sửa code.
