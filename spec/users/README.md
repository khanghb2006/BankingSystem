# Module: Người dùng (Users)

**Feature:** `BankingSystem.Api/Features/Users/`. Mỗi spec dưới đây là **một commit** với mục đích riêng, kèm danh sách file được đụng và không được sửa. Làm theo thứ tự số; spec sau phụ thuộc spec trước.

| Spec | Việc | Task | Trạng thái | Phụ thuộc |
|---|---|---|---|---|
| [01-customer-create-profile](01-customer-create-profile.md) | Khách hàng tạo hồ sơ | 6 | Xong | auth/04 |
| [02-customer-get-me](02-customer-get-me.md) | Khách hàng xem hồ sơ của mình | 6 | Xong | 01 |
| [03-customer-update-me](03-customer-update-me.md) | Khách hàng sửa hồ sơ của mình | 6 | Xong | 02 |
| [04-customer-search](04-customer-search.md) | Nhân viên tìm khách hàng | 6 | Xong | 01 |
| [05-customer-overview](05-customer-overview.md) | Nhân viên xem tổng quan khách hàng | 6 | Xong | 01 |
| [06-employee-create-profile](06-employee-create-profile.md) | Admin tạo hồ sơ nhân viên | 7 | Xong | auth/10 |
| [07-employee-get-me](07-employee-get-me.md) | Nhân viên xem hồ sơ của mình | 7 | Xong | 06 |
| [08-employee-update-me](08-employee-update-me.md) | Nhân viên sửa hồ sơ của mình | 7 | Xong | 07 |
| [09-employee-update-position](09-employee-update-position.md) | Admin đổi chức vụ nhân viên | 7 | Xong | 06, 07 |
| [10-employee-update-status](10-employee-update-status.md) | Admin đổi trạng thái nhân viên | 7 | Chưa làm | 06, 07 |
| [11-employee-assign-branch](11-employee-assign-branch.md) | Admin chuyển chi nhánh cho nhân viên | 7 | Chưa làm | 06, 07 |
| [12-employee-search](12-employee-search.md) | Admin xem danh sách tóm tắt nhân viên | 7 | Chưa làm | 06, 07 |
| [13-customer-assign-branch](13-customer-assign-branch.md) | Nhân viên chuyển chi nhánh cho khách hàng | 7 | Chưa làm | 06, 07, 11 |

Contract chung: [`docs/api/api_contract.md`](../../docs/api/api_contract.md). Ca test: [`docs/tests/`](../../docs/tests/README.md).
