# Tài liệu dự án Banking System

Mỗi file trả lời một câu hỏi. Đọc theo thứ tự từ trên xuống.

| # | File | Tên gọi trong ngành | Trả lời câu hỏi |
|---|---|---|---|
| 1 | [`requirements/SRS.md`](requirements/SRS.md) | **SRS**: Software Requirements Specification | Hệ thống phải làm gì? Ai dùng? Use case, yêu cầu, quy tắc nghiệp vụ |
| 2 | [`architecture/system_design.md`](architecture/system_design.md) | **SDD**: System Design Document / Technical Design Doc | Hệ thống được xây thế nào và vì sao? Kiến trúc, cấu trúc thư mục, quyết định thiết kế |
| 3 | [`architecture/pipeline.md`](architecture/pipeline.md) | Runtime flow + **CI/CD pipeline** | Một request / nghiệp vụ chạy qua đâu? Code đi từ máy tới bản chạy thế nào? |
| 4 | [`api/api_contract.md`](api/api_contract.md) | **API Contract** / Interface Spec | Định dạng JSON, endpoint, mã lỗi chính xác là gì? |
| 5 | [`database/schema.md`](database/schema.md) | Database Design | Các bảng được thiết kế ra sao? |
| 6 | [`convention.md`](convention.md) | Coding / Naming Convention | Quy ước đặt mã định danh |
| — | [`../PLAN.md`](../PLAN.md) | **Roadmap** / Implementation Plan | Làm gì trước, làm gì sau, khi nào coi là xong? |

## Cấu trúc thư mục

```
docs/
├── requirements/   Yêu cầu: SRS (use case, quy tắc nghiệp vụ)
├── architecture/   Thiết kế hệ thống, pipeline và CI/CD
├── api/            API contract (endpoint, JSON, mã lỗi)
├── database/       Thiết kế bảng
├── tests/          Ca test theo module: auth/, users/ (viết TRƯỚC khi viết test)
├── process/        Quy trình làm việc: quy ước commit
└── guides/         Sổ tay học tập (khái niệm, cú pháp, bài tự kiểm tra)
spec/               Đặc tả theo module (xem spec/README.md)
```

Thêm tài liệu mới: đặt vào thư mục đúng loại ở trên; ca test của module `X` vào `tests/<module>/`.

## Sổ tay (guides)

Sổ tay học tập, tách riêng khỏi tài liệu đặc tả ở trên: mỗi file giải thích **khái niệm và cú pháp** gặp khi làm một nhóm task, có sơ đồ, ví dụ code và bài tự kiểm tra. Ai mới vào repo, hoặc quên cú pháp, đọc ở đây.

| File | Nội dung | Liên quan |
|---|---|---|
| [`guides/Middleware.md`](guides/Middleware.md) | Middleware là gì, đọc từng dòng `CorrelationIdMiddleware`, từ điển cú pháp C# (so sánh C++), cú pháp test xUnit | Task 25 (M7) |
| [`process/commit_convention.md`](process/commit_convention.md) | Quy ước đặt tên commit (Conventional Commits), các loại và phạm vi, lệnh git thường dùng, cách sửa sai | Mọi task |
| [`guides/AuthRegistration.md`](guides/AuthRegistration.md) | Bài học Task 3: luồng đăng ký, OTP, kích hoạt; record và validation; bảo mật; sáu lỗi đã gặp; cách đọc kết quả test; bài tự kiểm tra | Task 3 (M1) |
| [`guides/login.md`](guides/login.md) | Bài học Task 4 phần đăng nhập: luồng login, thứ tự kiểm mật khẩu/trạng thái, tuple và record, thiết kế 23 ca LOG, các lỗi đã gặp, red → green, bài tự kiểm tra | Task 4 (M1) |

Quy ước: mỗi chủ đề một file trong `guides/`, đặt tên theo chủ đề, và thêm một dòng vào bảng trên.

**Đã biết lệch nhau:** `convention.md` ghi *mọi* ID đều là `NCHAR(10)` có tiền tố. Schema thực tế chỉ dùng kiểu này cho Customer / Employee / Branch; các bảng còn lại dùng `BIGINT IDENTITY`. Tin [`api/api_contract.md`](api/api_contract.md) §1.1 cho tới khi `convention.md` được sửa.
