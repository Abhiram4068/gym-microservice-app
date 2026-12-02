import { useState } from 'react';
import { Outlet, Link, useLocation } from 'react-router-dom';
import SuperAdminNavbar from '../../components/superadmin/SuperAdminNavbar';
import SuperAdminSidebar from '../../components/superadmin/SuperAdminSidebar';

const SuperAdminLayout = () => {
  const [globalSearch, setGlobalSearch] = useState('');
  const [breadcrumbTitle, setBreadcrumbTitle] = useState('');
  const location = useLocation();

  const isOwnersList = location.pathname === '/admin/owners';
  const isOwnerDetails = location.pathname.startsWith('/admin/owners/');

  return (
    <div className="min-h-screen bg-[#f4f6fa] text-[#101828] font-sans antialiased">
      <SuperAdminNavbar searchQuery={globalSearch} onSearchChange={setGlobalSearch} />
      <div className="flex">
        <SuperAdminSidebar />
        <main className="ml-0 lg:ml-[224px] mt-[54px] flex-1 p-5 sm:p-6 pb-16 min-h-[calc(100vh-54px)]">
          <div className="max-w-[1400px] mx-auto">
            {(isOwnersList || isOwnerDetails) && (
              <div className="flex items-center gap-2 text-xs text-[#667085] mb-3">
                <Link to="/admin/dashboard" className="hover:text-[#116dff] transition">Home</Link>
                <span>/</span>
                {isOwnerDetails ? (
                  <>
                    <Link to="/admin/owners" className="hover:text-[#116dff] transition">Gym Owners</Link>
                    <span>/</span>
                    <span className="font-semibold text-[#101828]">{breadcrumbTitle || 'Owner Details'}</span>
                  </>
                ) : (
                  <span className="font-semibold text-[#101828]">Gym Owners</span>
                )}
              </div>
            )}
            <Outlet context={{ globalSearch, setGlobalSearch, setBreadcrumbTitle }} />
          </div>
        </main>
      </div>
    </div>
  );
};

export default SuperAdminLayout;
