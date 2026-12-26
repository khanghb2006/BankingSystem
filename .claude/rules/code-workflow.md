# Quy tắc viết code

## Code spec và code core (`BankingSystem.Api/`, `database/`)

- **Viết code lên màn hình chat**, kèm giải thích ngắn: nó làm gì, vì sao viết vậy, thuộc task nào trong `PLAN.md`.
- **Không ghi vào file.** Người dùng tự gõ rồi tự review. Đưa từng phần nhỏ theo thứ tự Repository → Service → Controller.
- Ngoại lệ: người dùng nói rõ "sửa giùm" cho một chỗ cụ thể (ví dụ đổi một message trong proc).
- Code sạch, trừu tượng vừa đủ, comment tiếng Anh ngắn gọn nói lý do (không diễn giải từng dòng).

## Test (`BankingSystem.Tests/`)

- **Được ghi thẳng vào file**, mỗi lượt 1–2 file để diff đủ nhỏ cho người dùng review.
- **Viết ca test trước**: trước khi viết code test, ghi các ca vào `docs/tests/<module>/<tên>.md` (mã ca, tình huống, kỳ vọng, mức, cột Test để `[ ]`). Chỉ viết test sau khi người dùng đã gõ xong code API và `dotnet build` xanh.
- Test bám đúng mã ca; mỗi test có comment mã ca. Xong thì đánh dấu `[x]` trong file ca test.
- Chạy `dotnet test` (và `deploy.ps1 -Seed` nếu đổi DB) tới khi xanh rồi mới báo xong.

## Chung

- Đi đúng thứ tự task trong `PLAN.md`, không làm trước, không thêm thư viện hay abstraction "để sau dùng".
- Tài liệu `.md` chỉ ghi khi người dùng yêu cầu hoặc khi quy tắc này đòi (ca test, spec).
