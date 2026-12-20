import { UserManager, type User } from 'oidc-client-ts';
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { oidcSettings } from './oidcConfig';

export type UserRole = 'client' | 'organizer' | 'admin' | 'controller';

interface AuthState {
  isAuthenticated: boolean;
  isLoading: boolean;
  userName: string;
  email: string;
  roles: UserRole[];
  accessToken: string | null;
  signIn: () => Promise<void>;
  signOut: () => Promise<void>;
  hasRole: (role: UserRole) => boolean;
}

const AuthContext = createContext<AuthState | null>(null);

function extractRoles(user: User | null): UserRole[] {
  if (!user?.profile) return [];
  const profile = user.profile as Record<string, unknown>;
  const realmAccess = profile['realm_access'] as { roles?: string[] } | undefined;
  const rawRoles = realmAccess?.roles ?? [];
  const valid: UserRole[] = ['client', 'organizer', 'admin', 'controller'];
  return rawRoles.filter((r): r is UserRole => valid.includes(r as UserRole));
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const userManager = useMemo(() => new UserManager(oidcSettings), []);
  const [user, setUser] = useState<User | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let mounted = true;

    async function initAuth() {
      try {
        if (window.location.pathname === '/auth/callback') {
          const loggedIn = await userManager.signinRedirectCallback();
          if (mounted) setUser(loggedIn);
          window.history.replaceState({}, document.title, '/dashboard');
        } else {
          const existing = await userManager.getUser();
          if (mounted && existing && !existing.expired) {
            setUser(existing);
          }
        }
      } catch {
        // Keycloak offline in standalone preview — keep anonymous state
      } finally {
        if (mounted) setIsLoading(false);
      }
    }

    void initAuth();

    const onLoaded = (u: User) => setUser(u);
    const onUnloaded = () => setUser(null);
    userManager.events.addUserLoaded(onLoaded);
    userManager.events.addUserUnloaded(onUnloaded);

    return () => {
      mounted = false;
      userManager.events.removeUserLoaded(onLoaded);
      userManager.events.removeUserUnloaded(onUnloaded);
    };
  }, [userManager]);

  const value: AuthState = {
    isAuthenticated: Boolean(user && !user.expired),
    isLoading,
    userName: (user?.profile?.preferred_username as string) ?? (user?.profile?.name as string) ?? 'Guest',
    email: (user?.profile?.email as string) ?? '',
    roles: extractRoles(user),
    accessToken: user?.access_token ?? null,
    signIn: () => userManager.signinRedirect(),
    signOut: () => userManager.signoutRedirect(),
    hasRole: (role: UserRole) => extractRoles(user).includes(role),
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
