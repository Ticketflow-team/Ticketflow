export type Role = 'customer' | 'organizer' | 'admin' | 'controller';

export type User = {
  name: string;
  email: string;
  roles?: Role[];
};

export type AuthMode = 'signin' | 'signup';
