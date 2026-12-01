import { Link, Outlet, useLocation } from 'react-router-dom';
import { authApi } from '../../api/auth';
import { getUserData } from '../../utils/tokenStorage';

const MemberLayout = () => {
  const location = useLocation();
  const user = getUserData();
  const mustChangePassword = Boolean(user?.mustChangePassword);

  return (
    <div className="min-h-screen bg-[#f8fafc] text-slate-900 flex flex-col">
      <header className="bg-white border-b border-slate-200 px-6 py-4 flex items-center justify-between">
        <div className="flex items-center gap-6">
          <div>
            <h1 className="text-lg font-bold text-slate-900">
              {user?.gymName || 'GymFlow Member Portal'}
            </h1>
            <p className="text-xs text-slate-500">
              {user ? `${user.firstName} ${user.lastName}` : 'Member'}
            </p>
          </div>
          {!mustChangePassword && (
            <nav className="flex items-center gap-4 text-sm font-medium">
              <Link
                to="/member/dashboard"
                className={
                  location.pathname === '/member/dashboard'
                    ? 'text-blue-600'
                    : 'text-slate-600 hover:text-slate-900'
                }
              >
                Dashboard
              </Link>
              <Link
                to="/member/change-password"
                className={
                  location.pathname === '/member/change-password'
                    ? 'text-blue-600'
                    : 'text-slate-600 hover:text-slate-900'
                }
              >
                Change Password
              </Link>
            </nav>
          )}
        </div>

        <button
          type="button"
          onClick={() => authApi.logout()}
          className="px-3.5 py-2 text-xs font-semibold text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-lg transition-colors"
        >
          Sign out
        </button>
      </header>

      <main className="flex-1 max-w-4xl w-full mx-auto p-6">
        <Outlet />
      </main>
    </div>
  );
};

export default MemberLayout;
