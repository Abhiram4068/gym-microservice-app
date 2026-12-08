import React, { useState } from 'react';
import { Outlet, Link, useLocation } from 'react-router-dom';
import { NotificationProvider } from '../../context/NotificationContext';
import ReceptionistNavbar from '../../components/receptionist/ReceptionistNavbar';
import ReceptionistSidebar from '../../components/receptionist/ReceptionistSidebar';

const ReceptionistLayout = () => {
  const [mobileOpen, setMobileOpen] = useState(false);
  const [breadcrumbTitle, setBreadcrumbTitle] = useState('');
  const location = useLocation();

  const isMembersList = location.pathname === '/receptionist/customers';
  const isCreateMember =
    location.pathname === '/receptionist/customers/add' ||
    location.pathname === '/receptionist/customers/create';
  const isMemberDetails =
    location.pathname.startsWith('/receptionist/customers/') && !isCreateMember;

  return (
    <NotificationProvider>
      <div className="min-h-screen bg-[#f8fafc] text-[#101828] font-sans antialiased">
        {/* Top Navbar */}
        <ReceptionistNavbar onToggleMobile={() => setMobileOpen(!mobileOpen)} />

        {/* Fixed Sidebar & Main Content */}
        <div className="flex">
          <ReceptionistSidebar
            isMobileOpen={mobileOpen}
            onCloseMobile={() => setMobileOpen(false)}
          />

          <main className="flex-1 ml-0 lg:ml-[240px] mt-14 p-4 sm:p-6 no-scrollbar">
            <div className="max-w-[1200px] mx-auto">
              {(isMembersList || isCreateMember || isMemberDetails) && (
                <nav className="flex items-center gap-1.5 text-xs text-[#2563eb] font-medium mb-3">
                  <Link to="/receptionist/dashboard" className="hover:underline text-[#2563eb] no-underline">
                    Dashboard
                  </Link>
                  <span className="text-[#94a3b8]">›</span>
                  {isCreateMember || isMemberDetails ? (
                    <>
                      <Link to="/receptionist/customers" className="hover:underline text-[#2563eb] no-underline">
                        Members
                      </Link>
                      <span className="text-[#94a3b8]">›</span>
                      <span className="text-[#64748b] font-normal">
                        {isCreateMember ? 'New registration' : breadcrumbTitle || 'Member Details'}
                      </span>
                    </>
                  ) : (
                    <span className="text-[#64748b] font-normal">Members</span>
                  )}
                </nav>
              )}
              <Outlet context={{ setBreadcrumbTitle }} />
            </div>
          </main>
        </div>
      </div>
    </NotificationProvider>
  );
};

export default ReceptionistLayout;
