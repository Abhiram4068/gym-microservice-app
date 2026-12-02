import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { isAuthenticated, getUserData, getUserRole, UserRole } from '../utils/tokenStorage';

const GymOwnerRoute = () => {
  const location = useLocation();

  if (!isAuthenticated()) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  const role = getUserRole();

  if (role === UserRole.GymOwner) {
    const user = getUserData();
    if (user?.mustChangePassword && location.pathname !== '/owner/change-password') {
      return <Navigate to="/owner/change-password" replace />;
    }
    return <Outlet />;
  }

  // Redirect other roles to their portal
  if (role === UserRole.SuperAdmin) return <Navigate to="/admin/dashboard" replace />;
  if (role === UserRole.Receptionist) return <Navigate to="/receptionist/dashboard" replace />;

  return <Navigate to="/login" replace />;
};

export default GymOwnerRoute;
