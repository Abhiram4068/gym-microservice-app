import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { isAuthenticated, getUserData, getUserRole, UserRole } from '../utils/tokenStorage';

const MemberRoute = () => {
  const location = useLocation();

  if (!isAuthenticated()) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  const role = getUserRole();

  if (role === UserRole.Member) {
    const user = getUserData();
    if (user?.mustChangePassword && location.pathname !== '/member/change-password') {
      return <Navigate to="/member/change-password" replace />;
    }
    return <Outlet />;
  }

  if (role === UserRole.SuperAdmin) return <Navigate to="/admin/dashboard" replace />;
  if (role === UserRole.GymOwner) return <Navigate to="/owner/dashboard" replace />;
  if (role === UserRole.Receptionist) return <Navigate to="/receptionist/dashboard" replace />;

  return <Navigate to="/login" replace />;
};

export default MemberRoute;
