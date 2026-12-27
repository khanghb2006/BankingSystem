# 🎓 Bài học Task 4 (phần 1): Đăng nhập, phát token và test đăng nhập

> Tổng hợp những gì đã học khi làm **phần đăng nhập của Task 4** (UC-02, FR-07): luồng xử lý một lượt đăng nhập, vì sao thứ tự kiểm tra quan trọng, cách test 23 ca LOG, các lỗi đã gặp và cách đọc chúng.
> Lý thuyết JWT (cấu trúc token, chữ ký, cấu hình xác thực, phân quyền) nằm ở [`security.md`](security.md). File này chỉ nói về những gì **đã làm** trong dự án.
> Cách học: đọc phần 1–3 để nắm luồng, phần 6 để nhớ **vì sao mỗi lỗi xảy ra**, rồi tự trả lời phần 9 mà không nhìn đáp án.

| Ký hiệu | Nghĩa |
|---|---|
| 🟢 | Đúng / nên làm / đã xong |
| 🔴 | Sai / lỗi / nguy hiểm |
| 🟡 | Cẩn thận / còn dang dở |
| 🔵 | Khái niệm cần nhớ |
| 🛡️ | Liên quan bảo mật |

## 📑 Mục lục

1. [Bức tranh tổng thể](#1-️-bức-tranh-tổng-thể)
2. [Bản đồ file và trách nhiệm](#2--bản-đồ-file-và-trách-nhiệm)
3. [Thứ tự kiểm tra trong `AuthenticateAsync`](#3-️-thứ-tự-kiểm-tra-trong-authenticateasync)
4. [Cú pháp và khái niệm mới](#4--cú-pháp-và-khái-niệm-mới)
5. [Thiết kế bộ test đăng nhập](#5--thiết-kế-bộ-test-đăng-nhập)
6. [Các lỗi đã gặp](#6--các-lỗi-đã-gặp)
7. [Cách đọc kết quả test](#7--cách-đọc-kết-quả-test)
8. [Trạng thái và việc còn lại](#8--trạng-thái-và-việc-còn-lại)
9. [Tự kiểm tra](#9--tự-kiểm-tra)
10. [Bảng lệnh nhanh](#10-️-bảng-lệnh-nhanh)

---

## 1. 🗺️ Bức tranh tổng thể

Một request `POST /api/auth/login` đi qua 3 tầng, gọi **2 proc**: một proc đọc thông tin đăng nhập, một proc ghi lịch sử.

```mermaid
sequenceDiagram
    actor U as User
    participant C as AuthController
    participant S as AuthService
    participant R as AuthRepository
    participant DB as SQL Server

    U->>C: POST /api/auth/login {username, password}
    C->>C: lấy IP + User-Agent
    C->>S: LoginAsync(request, ip, device)
    S->>R: GetCredentialsAsync(username)
    R->>DB: dbo.sp_account_get_credentials
    DB-->>S: hash, role, status (hoặc không có dòng nào)
    S->>S: VerifyHashedPassword
    S->>R: CreateLoginHistoryAsync(Successful / Failed)
    R->>DB: dbo.sp_login_history_create
    S->>S: ký JWT (60 phút)
    S-->>U: { token, account }
```

| Tình huống | HTTP | `error.domain` | Lịch sử đăng nhập |
|---|---|---|---|
| Username không tồn tại | `401` | `auth` | Không ghi (không có tài khoản để gắn) |
| Sai mật khẩu | `401` | `auth` | `Failed` |
| Đúng mật khẩu, tài khoản không `Active` | `403` | `auth` | `Failed` |
| Đúng mật khẩu, tài khoản `Active` | `200` | — | `Successful` |

> [!IMPORTANT]
> 🛡️ **Nguyên tắc cốt lõi:** người không biết mật khẩu thì không được biết thêm điều gì, kể cả username có tồn tại không hay tài khoản đang ở trạng thái nào.

🔵 **Không gọi `sp_account_login`.** Proc đó so `password_hash = @password`, tức so chuỗi bằng nhau. Nhưng `PasswordHasher` sinh hash có **salt ngẫu nhiên**, nên cùng một mật khẩu băm hai lần cho ra hai chuỗi khác nhau. Vì vậy phải đọc hash ra rồi so ở tầng C# bằng `VerifyHashedPassword` ([`api_contract.md`](../api/api_contract.md)).

---

## 2. 🗂️ Bản đồ file và trách nhiệm

| File | Trách nhiệm |
|---|---|
| [`AccountController.cs`](../../BankingSystem.Api/Features/Auth/Account/AccountController.cs) | Lấy IP (`RemoteIpAddress`) và `User-Agent`. Thiếu thì dùng `"unknown"`. Gọi service, bọc kết quả vào envelope |
| [`AccountService.cs`](../../BankingSystem.Api/Features/Auth/Account/AccountService.cs) | `AuthenticateAsync`: kiểm mật khẩu, kiểm trạng thái, ghi lịch sử. `IssuedToken`: ký JWT. `Truncate`: cắt chuỗi cho vừa cột |
| [`AuthRepository.cs`](../../BankingSystem.Api/Features/Auth/AuthRepository.cs) | `GetCredentialsAsync` (trả `null` khi không có dòng), `CreateLoginHistoryAsync` |
| [`AccountCredentials.cs`](../../BankingSystem.Api/Features/Auth/AccountCredentials.cs) | Record nội bộ **có chứa hash**, nên nằm ngoài `Dtos/`. Override `ToString` để log không lộ hash |
| [`LoginRequestDto.cs`](../../BankingSystem.Api/Features/Auth/Dtos/LoginRequestDto.cs) | `Username` tối đa 50, `Password` tối đa 128. Override `ToString` để không log mật khẩu |
| [`LoginResponseDto.cs`](../../BankingSystem.Api/Features/Auth/Dtos/LoginResponseDto.cs) | `{ token, account }`, với `account` là `AccountResponseDto` (không có hash) |
| [`LoginTests.cs`](../../BankingSystem.Tests/Features/Auth/LoginTests.cs) | 23 ca LOG, 28 lần chạy |
| [`TestDatabase.cs`](../../BankingSystem.Tests/Support/TestDatabase.cs) | Thêm `GetLatestLoginHistoryAsync`, `CountLoginHistoryAsync`, `SetAccountStatusAsync` |
| [`LoginHistoryEntry.cs`](../../BankingSystem.Tests/Support/LoginHistoryEntry.cs) | Record cho một dòng `LoginHistory` mà test đọc ra |

🔵 **Request và Response:** Request là dữ liệu **đi vào**, do client gửi nên không tin được, vì vậy validation (`[Required]`, `[MaxLength]`) nằm ở đây. Response là dữ liệu **đi ra**, nên chỉ cần đảm bảo không chứa thứ nhạy cảm.

---

## 3. ⚖️ Thứ tự kiểm tra trong `AuthenticateAsync`

```text
1. Không tìm thấy username         → 401   (không ghi lịch sử)
2. Ghi lịch sử: Successful nếu (đúng mật khẩu VÀ Active), ngược lại Failed
3. Sai mật khẩu                    → 401
4. Không Active                    → 403
5. Trả tài khoản để ký token
```

🛡️ **Vì sao kiểm mật khẩu trước trạng thái?** Thử đảo thứ tự:

| Thứ tự | Kẻ tấn công chỉ biết username, gửi mật khẩu bừa | Kẻ tấn công biết được |
|---|---|---|
| 🟢 Mật khẩu trước | Luôn `401` | Không biết gì |
| 🔴 Trạng thái trước | `403` nếu tài khoản `Pending`/`Locked` | Username có thật, và đang bị khoá |

Ca **LOG-10** (tài khoản `Pending` + sai mật khẩu → `401`) tồn tại để giữ đúng thứ tự này. Ai đảo thứ tự sau này, test sẽ đỏ.

🛡️ **Một thông báo cho hai nguyên nhân.** `InvalidCredentials()` trả cùng `"Invalid username or password"` cho cả "không có username" lẫn "sai mật khẩu". Ca **LOG-08** so trực tiếp hai chuỗi `message`.

🔵 **Ghi lịch sử trước khi ném lỗi.** Nếu ném `401` trước rồi mới ghi, lượt sai sẽ không bao giờ được ghi lại. Task 19 (xem lịch sử) và Task 21 (khoá sau nhiều lần sai) đều cần dữ liệu này.

🔵 **`Truncate` trước khi gọi proc.** Cột `ip_address` là `VARCHAR(50)`, cột `device` là `NVARCHAR(100)`. Trình duyệt có thể gửi User-Agent dài hơn 100 ký tự. Nếu không cắt, proc lỗi và người dùng không đăng nhập được chỉ vì trình duyệt của họ.

---

## 4. 🔤 Cú pháp và khái niệm mới

### 4.1 Tuple có tên và record: chọn cái nào 🔵

```csharp
// Tuple: private, only inside LoginTests
private async Task<(long AccountId , string Username , string Password)> CreateAccountAsync(...)

// Record: public, returned by the shared TestDatabase
public record LoginHistoryEntry(string Status , string IpAddress , string Device);
```

| Câu hỏi | Tuple | Record |
|---|---|---|
| Dữ liệu có đi ra ngoài class không? | Không, hàm `private` | Có, hàm `public` dùng chung |
| Có tên kiểu không? | Không | Có tên nghiệp vụ |
| Thêm field sau này | Sửa mọi chữ ký | Sửa một chỗ |

**Quy tắc đã dùng:** nội bộ một class thì dùng tuple. Đi qua ranh giới `public` thì dùng record. Khi một file test thứ hai cũng cần `CreateAccountAsync` (rất có thể là Task 5), chuyển nó sang `ApiTestHelpers` và đổi kiểu trả về thành record.

### 4.2 Hai nghĩa của dấu `?` 🔵

| Viết | Kiểu gốc | `?` nghĩa là | Đọc giá trị |
|---|---|---|---|
| `(string Status, ...)?` | Tuple là **struct** | `Nullable<T>`: một hộp bọc ngoài | `history.Value.Status` |
| `LoginHistoryEntry?` | Record là **class** | Chỉ là chú thích cho compiler | `history.Status` |

Sau `Assert.NotNull(history)`, compiler biết `history` không null, nên không cảnh báo nữa.

`(await ...)?.Status`: toán tử `?.` trả `null` nếu vế trái null, thay vì ném `NullReferenceException`. Khi đó `Assert.Equal("Failed", null)` fail với thông báo rõ ràng.

### 4.3 Đọc nhiều cột bằng `ExecuteReaderAsync` 🔵

| Hàm | Dùng khi | Trả về |
|---|---|---|
| `ExecuteScalarAsync()` | `SELECT` một giá trị (`COUNT(*)`, một cột) | Ô đầu tiên của dòng đầu tiên |
| `ExecuteReaderAsync()` | `SELECT` nhiều cột | `reader`, đọc bằng `ReadAsync()` + `GetString(i)` |
| `ExecuteNonQueryAsync()` | `UPDATE` / `INSERT` / `DELETE` | Số dòng bị ảnh hưởng |

`reader.ReadAsync()` trả `false` khi không có dòng nào, và hàm trả `null`. `GetString(0)` là cột đầu tiên trong `SELECT`, đếm từ 0.

### 4.4 Raw string literal và switch expression 🔵

```csharp
[InlineData("""{"username":"","password":"Sup3rSecret!"}""")]
```

`"""..."""` (C# 11): bên trong không cần escape `"`, rất tiện khi viết JSON.

```csharp
json = json switch
{
    "LONG_USERNAME" => JsonSerializer.Serialize(new { username = new string('a' , 51) , password = "..." }),
    _ => json
};
```

**Vì sao cần mẹo này:** attribute như `[InlineData]` chỉ nhận **hằng số lúc compile**, không gọi được `new string('a', 51)`. Vì vậy test truyền vào một chuỗi đánh dấu, rồi đổi thành dữ liệu thật bên trong test. `_` là nhánh mặc định.

### 4.5 `PostAsJsonAsync` và `PostAsync` + `StringContent` 🔴

| Gọi | Server nhận |
|---|---|
| `PostAsJsonAsync(url, new { username, password })` | `{"username":"...","password":"..."}` 🟢 |
| `PostAsJsonAsync(url, "{\"username\":...}")` | `"{\"username\":...}"`: một **chuỗi JSON**, không phải object 🔴 |
| `PostAsJsonAsync(url, new StringContent(...))` | Chính object `StringContent` bị serialize 🔴 |
| `PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"))` | Đúng nguyên văn `json` 🟢 |

`PostAsJsonAsync` **luôn serialize** tham số thứ hai. Muốn gửi nguyên văn (thiếu field, body rỗng, JSON hỏng) thì dùng `PostAsync` + `StringContent`. Đây là hàm `PostRawAsync` trong `LoginTests`.

### 4.6 `HttpRequestMessage` để gắn header riêng 🔵

```csharp
var request = new HttpRequestMessage(HttpMethod.Post , LoginUrl)
{
    Content = JsonContent.Create(new { username , password })
};
request.Headers.TryAddWithoutValidation("User-Agent" , userAgent);
return m_client.SendAsync(request);
```

`PostAsJsonAsync` không cho gắn header theo từng request. `TryAddWithoutValidation` thêm header mà không kiểm định dạng, nên gửi được chuỗi tuỳ ý như 150 chữ `a`. Còn `.Add()` sẽ ném lỗi nếu giá trị không đúng cú pháp User-Agent.

### 4.7 Giải mã token trong test 🔵

```csharp
var token = new JsonWebToken(tokenString);
token.Subject;                    // claim "sub"
token.GetClaim("username").Value; // any claim by name
token.ValidTo;                    // "exp" as a UTC DateTime
```

🟡 Cách này **chỉ đọc** payload, **không kiểm chữ ký**. Kiểm chữ ký là việc của middleware JWT, và được test ở các ca ME-*.

`Assert.InRange(token.ValidTo, calledAt.AddMinutes(59), calledAt.AddMinutes(61))`: không so `exp` bằng đúng 60 phút, vì giữa lúc test gọi API và lúc server ký token có vài mili giây chênh lệch.

### 4.8 Tham số tuỳ chọn và named argument 🔵

```csharp
private Task<HttpResponseMessage> LoginAsync(string username , string password , string? userAgent = null)
CreateAccountAsync(active : true , password : new string('a' , 128));
```

`= null` biến tham số thành tuỳ chọn. Không truyền thì nó nhận giá trị mặc định. `active : true` là **named argument**: tên phải khớp đúng tên tham số trong khai báo.

### 4.9 Range operator 🔵

`userAgent[..100]` (C# 8) lấy ký tự từ đầu đến trước vị trí 100. `Guid.NewGuid().ToString("N")[..20]` lấy 20 ký tự đầu của Guid.

---

## 5. 🧪 Thiết kế bộ test đăng nhập

Ca test chi tiết: [`docs/tests/auth/login.md`](../tests/auth/login.md). Bốn nhóm, mỗi nhóm một commit:

| Phần | Ca | Kiểm chứng điều gì |
|---|---|---|
| 1. Thành công | LOG-01 đến 05 | `200` + token + profile; body không có `password`/`hash`; lịch sử `Successful` kèm IP và device; claim `sub`, `username`, `role`, `iss`, `aud`, `exp` |
| 2. Bị từ chối | LOG-06 đến 13 | `401` chung cho sai mật khẩu và username không tồn tại; `Pending` → `403`; `Pending` + sai mật khẩu → `401`; `Locked`/`Disabled` → `403`; mọi lượt đều được ghi |
| 3. Dữ liệu sai | LOG-14 đến 18 | Thiếu field, chuỗi rỗng, quá dài, body rỗng, JSON hỏng → `400 validation`, không bao giờ `500`; message không lặp lại mật khẩu |
| 4. Biên và tấn công | LOG-19 đến 23 | SQL injection → `401`; User-Agent dài được cắt còn 100; username khác hoa thường và có khoảng trắng cuối vẫn `200` |

### Kỹ thuật đã dùng

| Kỹ thuật | Ở đâu | Vì sao |
|---|---|---|
| Mỗi test tự tạo tài khoản mới (`Guid`) | `CreateAccountAsync` | DB giữ dữ liệu giữa các lần chạy; test không phụ thuộc nhau |
| Đọc thẳng DB | `GetLatestLoginHistoryAsync`, `GetPasswordHashAsync` | Chưa có API xem lịch sử (Task 19); hash cố ý không có trong response |
| Sửa DB để tạo tình huống | `SetAccountStatusAsync` (LOG-11) | Chưa có chức năng Admin khoá tài khoản (Task 19). Chỉ trong test; code production vẫn chỉ ghi qua proc |
| Gom ca giống nhau vào `[Theory]` | LOG-03/05, LOG-11, LOG-14 đến 17 | Chỉ khác dữ liệu đầu vào |
| Hàm assert dùng chung | `AssertRejectedAsync` | Mọi lượt bị từ chối: đúng envelope + domain `auth` + không có `token` |
| Duyệt đệ quy JSON | `FindSensitiveKeys` | Tìm key có chữ `password`/`hash` ở mọi tầng, không chỉ tầng đầu |
| **Kiểm tra giá trị biên** | `Login_PasswordAtRegistrationMaxLength_Succeeds` | 128 phải qua, 129 phải bị chặn. Ca 129 trong tài liệu không bắt được bug (xem Lỗi 4) |

### Kết quả đã chốt cho các ca ◇

| Ca | Kết quả | Lý do |
|---|---|---|
| LOG-21 | `200`, trả về username như lưu trong DB | Collation mặc định của SQL Server không phân biệt hoa thường |
| LOG-22 | `200` | SQL Server bỏ qua khoảng trắng cuối khi so sánh bằng `=` (chuẩn ANSI) |

🛡️ **LOG-19 (SQL injection) vì sao an toàn:** username đi vào proc qua **tham số** `@username`, không ghép vào câu SQL. `' OR 1=1 --` chỉ là một chuỗi bình thường, tức một username không tồn tại.

---

## 6. 🐞 Các lỗi đã gặp

### 🔴 Lỗi 1: Tên tham số SQL gõ sai một chữ

```csharp
"UPDATE Account SET status = @status WHERE account_id = @accountId"
command.Parameters.AddWithValue("@accoundId" , accountId);   // "accound"
```

```text
SqlException : Must declare the scalar variable "@accountId".
```

**Nguyên nhân:** SQL Server ghép tham số **theo tên chính xác**. Tham số gửi kèm mang tên khác, nên biến trong câu SQL chưa từng được khai báo.

### 🔴 Lỗi 2: Tên tham số theo tên cột thay vì tên biến

```csharp
"... WHERE account_id = @account_id AND ..."
command.Parameters.AddWithValue("@accountId" , accountId);
```

**Nguyên nhân:** tên biến trong câu SQL **không bắt buộc** giống tên cột, chỉ bắt buộc giống tên truyền vào `AddWithValue`. Quy ước của file: luôn dùng `@accountId`.

> [!TIP]
> Cả hai lỗi cùng một thông báo `Must declare the scalar variable`. Gặp thông báo này thì đặt câu SQL và dòng `AddWithValue` cạnh nhau rồi so từng ký tự.

### 🟡 Lỗi 3: `ExecuteScalarAsync` cho câu `UPDATE`

Vẫn chạy được, nhưng sai ý nghĩa: `UPDATE` không trả dòng nào. Dùng `ExecuteNonQueryAsync` để người đọc biết ngay câu lệnh không đọc dữ liệu (mục 4.3).

### 🔴 Lỗi 4: Giới hạn mật khẩu lệch giữa đăng ký và đăng nhập (bug thật trong API)

| DTO | Luật |
|---|---|
| `RegisterRequestDto` | `StringLength(128, MinimumLength = 8)` |
| `LoginRequestDto` (trước khi sửa) | `MaxLength(120)` |

**Hậu quả:** đăng ký với mật khẩu 121 đến 128 ký tự thành công, nhưng **không bao giờ đăng nhập được**.

**Vì sao LOG-16 không bắt được:** ca đó thử 129 ký tự, vượt cả hai giới hạn, nên test vẫn xanh. Phải thêm ca biên **128 ký tự → `200`** thì mới lộ bug.

**Sửa:** `MaxLength(128)` (commit `8988e0c`). Login không cần `MinimumLength`, vì mật khẩu quá ngắn thì đơn giản là sai mật khẩu, trả `401`.

### 🟡 Lỗi 5: Commit khi còn test đỏ

Commit test ca biên trước khi sửa DTO, nên repo có một test đỏ nằm trong lịch sử. Sửa bằng **commit mới**, không sửa commit cũ.

**Vì sao không được để test đỏ:** nếu quen nhìn thấy màu đỏ, đến khi có bug thật bạn sẽ không nhận ra. Definition of Done ([`pipeline.md`](../architecture/pipeline.md) §3.2) yêu cầu cả bộ test xanh.

### 🟡 Lỗi 6: Mở nhầm `LoginResponseDto` khi cần sửa `LoginRequestDto`

Validation luôn nằm ở **Request** (mục 2).

---

## 7. 🔬 Cách đọc kết quả test

### Assert fail hay exception?

| Dòng `Error Message` bắt đầu bằng | Nghĩa là | Ví dụ trong phần này |
|---|---|---|
| `Assert.Equal() Failure` | Code chạy hết, kết quả **khác kỳ vọng** | `Expected: OK / Actual: BadRequest` (Lỗi 4) |
| Tên exception (`SqlException`…) | Code **bị ném lỗi giữa chừng**, chưa tới assert | `Must declare the scalar variable` (Lỗi 1, 2) |

Dòng `TestDatabase.cs(119)` là nơi lệnh **được thực thi** và SQL Server trả lỗi. Chỗ sai thật có thể nằm vài dòng phía trên.

### Red → Green 🔵

Khi `Expected: OK` mà nhận `Actual: BadRequest`, **đừng sửa test cho khớp với code**. Hỏi trước: người dùng thật có quyền mong đợi điều gì?

```text
Đăng ký với mật khẩu 128 ký tự  → được chấp nhận
Đăng nhập đúng mật khẩu đó       → người dùng mong đợi 200
                                 → code trả 400 → code sai, không phải test sai
```

1. **Red:** viết test mô tả hành vi đúng, thấy nó đỏ.
2. **Green:** sửa code cho đến khi test xanh.

Test đỏ trước **chứng minh test thật sự bắt được bug**. Một test xanh ngay từ đầu có thể không kiểm tra điều bạn nghĩ.

### Đếm số test mong đợi

Mỗi `[Fact]` là 1 lần chạy. Mỗi `[InlineData]` của một `[Theory]` là 1 lần chạy. Kết quả cuối: 23 ca LOG ứng với **28 lần chạy**. Nếu số test trong output khác con số bạn đếm, hãy chạy `dotnet test --list-tests` để xem cụ thể có những test nào.

---

## 8. ✅ Trạng thái và việc còn lại

### 🟢 Đã xong

- [x] Đăng nhập: đọc credentials, kiểm mật khẩu, kiểm trạng thái, ghi lịch sử (`50b2fa6`, `b68a1a0`)
- [x] Phát JWT 60 phút với claim `sub`, `username`, `role` (`0c66078`)
- [x] Test LOG-01 đến LOG-23 (`20542b5`, `51ef920`, `3169d2e`, `105db9c`)
- [x] Sửa giới hạn mật khẩu khi đăng nhập (`8988e0c`)

### 🟡 Task 4 còn lại (theo thứ tự)

1. Bật JWT authentication trong `Program.cs`: `AddJwtBearer`, `UseAuthentication()` **trước** `UseAuthorization()` ([`security.md` §6](security.md#6-kiểm-tra-token))
2. `ICurrentUser` trong `Common/` ([`security.md` §8](security.md#8-đọc-người-dùng-hiện-tại))
3. `GET /api/auth/me` với `[Authorize]`
4. Test ME-01 đến ME-09
5. `[Authorize(Roles = "Admin")]` cho endpoint ghi của chi nhánh ([`security.md` §7](security.md#7-phân-quyền))
6. Commit `feat(auth): login, JWT session and login history`, đánh dấu PLAN.md

### 🟡 Còn treo từ trước

- ACT-09 trong `ActivateTests` dùng `PostAsJsonAsync` với `StringContent` (mục 4.5). Test xanh nhưng không phải vì lý do nó định kiểm tra.
- LOG-23 mới kiểm tra hai lần đăng nhập đều `200`. "Cả hai token đều dùng được" cần `/me`.

### Không làm ở Task 4

| Việc | Task |
|---|---|
| Khoá sau nhiều lần sai, giới hạn tốc độ | 21 |
| Admin khoá tài khoản làm token cũ mất hiệu lực | 19 |
| Xem lịch sử đăng nhập qua API | 19 |

---

## 9. 🧠 Tự kiểm tra

<details>
<summary>1. Vì sao không dùng <code>sp_account_login</code> để kiểm mật khẩu?</summary>

Proc so `password_hash = @password`. `PasswordHasher` dùng salt ngẫu nhiên, nên băm lại cùng một mật khẩu ra chuỗi khác. Phải đọc hash ra rồi gọi `VerifyHashedPassword` ở C#.
</details>

<details>
<summary>2. Đảo thứ tự "kiểm mật khẩu" và "kiểm trạng thái" thì lộ gì? Ca test nào bắt được?</summary>

Người chỉ biết username (không biết mật khẩu) sẽ nhận `403` với tài khoản `Pending`/`Locked`, tức biết được username có thật và đang bị khoá. LOG-10 bắt được: `Pending` + sai mật khẩu phải ra `401`.
</details>

<details>
<summary>3. Vì sao username không tồn tại thì không ghi lịch sử?</summary>

Cột `account_id` của `LoginHistory` là `NOT NULL`. Không có tài khoản thì không có gì để gắn.
</details>

<details>
<summary>4. LOG-16 thử 129 ký tự và xanh. Vì sao vẫn có bug?</summary>

129 vượt cả giới hạn đăng ký (128) lẫn đăng nhập (120 lúc đó), nên ca này không phân biệt được hai giới hạn. Khoảng 121 đến 128 mới lộ bug. Phải kiểm tra đúng giá trị biên: 128 qua, 129 bị chặn.
</details>

<details>
<summary>5. <code>Must declare the scalar variable "@accountId"</code> là assert fail hay exception? Tìm chỗ sai ở đâu?</summary>

Exception (`SqlException`). So tên biến trong câu SQL với tên trong `AddWithValue` của cùng hàm.
</details>

<details>
<summary>6. Vì sao <code>CreateAccountAsync</code> dùng tuple mà <code>GetLatestLoginHistoryAsync</code> dùng record?</summary>

`CreateAccountAsync` là `private`, chỉ dùng trong `LoginTests`. `GetLatestLoginHistoryAsync` là `public` trong class dùng chung, Task 19 sẽ dùng lại, nên cần một kiểu có tên.
</details>

<details>
<summary>7. Vì sao <code>new JsonWebToken(token)</code> trong test không chứng minh được token an toàn?</summary>

Nó chỉ giải mã payload, không kiểm chữ ký. Ai sửa payload cũng đọc ra được. Chứng minh token bị sửa thì bị từ chối là việc của ME-03 đến ME-07, sau khi bật middleware JWT.
</details>

<details>
<summary>8. Test đỏ <code>Expected: OK, Actual: BadRequest</code>: sửa test hay sửa code?</summary>

Hỏi người dùng thật có quyền mong đợi gì. Đăng ký được bằng mật khẩu đó thì phải đăng nhập được, nên `OK` đúng và code sai. Sửa test cho khớp với code là ghi bug lại thành "đúng".
</details>

---

## 10. ⌨️ Bảng lệnh nhanh

| Mục đích | Lệnh |
|---|---|
| Chạy test đăng nhập | `dotnet test --filter "FullyQualifiedName~LoginTests"` |
| Liệt kê test mà không chạy | `dotnet test --filter "FullyQualifiedName~LoginTests" --list-tests` |
| Chạy mọi test | `dotnet test` |
| Xem log server khi test | `dotnet test --filter LoginTests --logger "console;verbosity=detailed"` |
| Kiểm tra `Jwt:Secret` đã đặt chưa | `dotnet user-secrets list --project BankingSystem.Api` |

### Mẫu commit đã dùng

| Loại | Ví dụ |
|---|---|
| `feat` | `feat(auth): issue jwt on login` |
| `fix` | `fix(auth): allow login with passwords up to the registration limit` |
| `test` | `test(auth): cover rejected logins and failed login history` |
| `docs` | `docs(test): mark login validation cases as covered` |

🟡 Commit sửa bug trong API và commit thêm test nên **tách riêng**, để lịch sử git ghi rõ đâu là thay đổi hành vi của API.

---

🔗 **Liên quan:** [`security.md`](security.md) · [`AuthRegistration.md`](AuthRegistration.md) · [`../process/commit_convention.md`](../process/commit_convention.md) · [`../tests/auth/login.md`](../tests/auth/login.md) · [`../../PLAN.md`](../../PLAN.md) · [`../api/api_contract.md`](../api/api_contract.md)
