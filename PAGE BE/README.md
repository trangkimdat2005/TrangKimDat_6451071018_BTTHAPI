# Facebook API Integration Backend

Backend proxy trung gian để tích hợp với Facebook Graph API, xây dựng bằng ASP.NET Core 8.0.

## Muc luc

1. [Giới thiệu](#giới-thiệu)
2. [Cai dat](#cài-đặt)
3. [Cấu hình Facebook App](#cấu-hình-facebook-app)
4. [Chạy ứng dụng](#chạy-ứng-dụng)
5. [API Endpoints](#api-endpoints)
6. [Xác thực (Authentication)](#xác-thực-authentication)
7. [Phân quyền (Authorization)](#phân-quyền-authorization)
8. [Cấu trúc Project](#cấu-trúc-project)

---

## Giới thiệu

### Mục tiêu
- Tích hợp với Facebook Graph API
- Backend đóng vai trò proxy (frontend không gọi trực tiếp đến Facebook)
- JWT Authentication và phân quyền Admin/User
- Chuẩn hóa response API và xử lý lỗi
- Logging đầy đủ với Serilog
- Retry policy cho Facebook API

### Các tính năng
- Lấy danh sách bài viết từ Facebook Page
- Tạo bài viết mới trên Page
- Xem bình luận của bài viết
- Ẩn bình luận (Admin only)
- Trả lời bình luận (Admin only)

---

## Cài đặt

### Yêu cầu
- .NET 8.0 SDK
- Visual Studio 2022 hoặc VS Code
- Tài khoản Facebook Developer

### Các bước cài đặt

```bash
# 1. Clone hoặc mở project
cd "d:\code\ky_II_nam_3\LapTrinhAPI\PAGE BE"

# 2. Restore packages
dotnet restore

# 3. Build project
dotnet build
```

---

## Cấu hình Facebook App

### Bước 1: Tạo Facebook Page

1. Đăng nhập Facebook
2. Click **Tạo** → **Page**
3. Chọn loại page phù hợp
4. Đặt tên (ví dụ: "Cửa Hàng Demo")
5. Hoàn tất thông tin cơ bản

### Bước 2: Tạo Facebook App

1. Truy cập [developers.facebook.com](https://developers.facebook.com)
2. Đăng nhập → Click **My Apps** → **Create App**
3. Chọn loại **Business**
4. Điền thông tin:
   - App Name: `FacebookApiBackend`
   - App Contact Email: email của bạn
5. Click **Create App**

### Bước 3: Cấu hình sản phẩm

1. Trong App Dashboard, tìm **Facebook Login** → Click **Set Up**
2. Chọn **Web** làm nền tảng
3. Nhập URL website (ví dụ: `http://localhost:5000`)
4. Hoàn tất cấu hình Quickstart

### Bước 4: Lấy Page Access Token

1. Truy cập [Graph API Explorer](https://developers.facebook.com/tools/explorer/)
2. Chọn App vừa tạo từ dropdown
3. Click **Generate Access Token**
4. Cấp các quyền:
   - `pages_manage_posts`
   - `pages_read_engagement`
   - `pages_manage_comments`
5. Click **Get Token** → Chọn Page của bạn
6. Copy **Page Access Token**

### Bước 5: Cấu hình file .env

Mở file `.env` và điền thông tin:

```env
PORT=5000
ASPNETCORE_ENVIRONMENT=Development

# Facebook API Configuration
FACEBOOK_APP_ID=your_facebook_app_id
FACEBOOK_APP_SECRET=your_facebook_app_secret
FACEBOOK_PAGE_ACCESS_TOKEN=your_page_access_token
FACEBOOK_PAGE_ID=your_facebook_page_id

# JWT Configuration
JWT_SECRET=your_super_secret_jwt_key_minimum_32_characters_long
JWT_ISSUER=FacebookApiBackend
JWT_AUDIENCE=FacebookApiClients
JWT_EXPIRATION_HOURS=24
```

### Lấy Page ID
1. Truy cập Page của bạn
2. Click **About** (Giới thiệu)
3. Scroll xuống cuối, tìm **Page ID**

---

## Chạy ứng dụng

```bash
# Chạy ở chế độ Development
dotnet run

# Hoặc sử dụng HTTPS
dotnet run --urls "https://localhost:5001;http://localhost:5000"
```

Ứng dụng sẽ chạy tại `http://localhost:5000`

Swagger UI có sẵn tại: `http://localhost:5000/swagger`

---

## API Endpoints

### Authentication

| Method | Endpoint | Mô tả | Quyền |
|--------|----------|-------|-------|
| POST | `/api/auth/login` | Đăng nhập | Public |
| POST | `/api/auth/register` | Đăng ký | Public |
| GET | `/api/auth/me` | Thông tin user hiện tại | Authenticated |

### Facebook API

| Method | Endpoint | Mô tả | Quyền |
|--------|----------|-------|-------|
| GET | `/api/facebook/posts` | Lấy danh sách bài viết | Authenticated |
| GET | `/api/facebook/posts/{postId}` | Lấy chi tiết bài viết | Authenticated |
| POST | `/api/facebook/posts` | Tạo bài viết mới | Admin |
| GET | `/api/facebook/posts/{postId}/comments` | Lấy bình luận | Authenticated |
| POST | `/api/facebook/comments/{commentId}/hide` | Ẩn bình luận | Admin |
| POST | `/api/facebook/comments/{commentId}/reply` | Trả lời bình luận | Admin |

### Health Check

| Method | Endpoint | Mô tả |
|--------|----------|-------|
| GET | `/health` | Kiểm tra trạng thái server |

---

## Xác thực (Authentication)

### Đăng nhập

```http
POST /api/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "admin123"
}
```

**Response thành công:**
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAt": "2024-01-01T12:00:00Z",
    "username": "admin",
    "role": "Admin"
  },
  "message": "Login successful"
}
```

### Sử dụng Token

Gửi token trong header của request:
```
Authorization: Bearer <your_jwt_token>
```

### Tài khoản mặc định

| Username | Password | Role |
|----------|----------|------|
| admin | admin123 | Admin |
| user | user123 | User |

---

## Phân quyền (Authorization)

### User (Người dùng thường)
- Xem danh sách bài viết
- Xem chi tiết bài viết
- Xem bình luận
- Xem thông tin cá nhân

### Admin (Quản trị viên)
- Tất cả quyền của User
- Tạo bài viết mới
- Ẩn bình luận
- Trả lời bình luận

---

## Response Format

### Thành công
```json
{
  "success": true,
  "data": { ... },
  "message": "Operation successful"
}
```

### Lỗi
```json
{
  "success": false,
  "error": {
    "message": "Error description",
    "code": "ERROR_CODE",
    "statusCode": 400
  }
}
```

### Mã lỗi

| HTTP Status | Code | Mô tả |
|-------------|------|-------|
| 400 | VALIDATION_ERROR | Dữ liệu đầu vào không hợp lệ |
| 401 | AUTH_FAILED | Đăng nhập thất bại |
| 401 | AUTH_ERROR | Token không hợp lệ |
| 403 | FORBIDDEN | Không có quyền truy cập |
| 404 | NOT_FOUND | Không tìm thấy tài nguyên |
| 409 | USER_EXISTS | User đã tồn tại |
| 503 | FACEBOOK_API_ERROR | Lỗi từ Facebook API |
| 500 | INTERNAL_ERROR | Lỗi server |

---

## Logging

Logs được lưu tại:
- Console (output)
- File: `logs/app-{date}.log`

### Thông tin được log
- Request/Response đến Facebook API
- Thời gian xử lý request
- Retry attempts khi Facebook API lỗi
- Authentication events
- Error details

---

## Retry Policy

Khi Facebook API trả về lỗi 5xx:
- Retry tự động 3 lần
- Exponential backoff: 2s, 4s, 8s
- Log warning khi retry

---

## Cấu trúc Project

```
PAGE BE/
├── .env                          # Environment variables
├── .gitignore
├── FacebookApiBackend.csproj     # Project file
├── Program.cs                    # Entry point
├── appsettings.json             # Configuration
├── Configuration/
│   └── AppConfig.cs             # Config classes
├── Controllers/
│   ├── AuthController.cs        # Authentication endpoints
│   └── FacebookController.cs    # Facebook API endpoints
├── Middleware/
│   ├── ErrorHandlingMiddleware.cs
│   └── JwtAuthenticationMiddleware.cs
├── Models/
│   ├── ApiResponse.cs           # Standard response format
│   ├── FacebookModels.cs        # Facebook data models
│   └── UserModels.cs            # User/Auth models
├── Services/
│   ├── AuthService.cs           # JWT generation
│   ├── FacebookService.cs       # Facebook API proxy
│   └── UserService.cs           # User management
└── Logs/
    └── app-*.log                # Application logs
```

---

## Ví dụ sử dụng API

### 1. Lấy danh sách bài viết

```bash
curl -X GET "http://localhost:5000/api/facebook/posts?limit=10" \
  -H "Authorization: Bearer <your_token>"
```

### 2. Tạo bài viết mới (Admin only)

```bash
curl -X POST "http://localhost:5000/api/facebook/posts" \
  -H "Authorization: Bearer <your_token>" \
  -H "Content-Type: application/json" \
  -d '{"message": "Chào mừng đến với cửa hàng của chúng tôi!", "link": null}'
```

### 3. Lấy bình luận của bài viết

```bash
curl -X GET "http://localhost:5000/api/facebook/posts/{postId}/comments" \
  -H "Authorization: Bearer <your_token>"
```

### 4. Ẩn bình luận (Admin only)

```bash
curl -X POST "http://localhost:5000/api/facebook/comments/{commentId}/hide" \
  -H "Authorization: Bearer <your_admin_token>"
```

---

## Xử lý lỗi thường gặp

### Lỗi "Facebook API Error" (503)
- Kiểm tra Page Access Token còn hạn
- Kiểm tra kết nối internet
- Facebook có thể đang bảo trì

### Lỗi "Token expired" (401)
- Đăng nhập lại để lấy token mới
- Kiểm tra thời hạn token

### Lỗi "Access token expired"
- Truy cập Graph API Explorer
- Generate lại Page Access Token
- Cập nhật vào file .env

---

## Phát triển thêm

### Thêm tính năng
1. Gửi message tự động khi có bình luận mới
2. Auto-reply với chatbot
3. Dashboard thống kê
4. Scheduling bài viết

### Tích hợp Database
1. Cài đặt Entity Framework Core
2. Thêm connection string vào appsettings.json
3. Tạo DbContext
4. Thay đổi InMemoryUserService thành database-backed service

---

## Liên hệ & Hỗ trợ

Nếu có câu hỏi về bài thực hành, vui lòng tham khảo:
- [Facebook Graph API Documentation](https://developers.facebook.com/docs/graph-api)
- [ASP.NET Core Documentation](https://docs.microsoft.com/aspnet/core)
- [JWT Bearer Authentication](https://docs.microsoft.com/aspnet/core/security/authentication/jwt-authn)
