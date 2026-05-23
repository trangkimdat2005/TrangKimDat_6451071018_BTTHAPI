export interface ApiResponse<T = any> {
  success: boolean;
  data?: T;
  message?: string;
  error?: {
    message: string;
    code: string;
    statusCode: number;
  };
}

export interface User {
  id: string;
  username: string;
  email: string;
  role: string;
  createdAt: string;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  username: string;
  role: string;
}

export interface FacebookPost {
  id: string;
  message: string | null;
  story: string | null;
  createdTime: string;
  updatedTime: string;
  shares: number;
  likes: number;
  comments: number;
  fullPicture: string | null;
  permalinkUrl: string | null;
  statusType: string;
}

export interface FacebookComment {
  id: string;
  message: string | null;
  createdTime: string;
  fromId: string;
  fromName: string;
  likeCount: number;
  parentId: string | null;
  canHide: boolean;
  isHidden: boolean;
}

export interface CreatePostRequest {
  message: string;
  link?: string;
}
