export type UserRole = 'Administrator' | 'Attendant';

export const ROLE_LABELS: Record<UserRole, string> = {
  Administrator: 'Administrador',
  Attendant: 'Atendente',
};

export interface SessionUser {
  id: string;
  email: string;
  name: string;
  role: UserRole;
  storeName: string;
}

export interface LoginNavigationState {
  passwordChanged?: boolean;
  passwordReset?: boolean;
  sessionExpired?: boolean;
}
