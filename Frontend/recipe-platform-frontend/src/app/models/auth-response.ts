export interface AuthResponse {
  token: string;
  expiresAt: string;
  userId: number;
  name: string;
  role: string;
}
