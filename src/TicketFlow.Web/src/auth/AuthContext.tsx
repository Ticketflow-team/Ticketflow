import { UserManager, type User } from 'oidc-client-ts';
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { oidcSettings, registrationSettings } from './oidcConfig';
import { extractRoles, getHomeRouteForRoles, type UserRole } from './roleRouting';

export { extractRoles, getHomeRouteForRoles, type UserRole };

interface AuthState {
  isAuthenticated: boolean;
  isLoading: boolean;
  userName: string;
  email: string;
  roles: UserRole[];
  accessToken: string | null;
  homeRoute: string;
  signIn: () => Promise<void>;
  signUp: () => Promise<void>;
  signInWithGoogle: () => Promise<void>;
  signOut: () => Promise<void>;
  hasRole: (role: UserRole) => boolean;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const userManager = useMemo(() => new UserManager(oidcSettings), []);
  const registrationManager = useMemo(() => new UserManager(registrationSettings), []);
  const [user, setUser] = useState<User | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let mounted = true;

    async function initAuth() {
      try {
        if (window.location.pathname === '/auth/callback') {
          const loggedIn = await userManager.signinRedirectCallback();
          if (mounted) setUser(loggedIn);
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

  const roles = extractRoles(user);

  const value: AuthState = {
    isAuthenticated: Boolean(user && !user.expired),
    isLoading,
    userName: (user?.profile?.preferred_username as string) ?? (user?.profile?.name as string) ?? '',
    email: (user?.profile?.email as string) ?? '',
    roles,
    accessToken: user?.access_token ?? null,
    homeRoute: getHomeRouteForRoles(roles),
    signIn: () => userManager.signinRedirect(),
    signUp: () => registrationManager.signinRedirect(),
    signInWithGoogle: () => userManager.signinRedirect({ extraQueryParams: { kc_idp_hint: 'google' } }),
    signOut: () => userManager.signoutRedirect(),
    hasRole: (role: UserRole) => roles.includes(role),
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
