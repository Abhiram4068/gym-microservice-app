import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { isAuthenticated, getUserData, getUserRole, UserRole } from '../utils/tokenStorage';

const ReceptionistRoute = () => {
  const location = useLocation();

  if (!isAuthenticated()) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  const role = getUserRole();

  if (role === UserRole.Receptionist) {
    const user = getUserData();
    if (user?.mustChangePassword && location.pathname !== '/receptionist/change-password') {
      return <Navigate to="/receptionist/change-password" replace />;
    }
    return <Outlet />;
  }

  // Redirect other roles to their authorized portals
  if (role === UserRole.SuperAdmin) return <Navigate to="/admin/dashboard" replace />;
  if (role === UserRole.GymOwner) return <Navigate to="/owner/dashboard" replace />;

  return <Navigate to="/login" replace />;
};

export default ReceptionistRoute;
