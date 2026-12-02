import React, { useState, useEffect, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { getUserData } from '../../utils/tokenStorage';
import { getInitials } from '../../utils/initials';
import { useToast } from '../../components/common/useToast';
import { membersApi } from '../../api/members';

const ReceptionistDashboard = () => {
  const { showToast } = useToast();
  const user = getUserData();

  const [members, setMembers] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [hasPreviousPage, setHasPreviousPage] = useState(false);
  const [hasNextPage, setHasNextPage] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  const [searchTerm, setSearchTerm] = useState('');
  const [statusFilter, setStatusFilter] = useState('all'); // 'all' | 'active' | 'inactive'
  const [sortBy, setSortBy] = useState('CreatedAt');
  const [sortOrder, setSortOrder] = useState('desc');
  const [currentTime, setCurrentTime] = useState(new Date());

  const [selectedMember, setSelectedMember] = useState(null);
  const [isLoadingDetail, setIsLoadingDetail] = useState(false);
  const [actionMemberId, setActionMemberId] = useState(null);
  const [memberToDelete, setMemberToDelete] = useState(null);

  useEffect(() => {
    const timer = setInterval(() => setCurrentTime(new Date()), 60000);
    return () => clearInterval(timer);
  }, []);

  const fetchMembers = useCallback(async () => {
    setIsLoading(true);
    try {
      const params = {
        pageNumber,
        pageSize,
        sortBy,
        sortOrder
      };

      if (searchTerm.trim()) {
        params.search = searchTerm.trim();
      }
      if (statusFilter === 'pending') {
        params.status = 1;
      } else if (statusFilter === 'active') {
        params.status = 2;
      } else if (statusFilter === 'inactive') {
        params.status = 3;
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
  }, [pageNumber, pageSize, searchTerm, statusFilter, sortBy, sortOrder, showToast]);

  useEffect(() => {
    const debounce = setTimeout(() => {
      fetchMembers();
    }, 250);
    return () => clearTimeout(debounce);
  }, [fetchMembers]);

  const handleStatusTabChange = (tab) => {
    setStatusFilter(tab);
    setPageNumber(1);
  };

  const handleSearchChange = (e) => {
    setSearchTerm(e.target.value);
    setPageNumber(1);
  };

  const handleSortChange = (e) => {
    const [nextSortBy, nextSortOrder] = e.target.value.split(':');
    setSortBy(nextSortBy);
    setSortOrder(nextSortOrder);
    setPageNumber(1);
  };

  const handleViewMember = async (memberId) => {
    setIsLoadingDetail(true);
    setSelectedMember({ id: memberId });
    const res = await membersApi.getMemberById(memberId);
    if (res.success && res.data) {
      setSelectedMember(res.data);
    } else {
      setSelectedMember(null);
      showToast(res.message || 'Failed to load member details.', 'error');
    }
    setIsLoadingDetail(false);
  };

  const handleToggleStatus = async (member) => {
    if (actionMemberId) return;
    setActionMemberId(member.id);
    const res = await membersApi.toggleMemberStatus(member.id);
    if (res.success && res.data) {
      setMembers((prev) => prev.map((m) => (m.id === member.id ? res.data : m)));
      if (selectedMember?.id === member.id) {
        setSelectedMember(res.data);
      }
      showToast(res.message || 'Member status updated.');
    } else {
      showToast(res.message || 'Failed to update member status.', 'error');
    }
    setActionMemberId(null);
  };

  const handleConfirmDelete = async () => {
    if (!memberToDelete || actionMemberId) return;
    const target = memberToDelete;
    setActionMemberId(target.id);
    const res = await membersApi.deleteMember(target.id);
    if (res.success) {
      setMemberToDelete(null);
      if (selectedMember?.id === target.id) {
        setSelectedMember(null);
      }
      showToast(res.message || 'Member deleted successfully.');
      fetchMembers();
    } else {
      showToast(res.message || 'Failed to delete member.', 'error');
    }
    setActionMemberId(null);
  };

  const activeInPage = members.filter((m) => m.status === 2).length;
  const pendingInPage = members.filter((m) => m.status === 1).length;
  const recentSignups = members.filter(
    (m) => m.createdAt && new Date(m.createdAt) >= new Date(Date.now() - 7 * 86400000)
  ).length;

  const formattedDate = currentTime.toLocaleDateString('en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: 'numeric'
  });

  const formattedClock = currentTime.toLocaleTimeString([], {
    hour: '2-digit',
    minute: '2-digit'
  });

  const formatDate = (value) => {
    if (!value) return '—';
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return value;
    return d.toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
      year: 'numeric'
    });
  };

  return (
    <div className="max-w-[1440px] mx-auto pb-4 space-y-4 text-slate-900 no-scrollbar">
      {/* 1. Top Front-Office Command Header */}


      {/* 2. Unified Operational Telemetry Strip */}
      <div className="grid grid-cols-2 lg:grid-cols-4">
        <div className="p-4 flex items-center justify-between">
          <div>
            <p className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              Total Members
            </p>
            <p className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
              {totalCount}
            </p>
          </div>
        </div>

        <div className="p-4 flex items-center justify-between">
          <div>
            <p className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              Active (This Page)
            </p>
            <p className="text-2xl font-bold text-emerald-600 tabular-nums mt-1">
              {activeInPage}
            </p>
          </div>
        </div>

        <div className="p-4 flex items-center justify-between">
          <div>
            <p className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              Pending (This Page)
            </p>
            <p className="text-2xl font-bold text-amber-600 tabular-nums mt-1">
              {pendingInPage}
            </p>
          </div>
        </div>

        <div className="p-4 flex items-center justify-between">
          <div>
            <p className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
              New Signups (7d)
            </p>
            <p className="text-2xl font-bold text-slate-900 tabular-nums mt-1">
              {recentSignups}
            </p>
          </div>
        </div>
      </div>

      {/* 3. Member Directory Console */}
      <div className="bg-white border border-slate-200 rounded-xl overflow-hidden">
        {/* Console Toolbar */}
        <div className="px-4 py-3.5 border-b border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3 bg-slate-50/50">
          {/* Status Filter Tabs */}
          <div className="flex items-center gap-1 bg-slate-200/70 p-1 rounded-lg w-fit">
            {[
              { key: 'all', label: 'All Members' },
              { key: 'pending', label: 'Pending' },
              { key: 'active', label: 'Active' },
              { key: 'inactive', label: 'Inactive' }
            ].map((tab) => (
              <button
                key={tab.key}
                type="button"
                onClick={() => handleStatusTabChange(tab.key)}
                className={`px-3 py-1 rounded-md text-xs font-semibold transition cursor-pointer border-none ${
                  statusFilter === tab.key
                    ? 'bg-white text-slate-900 shadow-2xs'
                    : 'bg-transparent text-slate-600 hover:text-slate-900'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          {/* Search & Sort Controls */}
          <div className="flex items-center flex-wrap gap-2">
            <div className="relative w-full sm:w-64">
              <svg
                className="absolute left-3 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400"
                fill="none"
                stroke="currentColor"
                viewBox="0 0 24 24"
              >
                <path
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  strokeWidth="2"
                  d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z"
                />
              </svg>
              <input
                type="text"
                placeholder="Search code, name, email, phone..."
                value={searchTerm}
                onChange={handleSearchChange}
                className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-slate-900"
              />
            </div>

            <select
              value={`${sortBy}:${sortOrder}`}
              onChange={handleSortChange}
              className="text-xs font-medium text-slate-700 bg-white border border-slate-300 rounded-lg px-2.5 py-1.5 focus:outline-none focus:border-slate-900"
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

        {/* High-Density Front Desk Table */}
        <div className="overflow-x-auto no-scrollbar">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-slate-200 bg-slate-50 text-slate-500 font-semibold uppercase text-[11px] tracking-wider">
                <th className="py-2.5 px-4">Member</th>
                <th className="py-2.5 px-4">Contact</th>
                <th className="py-2.5 px-4">Details</th>
                <th className="py-2.5 px-4">Emergency Contact</th>
                <th className="py-2.5 px-4">Status</th>
                <th className="py-2.5 px-4">Registered</th>
                <th className="py-2.5 px-4 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={7} className="py-10 text-center text-slate-500">
                    Loading members...
                  </td>
                </tr>
              ) : members.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-10 text-center text-slate-500">
                    No member records found.
                  </td>
                </tr>
              ) : (
                members.map((member) => {
                  const fullName = member.fullName || `${member.firstName} ${member.lastName}`.trim();
                  const initials = getInitials(member.firstName, member.lastName, fullName) || 'M';

                  return (
                    <tr key={member.id} className="hover:bg-slate-50/80 transition-colors">
                      {/* Member Info */}
                      <td className="py-3 px-4">
                        <div className="flex items-center gap-3">
                          <div className="w-8 h-8 text-[#116dff] font-bold text-[11px] flex items-center justify-center shrink-0">
                            {initials}
                          </div>
                          <div>
                            <div className="font-semibold text-slate-900 leading-tight">
                              {fullName}
                            </div>
                            <div className="text-[11px] text-slate-500 mt-0.5">
                              {member.memberCode}
                            </div>
                          </div>
                        </div>
                      </td>

                      {/* Contact */}
                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium tabular-nums">
                          {member.phoneNumber}
                        </div>
                        <div className="text-[11px] text-slate-500">
                          {member.email || '—'}
                        </div>
                      </td>

                      {/* Details */}
                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium">
                          {member.genderName || '—'}
                        </div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          Joined: {member.joiningDate || '—'}
                        </div>
                      </td>

                      {/* Emergency Contact */}
                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium">
                          {[member.emergencyContactName, member.emergencyContactRelation].filter(Boolean).join(' · ') || '—'}
                        </div>
                        <div className="text-[11px] text-slate-500 tabular-nums">
                          {member.emergencyContactPhone || '—'}
                        </div>
                      </td>

                      {/* Status */}
                      <td className="py-3 px-4">
                        {member.status === 2 ? (
                          <span className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded text-[11px] font-semibold bg-emerald-50 text-emerald-800 border border-emerald-200/80">
                            <span className="w-1.5 h-1.5 rounded-full bg-emerald-500" />
                            Active
                          </span>
                        ) : member.status === 1 ? (
                          <span className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded-xl text-[11px] font-semibold bg-amber-50 text-amber-800 border border-amber-200/80">
                            <span className="w-1.5 h-1.5 rounded-full bg-amber-500" />
                            Not yet logged in
                          </span>
                        ) : (
                          <span className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded text-[11px] font-semibold bg-slate-100 text-slate-600 border border-slate-200">
                            <span className="w-1.5 h-1.5 rounded-full bg-slate-400" />
                            {member.statusName || 'Inactive'}
                          </span>
                        )}
                      </td>

                      {/* Registered */}
                      <td className="py-3 px-4 text-slate-600 font-medium tabular-nums">
                        {formatDate(member.createdAt)}
                      </td>

                      {/* Actions */}
                      <td className="py-3 px-4 text-right">
                        <div className="inline-flex items-center justify-end gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleViewMember(member.id)}
                            className="px-2.5 py-1 text-[11px] font-medium text-slate-700 bg-white border border-slate-300 rounded hover:bg-slate-50 transition cursor-pointer"
                          >
                            View
                          </button>

                          <button
                            type="button"
                            disabled={actionMemberId === member.id}
                            onClick={() => handleToggleStatus(member)}
                            className={`px-2.5 py-1 text-[11px] font-medium rounded border transition cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed ${
                              member.status === 2
                                ? 'text-slate-700 bg-slate-50 border-slate-300 hover:bg-slate-100'
                                : 'text-emerald-700 bg-white border-emerald-300 hover:bg-emerald-50'
                            }`}
                          >
                            {actionMemberId === member.id
                              ? 'Updating...'
                              : member.status === 2
                              ? 'Deactivate'
                              : 'Activate'}
                          </button>

                          <button
                            type="button"
                            disabled={actionMemberId === member.id}
                            onClick={() => setMemberToDelete(member)}
                            className="px-2.5 py-1 text-[11px] font-medium text-red-600 bg-white border border-red-200 rounded hover:bg-red-50 transition cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed"
                          >
                            Delete
                          </button>
                        </div>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination Footer */}
        <div className="px-4 py-3 border-t border-slate-200 bg-slate-50/40 flex items-center justify-between text-xs text-slate-600">
          <div>
            Showing <span className="font-semibold text-slate-900">{members.length}</span> of{' '}
            <span className="font-semibold text-slate-900">{totalCount}</span> members &middot; Page{' '}
            <span className="font-semibold text-slate-900">{pageNumber}</span> of{' '}
            <span className="font-semibold text-slate-900">{totalPages}</span>
          </div>
          <div className="flex items-center gap-2">
            <button
              type="button"
              disabled={!hasPreviousPage || isLoading}
              onClick={() => setPageNumber((p) => Math.max(1, p - 1))}
              className="px-3 py-1 rounded-md border border-slate-300 bg-white text-slate-700 font-medium disabled:opacity-50 disabled:cursor-not-allowed cursor-pointer hover:bg-slate-50"
            >
              Previous
            </button>
            <button
              type="button"
              disabled={!hasNextPage || isLoading}
              onClick={() => setPageNumber((p) => p + 1)}
              className="px-3 py-1 rounded-md border border-slate-300 bg-white text-slate-700 font-medium disabled:opacity-50 disabled:cursor-not-allowed cursor-pointer hover:bg-slate-50"
            >
              Next
            </button>
          </div>
        </div>
      </div>

      {/* View Member Details Modal */}
      {selectedMember && (
        <div className="fixed inset-0 z-50 bg-slate-900/40 flex items-center justify-center p-4">
          <div className="bg-white border border-slate-200 rounded-xl shadow-lg w-full max-w-lg overflow-hidden">
            <div className="px-5 py-3.5 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Member Details</h3>
                {!isLoadingDetail && selectedMember.memberCode && (
                  <p className="text-[11px] font-mono text-slate-500 mt-0.5">{selectedMember.memberCode}</p>
                )}
              </div>
              <button
                type="button"
                onClick={() => setSelectedMember(null)}
                className="px-2 py-1 text-xs font-medium text-slate-500 hover:text-slate-900 bg-transparent border-none cursor-pointer"
              >
                Close
              </button>
            </div>

            {isLoadingDetail ? (
              <div className="p-8 text-center text-xs text-slate-500">Loading member details...</div>
            ) : (
              <div className="p-5 space-y-4 text-xs">
                <div className="grid grid-cols-2 gap-3">
                  <div>
                    <div className="text-[11px] text-slate-500">Full Name</div>
                    <div className="font-semibold text-slate-900 mt-0.5">
                      {selectedMember.fullName || `${selectedMember.firstName || ''} ${selectedMember.lastName || ''}`.trim()}
                    </div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Status</div>
                    <div className="font-semibold text-slate-900 mt-0.5">{selectedMember.statusName || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Email</div>
                    <div className="font-medium text-slate-800 mt-0.5">{selectedMember.email || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Phone</div>
                    <div className="font-medium text-slate-800 mt-0.5 tabular-nums">{selectedMember.phoneNumber || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Gender</div>
                    <div className="font-medium text-slate-800 mt-0.5">{selectedMember.genderName || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Date of Birth</div>
                    <div className="font-medium text-slate-800 mt-0.5 tabular-nums">{selectedMember.dateOfBirth || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Joining Date</div>
                    <div className="font-medium text-slate-800 mt-0.5 tabular-nums">{selectedMember.joiningDate || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] text-slate-500">Registered At</div>
                    <div className="font-medium text-slate-800 mt-0.5 tabular-nums">{formatDate(selectedMember.createdAt)}</div>
                  </div>
                </div>

                <div className="pt-3 border-t border-slate-100">
                  <div className="text-[11px] text-slate-500">Address</div>
                  <div className="font-medium text-slate-800 mt-0.5">{selectedMember.address || '—'}</div>
                </div>

                <div className="pt-3 border-t border-slate-100">
                  <div className="text-[11px] text-slate-500">Emergency Contact</div>
                  <div className="font-medium text-slate-800 mt-0.5">
                    {[
                      selectedMember.emergencyContactName,
                      selectedMember.emergencyContactRelation,
                      selectedMember.emergencyContactPhone
                    ]
                      .filter(Boolean)
                      .join(' · ') || '—'}
                  </div>
                </div>
              </div>
            )}

            <div className="px-5 py-3 border-t border-slate-200 bg-slate-50 flex items-center justify-end gap-2">
              <button
                type="button"
                onClick={() => setSelectedMember(null)}
                className="px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-300 rounded-md hover:bg-slate-50 cursor-pointer"
              >
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Delete Confirmation Modal */}
      {memberToDelete && (
        <div className="fixed inset-0 z-50 bg-slate-900/40 flex items-center justify-center p-4">
          <div className="bg-white border border-slate-200 rounded-xl shadow-lg w-full max-w-sm p-5 space-y-4">
            <div>
              <h3 className="text-sm font-bold text-slate-900">Delete Member</h3>
              <p className="text-xs text-slate-600 mt-1">
                Are you sure you want to delete{' '}
                <span className="font-semibold text-slate-900">
                  {memberToDelete.fullName || `${memberToDelete.firstName || ''} ${memberToDelete.lastName || ''}`.trim()}
                </span>
                ? This will mark the member record as deleted.
              </p>
            </div>
            <div className="flex items-center justify-end gap-2">
              <button
                type="button"
                disabled={actionMemberId === memberToDelete.id}
                onClick={() => setMemberToDelete(null)}
                className="px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-300 rounded-md hover:bg-slate-50 cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={actionMemberId === memberToDelete.id}
                onClick={handleConfirmDelete}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-red-600 hover:bg-red-700 rounded-md border-none cursor-pointer disabled:opacity-50"
              >
                {actionMemberId === memberToDelete.id ? 'Deleting...' : 'Confirm Delete'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default ReceptionistDashboard;
