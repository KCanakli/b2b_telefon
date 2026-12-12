export type UserRole = 'Admin' | 'Dealer';

export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  role: UserRole;
  dealerId: string | null;
  companyName: string | null;
  preferredTheme: string;
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  user: AuthUser;
}

export interface ApiErrorPayload {
  code?: string;
  message?: string;
  traceId?: string;
}
