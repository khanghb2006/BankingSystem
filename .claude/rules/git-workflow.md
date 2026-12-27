# Quy tắc git

- **Commit: phải hỏi người dùng trước** và chỉ commit sau khi được đồng ý. Nói rõ file nào, message nào.
- **Message commit không có dòng `Co-Authored-By`** (cũng không có dòng "Generated with Claude Code" trong mô tả PR). `.claude/settings.json` đã tắt phần tự thêm, và đừng viết tay vào.
- Message theo Conventional Commits, tiếng Anh, ví dụ `feat(employees): create employee profile` (xem `docs/process/commit_convention.md`).
- **Không tự `git push`, `reset`, `rebase`, `switch`, `merge`, mở hay merge PR.** Chỉ gợi ý lệnh để người dùng tự gõ, trừ khi họ nói rõ làm.
- Không dùng `git checkout` / `git restore` để hoàn tác thay đổi chưa commit của người dùng.
- Quy trình branch và PR: `AGENTS.md` §5.1 (mỗi task một branch, merge qua PR trên GitHub; người dùng tự viết mô tả PR, agent góp ý).
