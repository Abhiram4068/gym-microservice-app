import { useState } from 'react';
import { Outlet } from 'react-router-dom';
import { NotificationProvider } from '../../context/NotificationContext';
import GymOwnerNavbar from '../../components/gymowner/GymOwnerNavbar';
import GymOwnerSidebar from '../../components/gymowner/GymOwnerSidebar';

const GymOwnerLayout = () => {
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false);

  return (
    <NotificationProvider>
      <div className="min-h-dvh bg-stone-100 text-zinc-900 font-sans antialiased">
        {/* Top Fixed Navbar */}
        <GymOwnerNavbar onToggleMobileSidebar={() => setMobileSidebarOpen(!mobileSidebarOpen)} />

        {/* Main Content & Sidebar */}
        <div className="flex">
          <GymOwnerSidebar
            isOpen={mobileSidebarOpen}
            onClose={() => setMobileSidebarOpen(false)}
          />
          <main className="ml-0 lg:ml-[240px] mt-[60px] flex-1 p-4 sm:p-6 lg:p-8 pb-16 min-h-[calc(100dvh-60px)]">
            <Outlet />
          </main>
        </div>
      </div>
    </NotificationProvider>
  );
};

export default GymOwnerLayout;
