import { useState, useEffect, useCallback } from 'react';
import { useParams, useNavigate, useOutletContext } from 'react-router-dom';
import { useToast } from '../../components/common/useToast';
import { membersApi } from '../../api/members';
import { getInitials } from '../../utils/initials';

const AVATAR_COLORS = ['#00bfa5', '#116dff', '#f59e0b', '#8b5cf6', '#ec4899', '#0284c7', '#10b981', '#6366f1'];

const getAvatarColor = (str) => {
  if (!str) return '#116dff';
  let hash = 0;
  for (let i = 0; i < str.length; i++) {
    hash = str.charCodeAt(i) + ((hash << 5) - hash);
  }
  return AVATAR_COLORS[Math.abs(hash) % AVATAR_COLORS.length];
};

const MemberDetails = () => {
  const { id } = useParams();
  const navigate = useNavigate();
  const { showToast } = useToast();
  const outletCtx = useOutletContext();
  const setBreadcrumbTitle = outletCtx?.setBreadcrumbTitle;

  const [member, setMember] = useState(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState('');
  const [isSubmittingAction, setIsSubmittingAction] = useState(false);
  const [showDeleteModal, setShowDeleteModal] = useState(false);

  const fetchDetails = useCallback(async () => {
    if (!id) return;
    setIsLoading(true);
    setError('');
    try {
      const res = await membersApi.getMemberById(id);
      if (res.success && res.data) {
        setMember(res.data);
      } else {
        setError(res.message || 'Member details could not be loaded.');
      }
    } catch (err) {
      setError(err.message || 'An unexpected error occurred while fetching member details.');
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    fetchDetails();
  }, [fetchDetails]);

  useEffect(() => {
    if (!setBreadcrumbTitle) return;
    const name = member
      ? member.fullName || `${member.firstName || ''} ${member.lastName || ''}`.trim() || 'Member Details'
      : '';
    setBreadcrumbTitle(name);
    return () => setBreadcrumbTitle('');
  }, [member, setBreadcrumbTitle]);

  const copyToClipboard = (text, label) => {
    if (!text || text === '—') return;
    navigator.clipboard
      .writeText(text)
      .then(() => showToast(`Copied ${label}`))
      .catch(() => showToast(`Copied: ${text}`));
  };

  const formatDate = (value) => {
    if (!value) return '—';
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return value;
    return d.toLocaleDateString('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    });
  };

  const renderStatusBadge = (status, statusName) => {
    if (status === 2) {
      return (
        <span className="inline-block px-2 py-0.5 rounded-xs text-[11px] font-medium bg-emerald-600 text-white">
          {statusName || 'Active'}
        </span>
      );
    }
    if (status === 1) {
      return (
        <span className="inline-block px-2 py-0.5 rounded-xs text-[11px] font-medium bg-slate-500 text-white">
          {statusName || 'Pending'}
        </span>
      );
    }
    return (
      <span className="inline-block px-2 py-0.5 rounded-xs text-[11px] font-medium bg-slate-400 text-white">
        {statusName || 'Inactive'}
      </span>
    );
  };

  const handleToggleStatus = async () => {
    if (!id || isSubmittingAction) return;
    setIsSubmittingAction(true);
    try {
      const res = await membersApi.toggleMemberStatus(id);
      if (res.success && res.data) {
        setMember(res.data);
        showToast(res.message || 'Member status updated.');
      } else {
        showToast(res.message || 'Failed to update member status.', 'error');
      }
    } catch (err) {
      showToast(err.message || 'An error occurred while updating status.', 'error');
    } finally {
      setIsSubmittingAction(false);
    }
  };

  const handleConfirmDelete = async () => {
    if (!id || isSubmittingAction) return;
    setIsSubmittingAction(true);
    try {
      const res = await membersApi.deleteMember(id);
      if (res.success) {
        setShowDeleteModal(false);
        showToast(res.message || 'Member deleted successfully.');
        navigate('/receptionist/customers', { replace: true });
      } else {
        showToast(res.message || 'Failed to delete member.', 'error');
      }
    } catch (err) {
      showToast(err.message || 'An error occurred while deleting member.', 'error');
    } finally {
      setIsSubmittingAction(false);
    }
  };

  if (isLoading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[420px] gap-3">
        <svg className="w-8 h-8 animate-spin text-[#116dff]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
          <circle cx="12" cy="12" r="10" strokeOpacity="0.25" stroke="currentColor" />
          <path d="M12 2a10 10 0 0 1 10 10" />
        </svg>
        <p className="text-sm font-medium text-slate-500">Loading member details...</p>
      </div>
    );
  }

  if (error || !member) {
    return (
      <div className="max-w-3xl mx-auto mt-10 p-6 bg-white border border-[#eaecf0] rounded-xl shadow-sm text-center">
        <div className="w-12 h-12 rounded-full bg-red-50 text-red-600 flex items-center justify-center mx-auto mb-4">
          <svg className="w-6 h-6" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
            <circle cx="12" cy="12" r="10" />
            <line x1="12" y1="8" x2="12" y2="12" />
            <line x1="12" y1="16" x2="12.01" y2="16" />
          </svg>
        </div>
        <h2 className="text-lg font-bold text-[#101828] mb-2">Member Not Found</h2>
        <p className="text-sm text-[#475467] mb-6">{error || 'The requested member details could not be retrieved.'}</p>
        <div className="flex items-center justify-center gap-3">
          <button
            type="button"
            onClick={() => navigate('/receptionist/customers')}
            className="px-4 py-2 text-xs font-semibold text-[#344054] bg-white border border-[#d0d5dd] rounded-lg hover:bg-slate-50 transition cursor-pointer"
          >
            ← Back to Members
          </button>
          <button
            type="button"
            onClick={fetchDetails}
            className="px-4 py-2 text-xs font-semibold text-white bg-[#116dff] rounded-lg hover:bg-[#0057e6] transition cursor-pointer border-none"
          >
            Retry Loading
          </button>
        </div>
      </div>
    );
  }

  const memberFullName = member.fullName || `${member.firstName || ''} ${member.lastName || ''}`.trim() || 'Member';
  const avatarColor = getAvatarColor(memberFullName);
  const initials = getInitials(member.firstName, member.lastName, memberFullName) || 'M';
  const isActive = member.status === 2;

  return (
    <div className="pb-16">
      {/* Page Header */}
      <div className="mb-6 flex flex-col sm:flex-row sm:items-start justify-between gap-4">
        <div className="flex items-start sm:items-center gap-3.5">
          <div
            className="w-11 h-11 rounded-3xl flex items-center justify-center font-bold text-sm text-white shadow-xs shrink-0"
            style={{ backgroundColor: avatarColor }}
          >
            {initials}
          </div>

          <div>
            <div className="flex items-center flex-wrap gap-2.5">
              <h1 className="text-2xl sm:text-xl font-extrabold tracking-tight text-[#0f172a]">
                {memberFullName}
              </h1>
              {renderStatusBadge(member.status, member.statusName)}
            </div>
            <p className="text-xs sm:text-xs text-[#64748b] mt-1 flex items-center gap-1.5">
              <span className="font-medium text-[#0f172a]">{member.memberCode}</span>
              <span>•</span>
              <span>Registered: {formatDate(member.createdAt)}</span>
            </p>
          </div>
        </div>

        {/* Quick Action Links & Back */}
        <div className="flex items-center gap-4 shrink-0 pt-0.5">
          {member.email && (
            <a
              href={`mailto:${member.email}`}
              className="text-xs font-medium text-[#475467] hover:text-[#101828] hover:underline cursor-pointer transition no-underline"
            >
              Email
            </a>
          )}

          <button
            type="button"
            onClick={handleToggleStatus}
            disabled={isSubmittingAction}
            className={`text-xs font-medium cursor-pointer border-none bg-transparent p-0 transition hover:underline disabled:opacity-40 ${
              isActive ? 'text-[#475467] hover:text-[#101828]' : 'text-[#12b76a] hover:text-[#027a48]'
            }`}
          >
            {isSubmittingAction ? 'Processing...' : isActive ? 'Deactivate' : 'Activate'}
          </button>

          <button
            type="button"
            onClick={() => setShowDeleteModal(true)}
            disabled={isSubmittingAction}
            className="text-xs font-medium text-[#f04438] hover:text-[#b42318] hover:underline cursor-pointer border-none bg-transparent p-0 transition disabled:opacity-40"
          >
            Delete
          </button>

          <span className="text-slate-300">|</span>

          <button
            type="button"
            onClick={() => navigate('/receptionist/customers')}
            className="inline-flex items-center gap-1.5 text-xs font-medium text-[#475467] hover:text-[#101828] hover:underline bg-transparent border-none p-0 transition cursor-pointer"
          >
            <svg className="w-3.5 h-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <line x1="19" y1="12" x2="5" y2="12" />
              <polyline points="12 19 5 12 12 5" />
            </svg>
            <span>Back to Directory</span>
          </button>
        </div>
      </div>

      {/* 3. Main Detail Sections (Stacked Up & Down) */}
      <div className="flex flex-col gap-5">
        {/* Section 1: Member Profile & Contact */}
        <div className=" shadow-2xs p-5 sm:p-6">
          <div className="pb-3 mb-4 border-b border-slate-200">
            <h2 className="text-sm font-semibold text-[#101828]">Member Profile &amp; Contact</h2>
          </div>

          <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-x-6 gap-y-4 text-xs">
            <div>
              <dt className="text-[#667085] font-medium">Full Name</dt>
              <dd className="font-semibold text-[#101828] mt-1">{memberFullName}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Member Code</dt>
              <dd className="mt-1 inline-flex items-center gap-1.5">
                <span className=" font-semibold text-[#101828]">{member.memberCode || '—'}</span>
                {member.memberCode && (
                  <button
                    type="button"
                    onClick={() => copyToClipboard(member.memberCode, 'Member Code')}
                    className="text-[#98a2b3] hover:text-[#116dff] p-0.5 rounded border-none bg-transparent cursor-pointer"
                    title="Copy Member Code"
                  >
                    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                      <rect x="9" y="9" width="13" height="13" rx="2" />
                      <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
                    </svg>
                  </button>
                )}
              </dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Email Address</dt>
              <dd className="mt-1 inline-flex items-center gap-1.5">
                {member.email ? (
                  <a href={`mailto:${member.email}`} className="font-semibold text-[#116dff] hover:underline">
                    {member.email}
                  </a>
                ) : (
                  <span className="text-[#101828]">—</span>
                )}
                {member.email && (
                  <button
                    type="button"
                    onClick={() => copyToClipboard(member.email, 'Email')}
                    className="text-[#98a2b3] hover:text-[#116dff] p-0.5 rounded border-none bg-transparent cursor-pointer"
                    title="Copy Email"
                  >
                    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                      <rect x="9" y="9" width="13" height="13" rx="2" />
                      <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
                    </svg>
                  </button>
                )}
              </dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Phone Number</dt>
              <dd className="mt-1 inline-flex items-center gap-1.5">
                <span className="font-semibold text-[#101828] tabular-nums">{member.phoneNumber || '—'}</span>
                {member.phoneNumber && (
                  <button
                    type="button"
                    onClick={() => copyToClipboard(member.phoneNumber, 'Phone Number')}
                    className="text-[#98a2b3] hover:text-[#116dff] p-0.5 rounded border-none bg-transparent cursor-pointer"
                    title="Copy Phone Number"
                  >
                    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                      <rect x="9" y="9" width="13" height="13" rx="2" />
                      <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
                    </svg>
                  </button>
                )}
              </dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Gender</dt>
              <dd className="font-semibold text-[#101828] mt-1">{member.genderName || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Date of Birth</dt>
              <dd className="font-semibold text-[#101828] tabular-nums mt-1">{member.dateOfBirth || '—'}</dd>
            </div>

            <div className="sm:col-span-2 lg:col-span-3  border-t border-slate-100">
              <dt className="text-[#667085] font-medium">Address</dt>
              <dd className="font-medium text-[#101828] mt-1">{member.address || '—'}</dd>
            </div>
          </dl>
        </div>

        {/* Section 2: Membership & Emergency Contact */}
        <div className=" p-5 sm:p-6">
          <div className="pb-3 mb-4 border-b border-slate-200">
            <h2 className="text-sm font-semibold text-[#101828]">Membership &amp; Emergency Contact</h2>
          </div>

          <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-x-6 gap-y-4 text-xs">
            <div>
              <dt className="text-[#667085] font-medium">Joining Date</dt>
              <dd className="font-semibold text-[#101828] tabular-nums mt-1">{member.joiningDate || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Account Status</dt>
              <dd className="font-semibold text-[#101828] mt-1">{member.statusName || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Created At</dt>
              <dd className="font-semibold text-[#101828] tabular-nums mt-1">{formatDate(member.createdAt)}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Emergency Contact Name</dt>
              <dd className="font-semibold text-[#101828] mt-1">{member.emergencyContactName || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Relationship</dt>
              <dd className="font-semibold text-[#101828] mt-1">{member.emergencyContactRelation || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Emergency Phone</dt>
              <dd className="font-semibold text-[#101828] tabular-nums mt-1">{member.emergencyContactPhone || '—'}</dd>
            </div>

            <div>
              <dt className="text-[#667085] font-medium">Last Updated</dt>
              <dd className="font-semibold text-[#101828] tabular-nums mt-1">{formatDate(member.updatedAt)}</dd>
            </div>
          </dl>
        </div>
      </div>

      {/* Delete Confirmation Modal */}
      {showDeleteModal && (
        <div className="fixed inset-0 z-50 bg-slate-900/40 flex items-center justify-center p-4">
          <div className="bg-white border border-[#eaecf0] rounded-xl shadow-lg w-full max-w-sm p-5 space-y-4">
            <div>
              <h3 className="text-sm font-bold text-[#101828]">Delete Member</h3>
              <p className="text-xs text-[#475467] mt-1">
                Are you sure you want to delete <span className="font-semibold text-[#101828]">{memberFullName}</span>?
              </p>
            </div>
            <div className="flex items-center justify-end gap-2">
              <button
                type="button"
                disabled={isSubmittingAction}
                onClick={() => setShowDeleteModal(false)}
                className="px-3 py-1.5 text-xs font-medium text-[#344054] bg-white border border-[#d0d5dd] rounded-md hover:bg-slate-50 cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={isSubmittingAction}
                onClick={handleConfirmDelete}
                className="px-3 py-1.5 text-xs font-semibold text-white bg-red-600 hover:bg-red-700 rounded-md border-none cursor-pointer disabled:opacity-50"
              >
                {isSubmittingAction ? 'Deleting...' : 'Confirm Delete'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default MemberDetails;
