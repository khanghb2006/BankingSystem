# Security — Sổ tay JWT trong ASP.NET Core

> **Mục đích:** tra cứu cách dùng JWT từ cơ bản đến nâng cao, kèm code mẫu.
> **Lộ trình:** [`PLAN.md`](../../PLAN.md) Task 4 (đăng nhập, phiên), Task 19 (khoá tài khoản), Task 21 (bảo mật nâng cao).
> **Code đã có:** [`AccountService.cs`](../../BankingSystem.Api/Features/Auth/Account/AccountService.cs) (phát token) · [`AccountController.cs`](../../BankingSystem.Api/Features/Auth/Account/AccountController.cs)

Phần nào ghi _(chưa dùng trong dự án)_ là để biết, không cần cài đặt.

## Mục lục

- [1. Bức tranh lớn](#1-bức-tranh-lớn)
- [2. Cấu trúc một token](#2-cấu-trúc-một-token)
- [3. Chữ ký: HS256 và RS256](#3-chữ-ký-hs256-và-rs256)
- [4. Cài đặt và cấu hình](#4-cài-đặt-và-cấu-hình)
- [5. Phát token](#5-phát-token)
- [6. Kiểm tra token](#6-kiểm-tra-token)
- [7. Phân quyền](#7-phân-quyền)
- [8. Đọc người dùng hiện tại](#8-đọc-người-dùng-hiện-tại)
- [9. Trả 401 / 403 đúng envelope](#9-trả-401--403-đúng-envelope)
- [10. Gửi token từ client](#10-gửi-token-từ-client)
- [11. Thu hồi và làm mới token](#11-thu-hồi-và-làm-mới-token)
- [12. Test](#12-test)
- [13. Lỗi hay gặp](#13-lỗi-hay-gặp)
- [14. Checklist bảo mật](#14-checklist-bảo-mật)
- [15. Tự kiểm tra](#15-tự-kiểm-tra)

---

## 1. Bức tranh lớn

HTTP không nhớ ai vừa gọi. JWT (JSON Web Token) giải quyết bằng cách đưa cho client một "thẻ ra vào" có chữ ký.

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as SQL Server
    C->>A: POST /api/auth/login (username, password)
    A->>D: sp_account_get_credentials
    D-->>A: password_hash, role, status
    Note over A: kiểm mật khẩu bằng PasswordHasher<br/>ký token bằng khoá bí mật
    A-->>C: token
    C->>A: GET /api/auth/me (Authorization: Bearer token)
    Note over A: kiểm chữ ký, hạn, issuer, audience<br/>không cần tra session
    A-->>C: 200
```

| Khái niệm                      | Câu hỏi nó trả lời                    | Thất bại |
| ------------------------------ | ------------------------------------- | -------- |
| **Authentication** (xác thực)  | Bạn là ai?                            | `401`    |
| **Authorization** (phân quyền) | Bạn được làm việc này không?          | `403`    |
| **Ownership** (quyền sở hữu)   | Tài nguyên này có phải của bạn không? | `403`    |

JWT chỉ lo hai dòng đầu. Quyền sở hữu phải tự kiểm trong service (Task 9 trở đi).

### Session và JWT

|                              | Session               | JWT                |
| ---------------------------- | --------------------- | ------------------ |
| Server lưu trạng thái        | Có                    | Không              |
| Chạy nhiều bản API (Task 23) | Cần kho session chung | Chỉ cần chung khoá |
| Đăng xuất tức thì            | Dễ                    | Khó (mục 11)       |

---

## 2. Cấu trúc một token

```text
eyJhbGciOiJIUzI1NiJ9 . eyJzdWIiOiIxIiwicm9sZSI6IkFkbWluIn0 . 4f3k9...
└──── Header ───────┘   └──────────── Payload ───────────┘   └ Signature ┘
```

Header và payload chỉ là **Base64Url**, không phải mã hoá. Ai cầm token cũng đọc được.

```json
// Header
{ "alg": "HS256", "typ": "JWT" }

// Payload
{
  "sub": "1",
  "username": "admin",
  "role": "Admin",
  "iss": "BankingSystem",
  "aud": "BankingSystem",
  "nbf": 1764806400,
  "iat": 1764806400,
  "exp": 1764810000
}
```

| Claim              | Tên đầy đủ   | Nghĩa                                    |
| ------------------ | ------------ | ---------------------------------------- |
| `sub`              | subject      | Id tài khoản                             |
| `iss`              | issuer       | Ai phát token                            |
| `aud`              | audience     | Token dành cho ai                        |
| `exp`              | expiration   | Hết hạn (giây Unix, UTC)                 |
| `nbf`              | not before   | Chưa dùng được trước thời điểm này       |
| `iat`              | issued at    | Lúc phát                                 |
| `jti`              | JWT id       | Id riêng của token, dùng khi cần thu hồi |
| `username`, `role` | claim tự đặt | Dữ liệu của dự án                        |

> **Không bao giờ** bỏ mật khẩu, hash, OTP, số thẻ, CCCD vào payload.

---

## 3. Chữ ký: HS256 và RS256

```text
Signature = HMACSHA256( base64Url(header) + "." + base64Url(payload), secret )
```

Sửa một ký tự trong payload thì chữ ký không còn khớp, server từ chối.

|             | HS256 (đối xứng)             | RS256 (bất đối xứng)            |
| ----------- | ---------------------------- | ------------------------------- |
| Khoá        | Một khoá bí mật, ký và kiểm  | Private key ký, public key kiểm |
| Dùng khi    | Một hệ thống tự phát tự kiểm | Nhiều service chỉ cần kiểm      |
| Trong dự án | ✅                           | _(chưa dùng)_                   |

```csharp
// HS256: the secret must be at least 32 bytes
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
var credentials = new SigningCredentials(key , SecurityAlgorithms.HmacSha256);

// RS256 (not used in this project)
var rsa = RSA.Create();
rsa.ImportFromPem(privateKeyPem);
var rsaCredentials = new SigningCredentials(new RsaSecurityKey(rsa) , SecurityAlgorithms.RsaSha256);
```

---

## 4. Cài đặt và cấu hình

```powershell
dotnet add BankingSystem.Api package Microsoft.AspNetCore.Authentication.JwtBearer
```

`appsettings.json` chỉ chứa phần **không bí mật**:

```json
"Jwt": {
  "Issuer": "BankingSystem",
  "Audience": "BankingSystem"
}
```

Khoá bí mật nằm ngoài repo:

| Môi trường               | Nơi đặt                                                                  |
| ------------------------ | ------------------------------------------------------------------------ |
| Máy dev                  | `dotnet user-secrets set "Jwt:Secret" "..." --project BankingSystem.Api` |
| Docker / CI / production | biến môi trường `Jwt__Secret` (hai dấu gạch dưới = dấu `:`)              |

User-secrets chỉ được nạp khi môi trường là `Development`.

---

## 5. Phát token

```csharp
// Signs the identity so later requests can be trusted without a server side session
private string IssueToken(AccountCredentials account)
{
    var secret = m_configuration["Jwt:Secret"]
        ?? throw new InvalidOperationException("Missing configuration `Jwt:Secret`");
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

    var descriptor = new SecurityTokenDescriptor
    {
        Issuer = m_configuration["Jwt:Issuer"],
        Audience = m_configuration["Jwt:Audience"],
        Subject = new ClaimsIdentity(new[]
        {
            new Claim("sub" , account.AccountId.ToString()),
            new Claim("username" , account.Username),
            new Claim("role" , account.Role)
        }),
        Expires = DateTime.UtcNow.AddMinutes(60),
        SigningCredentials = new SigningCredentials(key , SecurityAlgorithms.HmacSha256)
    };

    return new JsonWebTokenHandler().CreateToken(descriptor);
}
```

| Thư viện                  | Ghi chú                                  |
| ------------------------- | ---------------------------------------- |
| `JsonWebTokenHandler`     | Bản mới, dự án đang dùng                 |
| `JwtSecurityTokenHandler` | Bản cũ, hay gặp trong tài liệu trên mạng |

---

## 6. Kiểm tra token

Phần này thuộc **bước 4 của Task 4**.

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names exactly as issued ("sub", "role") instead of the legacy long URIs
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Secret"]!)),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ValidateLifetime = true,
            // The default tolerance is 5 minutes, which keeps expired tokens alive
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "username",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();
```

Thứ tự middleware là bắt buộc:

```csharp
app.UseAuthentication();   // reads the token and builds HttpContext.User
app.UseAuthorization();    // decides whether that user may continue
app.MapControllers();
```

```mermaid
flowchart LR
    R([Request]) --> AU{Token hợp lệ?}
    AU -- không, endpoint cần đăng nhập --> E1[401]
    AU -- có --> AZ{Đủ quyền?}
    AZ -- không --> E2[403]
    AZ -- có --> C[Controller]
```

---

## 7. Phân quyền

### 7.1 Theo attribute

```csharp
[Authorize]                              // any signed-in user
[Authorize(Roles = "Admin")]             // one role
[Authorize(Roles = "Admin,Employee")]    // either role
[AllowAnonymous]                         // opens one action inside a protected controller
```

```csharp
[ApiController]
[Route("api/branches")]
public class BranchController : ControllerBase
{
    [HttpGet]                            // public
    public Task<IActionResult> Search() { ... }

    [HttpPost]
    [Authorize(Roles = "Admin")]         // write operations are restricted
    public Task<IActionResult> Create() { ... }
}
```

Hai attribute `[Authorize]` chồng nhau là phép **VÀ**; danh sách trong một `Roles` là phép **HOẶC**.

### 7.2 Theo policy

Dùng khi điều kiện phức tạp hơn tên vai trò _(chưa dùng trong dự án)_.

```csharp
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StaffOnly" , policy => policy.RequireRole("Admin" , "Employee"));
});

[Authorize(Policy = "StaffOnly")]
```

### 7.3 Mặc định đóng toàn bộ _(chưa dùng)_

```csharp
// Every endpoint requires sign-in unless it says [AllowAnonymous]
options.FallbackPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build();
```

### 7.4 Quyền sở hữu

```csharp
// A valid token is not enough: the resource must belong to the caller
if (account.OwnerAccountId != m_currentUser.AccountId)
{
    throw new ApiException(StatusCodes.Status403Forbidden , "auth" , "Access denied.");
}
```

---

## 8. Đọc người dùng hiện tại

Trong controller dùng trực tiếp `User`:

```csharp
var accountId = long.Parse(User.FindFirstValue("sub")!);
var username = User.Identity!.Name;          // reads NameClaimType
var isAdmin = User.IsInRole("Admin");        // reads RoleClaimType
```

Service không nên biết về HTTP, nên dự án dùng `ICurrentUser` trong `Common/`:

```csharp
public interface ICurrentUser
{
    long AccountId { get; }
    string Role { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor m_accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        this.m_accessor = accessor;
    }

    public long AccountId
    {
        get { return long.Parse(Read("sub")); }
    }

    public string Role
    {
        get { return Read("role"); }
    }

    private string Read(string claimType)
    {
        return m_accessor.HttpContext?.User.FindFirst(claimType)?.Value
            ?? throw new InvalidOperationException($"Missing claim `{claimType}`");
    }
}
```

```csharp
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser , CurrentUser>();
```

> **Luôn lấy id từ token**, không lấy từ body hay query string do client gửi.

---

## 9. Trả 401 / 403 đúng envelope

Mặc định ASP.NET Core trả `401`/`403` với body rỗng. Muốn đúng envelope của dự án:

```csharp
options.Events = new JwtBearerEvents
{
    OnChallenge = async context =>
    {
        // Suppresses the default empty response
        context.HandleResponse();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(
            "Authentication required." ,
            new ApiError(StatusCodes.Status401Unauthorized , "auth")));
    },
    OnForbidden = async context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(
            "Access denied." ,
            new ApiError(StatusCodes.Status403Forbidden , "auth")));
    }
};
```

---

## 10. Gửi token từ client

```http
GET /api/auth/me
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
```

File `.http`:

```http
@token = dán-token-vào-đây

GET https://localhost:7000/api/auth/me
Authorization: Bearer {{token}}
```

C# (dùng trong test):

```csharp
m_client.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer" , token);
```

JavaScript:

```js
fetch("/api/auth/me", { headers: { Authorization: `Bearer ${token}` } });
```

| Nơi lưu trên trình duyệt                  | Rủi ro                                  |
| ----------------------------------------- | --------------------------------------- |
| Biến trong bộ nhớ                         | An toàn nhất, mất khi tải lại trang     |
| `localStorage`                            | Bị đọc nếu trang dính XSS               |
| Cookie `HttpOnly` + `Secure` + `SameSite` | JavaScript không đọc được, phải lo CSRF |

---

## 11. Thu hồi và làm mới token

Server không lưu token, nên token đã phát vẫn đúng cho tới `exp`.

| Cách                                  | Mô tả                                    | Trong dự án                         |
| ------------------------------------- | ---------------------------------------- | ----------------------------------- |
| TTL ngắn                              | Token sống 60 phút                       | ✅                                  |
| Kiểm trạng thái tài khoản mỗi request | Tài khoản bị khoá thì `401` ngay         | Task 19                             |
| Danh sách `jti` bị thu hồi            | Đăng xuất từng token                     | _(chưa dùng)_                       |
| Refresh token                         | Access token ngắn + refresh token lưu DB | _(chưa dùng, system_design ADR-05)_ |

Mẫu kiểm trạng thái (ý tưởng cho Task 19):

```csharp
options.Events = new JwtBearerEvents
{
    OnTokenValidated = async context =>
    {
        // IAccountStatusReader is a placeholder name for whatever Task 19 introduces
        var reader = context.HttpContext.RequestServices.GetRequiredService<IAccountStatusReader>();
        var accountId = long.Parse(context.Principal!.FindFirstValue("sub")!);

        if (!await reader.IsActiveAsync(accountId))
        {
            context.Fail("Account is not active.");
        }
    }
};
```

Luồng refresh token để tham khảo:

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    C->>A: login
    A-->>C: access token (ngắn) + refresh token (dài)
    C->>A: gọi API với access token đã hết hạn
    A-->>C: 401
    C->>A: POST /refresh (refresh token)
    Note over A: kiểm trong DB, thu hồi token cũ
    A-->>C: cặp token mới
```

---

## 12. Test

Đọc claim mà không cần giải mã tay:

```csharp
var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

Assert.Equal("Customer" , jwt.GetClaim("role").Value);
Assert.True(jwt.ValidTo > DateTime.UtcNow.AddMinutes(59));
```

`ReadJsonWebToken` **chỉ đọc**, không kiểm chữ ký.

Tạo token đã hết hạn (cùng khoá, thời gian lùi về quá khứ):

```csharp
var descriptor = new SecurityTokenDescriptor
{
    // issuer, audience, subject and signing credentials as in IssueToken
    NotBefore = DateTime.UtcNow.AddMinutes(-10),
    IssuedAt = DateTime.UtcNow.AddMinutes(-10),
    Expires = DateTime.UtcNow.AddMinutes(-5)
};
```

Ca test chi tiết: [`docs/tests/auth/login.md`](../tests/auth/login.md).

---

## 13. Lỗi hay gặp

| Triệu chứng                                  | Nguyên nhân                                                                                                        |
| -------------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| Có token vẫn `401`                           | `UseAuthentication()` đặt sau `UseAuthorization()`, hoặc issuer / audience / secret lúc phát và lúc kiểm khác nhau |
| `[Authorize(Roles = "Admin")]` luôn `403`    | Thiếu `RoleClaimType = "role"` hoặc `MapInboundClaims = false`                                                     |
| `User.FindFirstValue("sub")` trả `null`      | Chưa đặt `MapInboundClaims = false`                                                                                |
| Token hết hạn vẫn dùng được                  | `ClockSkew` mặc định 5 phút                                                                                        |
| Lỗi "key size must be greater than 256 bits" | Secret ngắn hơn 32 byte                                                                                            |
| `Missing configuration Jwt:Secret`           | Chưa đặt user-secrets, hoặc môi trường không phải `Development`                                                    |
| Biết vì sao bị `401`                         | Đọc header `WWW-Authenticate` của response, hoặc bật log `Microsoft.AspNetCore.Authentication` mức `Debug`         |

---

## 14. Checklist bảo mật

- [ ] Secret ≥ 32 byte, ngẫu nhiên, không nằm trong git.
- [ ] Kiểm đủ chữ ký, issuer, audience, hạn dùng.
- [ ] Chỉ chấp nhận thuật toán mong đợi (`ValidAlgorithms`), không nhận `alg: none`.
- [ ] Payload không có dữ liệu nhạy cảm.
- [ ] Chỉ gửi token qua HTTPS, không đặt trong URL.
- [ ] Không ghi token hay header `Authorization` vào log.
- [ ] Sai username và sai mật khẩu trả cùng một thông báo.
- [ ] Mọi endpoint có id tài nguyên đều kiểm quyền sở hữu.
- [ ] Giới hạn số lần đăng nhập sai (Task 21).

---

## 15. Tự kiểm tra

1. Vì sao không được bỏ mật khẩu vào payload dù token đã có chữ ký?
2. `401` khác `403` ở đâu?
3. Đổi `role` trong payload thành `Admin` thì chuyện gì xảy ra?
4. Vì sao khoá tài khoản chưa làm token cũ hết hiệu lực?
5. `UseAuthorization()` đặt trước `UseAuthentication()` thì sao?
