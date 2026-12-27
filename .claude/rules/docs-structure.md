# Cấu trúc tài liệu

```
docs/
├── requirements/   SRS
├── architecture/   system_design, pipeline (CI/CD)
├── api/            api_contract
├── database/       schema
├── tests/          ca test theo module: auth/, users/, ...
├── process/        quy trình (quy ước commit)
└── guides/         sổ tay học tập
spec/               spec nhỏ theo module: spec/<module>/NN-<slug>.md, mỗi spec một commit (mẫu: spec/_template.md)
```

- Tài liệu mới đặt vào đúng thư mục loại ở trên; ca test của module `X` đặt tại `docs/tests/<X>/`.
- Module mới: tạo `spec/<module>/README.md` (mục lục) và các spec `NN-<slug>.md` từ `spec/_template.md`; thêm một dòng vào `spec/README.md`.
- Spec là hàng rào: mỗi spec ghi "Chỉ được đụng vào" và "Không được sửa"; làm đúng phạm vi đó, cần mở rộng thì hỏi.
- Di chuyển hay đổi tên file `.md` thì sửa luôn mọi link trỏ tới nó và comment đường dẫn trong `BankingSystem.Tests/`; chạy lại kiểm tra link trước khi báo xong.
- Ca test: tên mã ca (`ADM-01`, `EMP-07`...) ổn định, không đánh số lại khi thêm ca.
