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

  const renderStatusBadge = (member) => {
    if (member.status === 2) {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-50 text-emerald-700 border border-emerald-200">
          <span className="w-1.5 h-1.5 rounded-full bg-emerald-500" />
          Active
        </span>
      );
    }
    if (member.status === 1) {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-amber-50 text-amber-700 border border-amber-200">
          <span className="w-1.5 h-1.5 rounded-full bg-amber-500" />
          Not yet logged in
        </span>
      );
    }
    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-slate-100 text-slate-600 border border-slate-200">
        <span className="w-1.5 h-1.5 rounded-full bg-slate-400" />
        {member.statusName || 'Inactive'}
      </span>
    );
  };

  const startRecord = totalCount === 0 ? 0 : (pageNumber - 1) * pageSize + 1;
  const endRecord = Math.min(pageNumber * pageSize, totalCount);

  return (
    <div className="space-y-4">
      {/* Breadcrumb */}
      <nav className="flex items-center gap-1.5 text-xs text-slate-500">
        <Link to="/receptionist/dashboard" className="text-blue-600 hover:underline no-underline font-medium">
          Dashboard
        </Link>
        <span>›</span>
        <span className="text-slate-700 font-medium">All Members</span>
      </nav>

      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-lg font-bold text-slate-900 tracking-tight">All Members</h1>
          <p className="text-xs text-slate-500 mt-0.5">
            Browse, search, and track all registered members ({totalCount} total).
          </p>
        </div>

        <Link
          to="/receptionist/customers/add"
          className="inline-flex items-center gap-1.5 px-3.5 py-2 text-xs font-semibold text-white bg-zinc-900 hover:bg-zinc-800 rounded-lg transition no-underline self-start sm:self-auto"
        >
          <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2" d="M12 5v14m7-7H5" />
          </svg>
          <span>New Registration</span>
        </Link>
      </div>

      {/* Directory Table Card */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        {/* Filter & Search Bar */}
        <div className="p-3.5 border-b border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3 bg-slate-50/50">
          <div className="flex items-center gap-1.5 flex-wrap">
            {STATUS_TABS.map((tab) => {
              const active = statusFilter === tab.id;
              return (
                <button
                  key={tab.id}
                  type="button"
                  onClick={() => handleStatusChange(tab.id)}
                  className={`px-3 py-1.5 rounded-lg text-xs font-medium transition cursor-pointer border ${
                    active
                      ? 'bg-zinc-900 text-white border-zinc-900'
                      : 'bg-white text-slate-600 border-slate-200 hover:bg-slate-100'
                  }`}
                >
                  {tab.label}
                </button>
              );
            })}
          </div>

          <div className="flex items-center gap-2.5 flex-wrap sm:flex-nowrap">
            <div className="relative flex-1 sm:w-64">
              <svg
                className="w-3.5 h-3.5 text-slate-400 absolute left-2.5 top-1/2 -translate-y-1/2 pointer-events-none"
                fill="none"
                stroke="currentColor"
                viewBox="0 0 24 24"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth="2"
                  d="M21 21l-4.35-4.35m0 0A7.5 7.5 0 1010.5 18a7.5 7.5 0 006.15-3.35z"
                />
              </svg>
              <input
                type="text"
                placeholder="Search code, name, email, phone..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-zinc-900"
              />
            </div>

            <select
              value={`${sortBy}:${sortOrder}`}
              onChange={handleSortChange}
              className="text-xs font-medium text-slate-700 bg-white border border-slate-300 rounded-lg px-2.5 py-1.5 focus:outline-none focus:border-zinc-900"
            >
              <option value="CreatedAt:desc">Newest First</option>
              <option value="CreatedAt:asc">Oldest First</option>
              <option value="Name:asc">Name (A-Z)</option>
              <option value="Name:desc">Name (Z-A)</option>
              <option value="MemberCode:asc">Member Code (Asc)</option>
              <option value="Email:asc">Email (A-Z)</option>
            </select>
          </div>
        </div>

        {/* Table */}
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-slate-200 bg-slate-50 text-slate-500 font-semibold uppercase text-[11px] tracking-wider">
                <th className="py-2.5 px-4">Member</th>
                <th className="py-2.5 px-4">Contact</th>
                <th className="py-2.5 px-4">Details</th>
                <th className="py-2.5 px-4">Emergency Contact</th>
                <th className="py-2.5 px-4">Status</th>
                <th className="py-2.5 px-4 text-right">Registered</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={6} className="py-10 text-center text-slate-500">
                    Loading members...
                  </td>
                </tr>
              ) : members.length === 0 ? (
                <tr>
                  <td colSpan={6} className="py-10 text-center text-slate-500">
                    No member records found.
                  </td>
                </tr>
              ) : (
                members.map((member) => {
                  const fullName = member.fullName || `${member.firstName || ''} ${member.lastName || ''}`.trim() || 'Member';
                  const initials = getInitials(member.firstName, member.lastName, fullName) || 'M';
                  const registeredDate = member.createdAt
                    ? new Date(member.createdAt).toLocaleDateString('en-IN', {
                        day: '2-digit',
                        month: 'short',
                        year: 'numeric'
                      })
                    : '—';

                  return (
                    <tr key={member.id} className="hover:bg-slate-50/80 transition-colors">
                      <td className="py-3 px-4">
                        <div className="flex items-center gap-3">
                          <div className="w-8 h-8 rounded-md bg-slate-100 border border-slate-200 text-slate-700 font-semibold text-[11px] flex items-center justify-center shrink-0">
                            {initials}
                          </div>
                          <div>
                            <div className="font-semibold text-slate-900 leading-tight">{fullName}</div>
                            <div className="text-[11px] text-slate-500 mt-0.5 font-mono">{member.memberCode}</div>
                          </div>
                        </div>
                      </td>

                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium tabular-nums">{member.phoneNumber || '—'}</div>
                        <div className="text-[11px] text-slate-500">{member.email || '—'}</div>
                      </td>

                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium">{member.genderName || '—'}</div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          Joined: {member.joiningDate || '—'}
                        </div>
                      </td>

                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium">
                          {[member.emergencyContactName, member.emergencyContactRelation].filter(Boolean).join(' · ') || '—'}
                        </div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          {member.emergencyContactPhone || '—'}
                        </div>
                      </td>

                      <td className="py-3 px-4">{renderStatusBadge(member)}</td>

                      <td className="py-3 px-4 text-right text-slate-500 tabular-nums">{registeredDate}</td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        <div className="px-4 py-3 border-t border-slate-200 bg-slate-50/50 flex items-center justify-between text-xs text-slate-600">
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
              className="px-3 py-1.5 rounded-md border border-slate-300 bg-white text-slate-700 font-medium hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer"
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
              className="px-3 py-1.5 rounded-md border border-slate-300 bg-white text-slate-700 font-medium hover:bg-slate-50 disabled:opacity-40 disabled:cursor-not-allowed cursor-pointer"
            >
              Next
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};

export default MemberDirectory;
