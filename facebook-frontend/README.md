# Facebook API Dashboard - Frontend

React + TypeScript + TailwindCSS dashboard để quản lý Facebook Page thông qua backend API.

## Cài đặt

```bash
cd facebook-frontend
npm install
npm run dev
```

## Chạy ứng dụng

```bash
npm run dev
```

Ứng dụng sẽ chạy tại `http://localhost:3000`

## Cấu hình API URL

Tạo file `.env` trong thư mục `facebook-frontend`:

```env
VITE_API_URL=http://localhost:5000/api
```

## Tính năng

### Đăng nhập
- Xác thực bằng JWT
- Tài khoản mặc định:
  - **Admin:** admin / admin123
  - **User:** user / user123

### Dashboard
- Sidebar có thể thu gọn
- Hiển thị thông tin người dùng

### Quản lý Posts
- Xem danh sách bài viết
- Tạo bài viết mới (Admin only)
- Xem chi tiết bài viết
- Refresh danh sách

### Quản lý Comments
- Xem bình luận của bài viết
- Ẩn bình luận (Admin only)
- Trả lời bình luận (Admin only)

## Cấu trúc Project

```
facebook-frontend/
├── src/
│   ├── components/
│   │   ├── Login.tsx          # Trang đăng nhập
│   │   ├── Dashboard.tsx      # Layout dashboard
│   │   ├── Posts.tsx          # Trang quản lý bài viết
│   │   └── CommentsModal.tsx  # Modal xem bình luận
│   ├── context/
│   │   └── AuthContext.tsx    # Context cho authentication
│   ├── services/
│   │   └── api.ts            # API service
│   ├── types/
│   │   └── index.ts          # TypeScript interfaces
│   ├── App.tsx               # Main app component
│   └── main.tsx              # Entry point
├── index.html
├── package.json
├── tsconfig.json
└── vite.config.ts
```

## Screenshots

### Login
- Giao diện đăng nhập với form username/password
- Hiển thị tài khoản demo

### Dashboard
- Sidebar navigation với user info
- Nội dung chính hiển thị posts

### Posts
- Grid view các bài viết
- Thông tin: likes, comments, shares
- Nút tạo post (Admin only)

### Comments
- Modal hiển thị bình luận
- Actions: ẩn bình luận, trả lời (Admin only)

## API Endpoints được sử dụng

| Method | Endpoint | Mô tả |
|--------|----------|-------|
| POST | /api/auth/login | Đăng nhập |
| GET | /api/auth/me | Lấy thông tin user |
| GET | /api/facebook/posts | Lấy danh sách posts |
| POST | /api/facebook/posts | Tạo post mới |
| GET | /api/facebook/posts/{id}/comments | Lấy comments |
| POST | /api/facebook/comments/{id}/hide | Ẩn comment |
| POST | /api/facebook/comments/{id}/reply | Trả lời comment |
