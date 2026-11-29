import type { PropsWithChildren } from "react";
import { Navigate } from "react-router-dom";

import { useAuth } from "../../features/auth/AuthContext";

interface RoleRouteProps extends PropsWithChildren {
  role: "Admin" | "Customer";
  redirectTo?: string;
}

export default function RoleRoute({
  role,
  redirectTo = "/",
  children,
}: RoleRouteProps) {
  const { user, isAuthenticated } = useAuth();

  if (!isAuthenticated) {
    return <Navigate to={`/login?returnTo=${encodeURIComponent(window.location.pathname)}`} replace />;
  }

  if (!user?.roles.includes(role)) {
    return <Navigate to={redirectTo} replace />;
  }

  return <>{children}</>;
}
