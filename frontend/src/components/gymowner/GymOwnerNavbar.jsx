import { getUserData } from '../../utils/tokenStorage';
import { authApi } from '../../api/auth';
import NotificationBell from '../common/NotificationBell';

const GymOwnerNavbar = ({ onToggleMobileSidebar }) => {
  const user = getUserData();

  const handleLogout = async () => {
    await authApi.logout();
  };

  const initials = `${user?.firstName?.[0] || 'G'}${user?.lastName?.[0] || 'O'}`.toUpperCase();

  return (
    <header className="fixed top-0 left-0 right-0 h-[60px] bg-white border-b border-zinc-200 z-50 px-4 sm:px-6 flex items-center justify-between">
      {/* Left: Mobile Toggle & Brand / Gym Info */}
      <div className="flex items-center gap-3 min-w-0">
        {/* Mobile Hamburger */}
        <button
          type="button"
          onClick={onToggleMobileSidebar}
          className="lg:hidden inline-flex h-9 w-9 items-center justify-center rounded-md text-zinc-600 hover:text-zinc-900 hover:bg-stone-100 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-zinc-900"
          aria-label="Toggle navigation menu"
        >
          <svg className="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M4 6h16M4 12h16M4 18h16" />
          </svg>
        </button>

        {/* Brand Icon & Gym Name */}
        <div className="flex items-center gap-2.5 min-w-0">
          <div className="w-8 h-8 rounded-lg bg-zinc-900 flex items-center justify-center text-white shrink-0">
            <svg
              className="w-4 h-4"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2.2"
              strokeLinecap="round"
              strokeLinejoin="round"
              aria-hidden="true"
            >
              <path d="M6.5 6.5h11M6.5 17.5h11M4 10v4M20 10v4M7.5 6.5v11M16.5 6.5v11" />
            </svg>
          </div>
          <div className="min-w-0">
            <div className="flex items-center gap-2">
              <span className="font-semibold text-sm sm:text-[15px] tracking-tight text-zinc-900 leading-none truncate">
                {user?.gymName || 'Gym Management'}
              </span>
            </div>
            <span className="block text-[11px] font-medium text-zinc-500 mt-0.5">
              Owner Portal
            </span>
          </div>
        </div>
      </div>

      {/* Right: Owner Profile & Logout */}
      <div className="flex items-center gap-2.5 sm:gap-3 shrink-0">
        <NotificationBell variant="light" />

        {/* Owner Profile Badge */}
        <div className="flex items-center gap-2.5 pl-2.5 sm:pl-3 border-l border-zinc-200">
          <div className="w-8 h-8 rounded-full bg-zinc-900 text-white flex items-center justify-center text-xs font-semibold">
            {initials}
          </div>
          <div className="hidden md:block text-left">
            <div className="text-[13px] font-medium text-zinc-900 leading-tight">
              {user?.firstName} {user?.lastName}
            </div>
            <div className="text-[11px] text-zinc-500">
              Gym Owner
            </div>
          </div>
        </div>

        {/* Sign Out Button */}
        <button
          onClick={handleLogout}
          type="button"
          className="inline-flex items-center gap-1.5 h-9 px-2.5 sm:px-3 rounded-md border border-zinc-200 bg-white hover:bg-stone-50 hover:border-zinc-300 text-zinc-700 hover:text-zinc-900 text-xs font-medium transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-zinc-900"
          title="Sign out of your gym account"
        >
          <svg className="w-3.5 h-3.5 text-zinc-500" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1" />
          </svg>
          <span className="hidden sm:inline">Sign out</span>
        </button>
      </div>
    </header>
  );
};

export default GymOwnerNavbar;
