import React, { useState, useEffect, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { membersApi } from '../../api/members';
import { useToast } from '../../components/common/useToast';
import { getInitials } from '../../utils/initials';

const STATUS_TABS = [
  { id: 'all', label: 'All' },
  { id: 'active', label: 'Active', statusValue: 2 },
  { id: 'pending', label: 'Not Yet Logged In', statusValue: 1 },
  { id: 'inactive', label: 'Inactive', statusValue: 3 }
];

const MemberDirectory = () => {
  const { showToast } = useToast();

  const [members, setMembers] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [hasPreviousPage, setHasPreviousPage] = useState(false);
  const [hasNextPage, setHasNextPage] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  const [searchTerm, setSearchTerm] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [sortBy, setSortBy] = useState('CreatedAt');
  const [sortOrder, setSortOrder] = useState('desc');

  useEffect(() => {
    const trimmed = searchTerm.trim();
    const timer = setTimeout(() => {
      setDebouncedSearch(trimmed);
      setPageNumber((prev) => (prev === 1 ? prev : 1));
    }, 300);

    return () => clearTimeout(timer);
  }, [searchTerm]);

  const fetchMembers = useCallback(async () => {
    setIsLoading(true);
    try {
      const params = {
        sortBy,
        sortOrder,
        pageNumber,
        pageSize
      };

      if (debouncedSearch) {
        params.search = debouncedSearch;
      }

      const activeTab = STATUS_TABS.find((tab) => tab.id === statusFilter);
      if (activeTab?.statusValue !== undefined) {
        params.status = activeTab.statusValue;
      }

      const res = await membersApi.getMembers(params);
      if (res.success && res.data) {
        setMembers(res.data.items || []);
        setTotalCount(res.data.totalCount || 0);
        setTotalPages(res.data.totalPages || 1);
        setHasPreviousPage(Boolean(res.data.hasPreviousPage));
        setHasNextPage(Boolean(res.data.hasNextPage));
      } else {
        setMembers([]);
        setTotalCount(0);
        setTotalPages(1);
        setHasPreviousPage(false);
        setHasNextPage(false);
        if (res.message) {
          showToast(res.message, 'error');
        }
      }
    } catch {
      setMembers([]);
      showToast('Failed to load members.', 'error');
    } finally {
      setIsLoading(false);
    }
  }, [sortBy, sortOrder, pageNumber, pageSize, debouncedSearch, statusFilter, showToast]);

  useEffect(() => {
    fetchMembers();
  }, [fetchMembers]);

  const handleStatusChange = (tabId) => {
    setStatusFilter(tabId);
    setPageNumber(1);
  };

  const handleSortChange = (e) => {
    const [nextSortBy, nextSortOrder] = e.target.value.split(':');
    setSortBy(nextSortBy);
    setSortOrder(nextSortOrder);
    setPageNumber(1);
  };

  const renderStatusTag = (member) => {
    if (member.status === 2) {
      return (
        <span className="inline-block mt-1 px-1.5 py-0.5 rounded-xs text-[10px] font-medium bg-emerald-600 text-white">
          {member.statusName || 'Active'}
        </span>
      );
    }
    if (member.status === 1) {
      return (
        <span className="inline-block mt-1 px-1.5 py-0.5 rounded-xs text-[10px] font-medium bg-slate-500 text-white">
          {member.statusName || 'Pending'}
        </span>
      );
    }
    return (
      <span className="inline-block mt-1 px-1.5 py-0.5 rounded-xs text-[10px] font-medium bg-slate-400 text-white">
        {member.statusName || 'Inactive'}
      </span>
    );
  };

  const startRecord = totalCount === 0 ? 0 : (pageNumber - 1) * pageSize + 1;
  const endRecord = Math.min(pageNumber * pageSize, totalCount);

  return (
    <div className="pb-16">
      {/* Page Header */}
      <div className="mb-6 flex items-start justify-between gap-4">
        <div>
          <h1 className="text-2xl sm:text-xl font-extrabold tracking-tight text-[#0f172a]">
            All Members
          </h1>
          <p className="text-xs sm:text-xs text-[#64748b] mt-1">
            Browse, search, and manage all registered gym members ({totalCount} total).
          </p>
        </div>

        <Link
          to="/receptionist/customers/add"
          className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-white bg-[#116dff] hover:bg-[#0057e6] rounded-xs transition no-underline shrink-0"
        >
          <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.2" d="M12 4v16m8-8H4" />
          </svg>
          <span>New Registration</span>
        </Link>
      </div>

      <div className="space-y-3">

      {/* Filter & Search Bar */}
      <div className="bg-white border border-slate-200 rounded-xs p-3 flex flex-wrap items-center gap-2.5">
        <div className="flex-1 min-w-[200px]">
          <input
            type="text"
            placeholder="Search code, name, email, phone..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="w-full h-8 px-3 text-xs bg-white border border-slate-300 rounded-xs text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-slate-500"
          />
        </div>

        <select
          value={statusFilter}
          onChange={(e) => handleStatusChange(e.target.value)}
          className="h-8 text-xs text-slate-700 bg-white border border-slate-300 rounded-xs px-2.5 focus:outline-none focus:border-slate-500"
        >
          {STATUS_TABS.map((tab) => (
            <option key={tab.id} value={tab.id}>
              {tab.id === 'all' ? 'All Statuses' : tab.label}
            </option>
          ))}
        </select>

        <select
          value={`${sortBy}:${sortOrder}`}
          onChange={handleSortChange}
          className="h-8 text-xs text-slate-700 bg-white border border-slate-300 rounded-xs px-2.5 focus:outline-none focus:border-slate-500"
        >
          <option value="CreatedAt:desc">Newest First</option>
          <option value="CreatedAt:asc">Oldest First</option>
          <option value="Name:asc">Name (A-Z)</option>
          <option value="Name:desc">Name (Z-A)</option>
          <option value="MemberCode:asc">Member Code (Asc)</option>
          <option value="Email:asc">Email (A-Z)</option>
        </select>

        <button
          type="button"
          onClick={fetchMembers}
          disabled={isLoading}
          className="h-8 px-4 text-xs font-medium text-white bg-[#2d76c4] hover:bg-[#2362a6] rounded-xs transition border-none cursor-pointer inline-flex items-center gap-1.5 disabled:opacity-60"
        >
          <svg className="w-3 h-3" fill="currentColor" viewBox="0 0 20 20">
            <path
              fillRule="evenodd"
              d="M3 3a1 1 0 011-1h12a1 1 0 011 1v3a1 1 0 01-.293.707L12 11.414V15a1 1 0 01-.293.707l-2 2A1 1 0 018 17v-5.586L3.293 6.707A1 1 0 013 6V3z"
              clipRule="evenodd"
            />
          </svg>
          <span>Filter</span>
        </button>
      </div>

      {/* Directory Table */}
      <div className="bg-white border border-slate-200 rounded-xs overflow-hidden">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-slate-200 bg-white text-slate-700 font-semibold text-xs">
                <th className="py-2.5 px-4 w-16">SI No</th>
                <th className="py-2.5 px-4">Name &amp; Code</th>
                <th className="py-2.5 px-4">Contact &amp; Status</th>
                <th className="py-2.5 px-4">Email</th>
                <th className="py-2.5 px-4">Details</th>
                <th className="py-2.5 px-4">Emergency Contact</th>
                <th className="py-2.5 px-4">Joined</th>
                <th className="py-2.5 px-4">Registered</th>
                <th className="py-2.5 px-4 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-200">
              {isLoading ? (
                <tr>
                  <td colSpan={9} className="py-10 text-center text-slate-500">
                    Loading members...
                  </td>
                </tr>
              ) : members.length === 0 ? (
                <tr>
                  <td colSpan={9} className="py-10 text-center text-slate-500">
                    No member records found.
                  </td>
                </tr>
              ) : (
                members.map((member, index) => {
                  const fullName = member.fullName || `${member.firstName || ''} ${member.lastName || ''}`.trim() || 'Member';
                  const serialNo = (pageNumber - 1) * pageSize + index + 1;
                  const registeredDate = member.createdAt
                    ? new Date(member.createdAt).toLocaleDateString('en-IN', {
                        day: '2-digit',
                        month: 'short',
                        year: 'numeric'
                      })
                    : '—';

                  return (
                    <tr key={member.id} className="hover:bg-slate-50 transition-colors">
                      <td className="py-2.5 px-4 text-slate-500 font-medium tabular-nums">
                        {serialNo}
                      </td>
                      <td className="py-2.5 px-4">
                        <div className="flex items-center gap-3">
                          <div>
                            <div className="font-semibold text-slate-900 leading-tight">{fullName}</div>
                            <div className="text-[10px] text-slate-500 mt-0.5">{member.memberCode}</div>
                          </div>
                        </div>
                      </td>

                      <td className="py-2.5 px-4">
                        <div className="text-slate-800 tabular-nums">{member.phoneNumber || '—'}</div>
                        <div>{renderStatusTag(member)}</div>
                      </td>

                      <td className="py-2.5 px-4 text-slate-700">{member.email || '—'}</td>

                      <td className="py-2.5 px-4">
                        {member.address ? (
                          <span className="inline-block px-2 py-0.5 rounded-xs text-[10px] font-medium bg-sky-500 text-white">
                            {member.address}
                          </span>
                        ) : (
                          <span className="text-slate-400">—</span>
                        )}
                      </td>

                      <td className="py-2.5 px-4">
                        <div className="text-slate-800">
                          {[member.emergencyContactName, member.emergencyContactRelation].filter(Boolean).join(' · ') }
                        </div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          {member.emergencyContactPhone || '—'}
                        </div>
                      </td>

                      <td className="py-2.5 px-4 text-slate-700 tabular-nums">{member.joiningDate || '—'}</td>

                      <td className="py-2.5 px-4 text-slate-600 tabular-nums">{registeredDate}</td>

                      <td className="py-2.5 px-4 text-right">
                        <Link
                          to={`/receptionist/customers/${member.id}`}
                          title="View Member Details"
                          aria-label={`View ${fullName}`}
                          className="inline-flex items-center justify-center p-1.5 rounded text-slate-500 hover:text-slate-900 hover:bg-slate-100 transition no-underline"
                        >
                          <svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24" strokeWidth="1.8">
                            <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                            <path strokeLinecap="round" strokeLinejoin="round" d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z" />
                          </svg>
                        </Link>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        <div className="px-4 py-2.5 border-t border-slate-200 bg-white flex items-center justify-between text-xs text-slate-600">
          <div>
            Showing <span className="font-semibold text-slate-900">{startRecord}</span> to{' '}
            <span className="font-semibold text-slate-900">{endRecord}</span> of{' '}
            <span className="font-semibold text-slate-900">{totalCount}</span> members
          </div>

          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={!hasPreviousPage || isLoading}
              onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
              className="px-2.5 py-1 rounded-xs border border-slate-300 bg-white text-slate-700 font-medium hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer"
            >
              Previous
            </button>
            <span className="text-slate-500">
              Page <span className="font-semibold text-slate-900">{pageNumber}</span> of {totalPages}
            </span>
            <button
              type="button"
              disabled={!hasNextPage || isLoading}
              onClick={() => setPageNumber((p) => p + 1)}
              className="px-2.5 py-1 rounded-xs border border-slate-300 bg-white text-slate-700 font-medium hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer"
            >
              Next
            </button>
          </div>
        </div>
      </div>
      </div>
    </div>
  );
};

export default MemberDirectory;
