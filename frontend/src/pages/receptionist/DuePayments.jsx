import { useState, useEffect, useCallback } from 'react';
import { Link } from 'react-router-dom';
import { billingApi } from '../../api/billing';
import { membersApi } from '../../api/members';
import { useToast } from '../../components/common/useToast';
import { getInitials } from '../../utils/initials';

const ALL_PAYMENT_TABS = [
  { id: 'all', label: 'All Payments', dueFilter: '' },
  { id: 'overdue', label: 'Overdue', dueFilter: 'overdue' },
  { id: 'due_soon', label: 'Pending Link', dueFilter: 'due_soon' },
  { id: 'paid', label: 'Paid', dueFilter: 'paid' }
];

const DUE_PAYMENT_TABS = [
  { id: 'due', label: 'All Dues', dueFilter: 'due' },
  { id: 'overdue', label: 'Overdue', dueFilter: 'overdue' },
  { id: 'due_soon', label: 'Pending Link', dueFilter: 'due_soon' }
];

const formatDate = (value) => {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return '—';
  return d.toLocaleDateString('en-IN', {
    day: '2-digit',
    month: 'short',
    year: 'numeric'
  });
};

const DuePayments = ({ pageMode = 'due' }) => {
  const { showToast } = useToast();
  const isAllMode = pageMode === 'all';
  const tabs = isAllMode ? ALL_PAYMENT_TABS : DUE_PAYMENT_TABS;

  const [invoices, setInvoices] = useState([]);
  const [summary, setSummary] = useState({
    totalPendingAmount: 0,
    pendingCount: 0,
    overdueCount: 0,
    paidCount: 0,
    totalCollectedAmount: 0
  });
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [pageNumber, setPageNumber] = useState(1);
  const [pageSize] = useState(10);
  const [hasPreviousPage, setHasPreviousPage] = useState(false);
  const [hasNextPage, setHasNextPage] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [busyInvoiceId, setBusyInvoiceId] = useState(null);

  const [showCreateModal, setShowCreateModal] = useState(false);
  const [modalMembers, setModalMembers] = useState([]);
  const [modalPlans, setModalPlans] = useState([]);
  const [isLoadingModalData, setIsLoadingModalData] = useState(false);
  const [isCreatingLink, setIsCreatingLink] = useState(false);
  const [selectedMemberId, setSelectedMemberId] = useState('');
  const [selectedPlanId, setSelectedPlanId] = useState('');
  const [selectedPurpose, setSelectedPurpose] = useState('2');

  const [searchTerm, setSearchTerm] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [activeTab, setActiveTab] = useState(() => (isAllMode ? 'all' : 'due'));

  useEffect(() => {
    const trimmed = searchTerm.trim();
    const timer = setTimeout(() => {
      setDebouncedSearch(trimmed);
      setPageNumber((prev) => (prev === 1 ? prev : 1));
    }, 300);

    return () => clearTimeout(timer);
  }, [searchTerm]);

  const loadInvoices = useCallback(async () => {
    const selectedTab = tabs.find((t) => t.id === activeTab) || tabs[0];
    const params = {
      sortBy: 'CreatedAt',
      sortOrder: 'desc',
      pageNumber,
      pageSize
    };

    if (selectedTab?.dueFilter) {
      params.dueFilter = selectedTab.dueFilter;
    }
    if (debouncedSearch) {
      params.search = debouncedSearch;
    }

    const res = await billingApi.getInvoices(params);
    return res;
  }, [tabs, activeTab, pageNumber, pageSize, debouncedSearch]);

  const applyInvoicesResult = useCallback(
    (res) => {
      if (res.success && res.data) {
        setInvoices(res.data.items || []);
        setSummary(
          res.data.summary || {
            totalPendingAmount: 0,
            pendingCount: 0,
            overdueCount: 0,
            paidCount: 0,
            totalCollectedAmount: 0
          }
        );
        setTotalCount(res.data.totalCount || 0);
        setTotalPages(Math.max(1, res.data.totalPages || 1));
        setHasPreviousPage(Boolean(res.data.hasPreviousPage));
        setHasNextPage(Boolean(res.data.hasNextPage));
      } else {
        setInvoices([]);
        setTotalCount(0);
        setTotalPages(1);
        setHasPreviousPage(false);
        setHasNextPage(false);
        if (res.message) {
          showToast(res.message, 'error');
        }
      }
    },
    [showToast]
  );

  const fetchInvoices = useCallback(async () => {
    setIsLoading(true);
    try {
      const res = await loadInvoices();
      applyInvoicesResult(res);
    } catch {
      setInvoices([]);
      showToast('Failed to load billing invoices.', 'error');
    } finally {
      setIsLoading(false);
    }
  }, [loadInvoices, applyInvoicesResult, showToast]);

  useEffect(() => {
    let cancelled = false;

    loadInvoices()
      .then((res) => {
        if (!cancelled) {
          applyInvoicesResult(res);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setInvoices([]);
          showToast('Failed to load billing invoices.', 'error');
        }
      })
      .finally(() => {
        if (!cancelled) {
          setIsLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [loadInvoices, applyInvoicesResult, showToast]);

  const handleResendLink = async (invoice) => {
    if (busyInvoiceId) return;
    setBusyInvoiceId(invoice.id);
    try {
      const res = await billingApi.createOrResendPaymentLink({ invoiceId: invoice.id });
      if (res.success) {
        showToast(res.message || `Payment link sent for ${invoice.invoiceNumber}.`);
        await fetchInvoices();
      } else {
        showToast(res.message || 'Could not generate payment link.', 'error');
      }
    } finally {
      setBusyInvoiceId(null);
    }
  };

  const handleSyncStatus = async (invoice) => {
    if (busyInvoiceId) return;
    setBusyInvoiceId(invoice.id);
    try {
      const res = await billingApi.syncInvoiceStatus(invoice.id);
      if (res.success) {
        const isNowPaid = res.data?.status === 2;
        showToast(res.message || 'Checked Razorpay status.', isNowPaid ? 'success' : 'info');
        await fetchInvoices();
      } else {
        showToast(res.message || 'Failed to verify payment with Razorpay.', 'error');
      }
    } finally {
      setBusyInvoiceId(null);
    }
  };

  const handleCopyLink = (url, invoiceNumber) => {
    if (!url) return;
    navigator.clipboard
      .writeText(url)
      .then(() => showToast(`Copied Razorpay link for ${invoiceNumber}.`))
      .catch(() => showToast(`Link: ${url}`));
  };

  const handleOpenCreateModal = async () => {
    setShowCreateModal(true);
    setSelectedMemberId('');
    setSelectedPlanId('');
    setSelectedPurpose('2');
    setIsLoadingModalData(true);

    try {
      const [membersRes, plansRes] = await Promise.all([
        membersApi.getMembers({ pageNumber: 1, pageSize: 100, sortBy: 'Name', sortOrder: 'asc' }),
        billingApi.getPlans({ isActive: true, pageNumber: 1, pageSize: 100, sortBy: 'Name', sortOrder: 'asc' })
      ]);

      const loadedMembers = membersRes.success && membersRes.data ? membersRes.data.items || [] : [];
      const loadedPlans = plansRes.success && plansRes.data ? plansRes.data.items || [] : [];

      setModalMembers(loadedMembers);
      setModalPlans(loadedPlans);
      if (loadedMembers.length > 0) setSelectedMemberId(loadedMembers[0].id);
      if (loadedPlans.length > 0) setSelectedPlanId(loadedPlans[0].id);
    } catch {
      showToast('Failed to load members or active plans.', 'error');
    } finally {
      setIsLoadingModalData(false);
    }
  };

  const handleCreatePaymentLink = async (e) => {
    e.preventDefault();
    if (!selectedMemberId || !selectedPlanId || isCreatingLink) return;

    const chosenMember = modalMembers.find((m) => m.id === selectedMemberId);
    const fullName =
      chosenMember?.fullName ||
      `${chosenMember?.firstName || ''} ${chosenMember?.lastName || ''}`.trim() ||
      'Gym Member';

    setIsCreatingLink(true);
    try {
      const res = await billingApi.createOrResendPaymentLink({
        memberId: selectedMemberId,
        planId: selectedPlanId,
        purpose: Number(selectedPurpose),
        memberCode: chosenMember?.memberCode || '',
        memberFullName: fullName,
        memberEmail: chosenMember?.email || '',
        memberPhoneNumber: chosenMember?.phoneNumber || ''
      });

      if (res.success) {
        showToast(res.message || 'Invoice and Razorpay payment link created.');
        setShowCreateModal(false);
        await fetchInvoices();
      } else {
        showToast(res.message || 'Failed to create payment link.', 'error');
      }
    } finally {
      setIsCreatingLink(false);
    }
  };

  const renderStatusBadge = (invoice) => {
    if (invoice.status === 2) {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-600 text-white">
          <span className="w-1.5 h-1.5 rounded-full bg-white" />
          Paid
        </span>
      );
    }

    const isOverdue = invoice.status === 3 || (invoice.dueAtUtc && new Date(invoice.dueAtUtc) < new Date());
    if (isOverdue) {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-red-600 text-white">
          <span className="w-1.5 h-1.5 rounded-full bg-white" />
          {invoice.status === 3 ? 'Link Expired' : 'Overdue'}
        </span>
      );
    }

    if (invoice.paymentLinkUrl) {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-amber-500 text-white">
          <span className="w-1.5 h-1.5 rounded-full bg-white" />
          Link Sent
        </span>
      );
    }

    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-slate-600 text-white">
        <span className="w-1.5 h-1.5 rounded-full bg-white" />
        Pending Link
      </span>
    );
  };

  const startRecord = totalCount === 0 ? 0 : (pageNumber - 1) * pageSize + 1;
  const endRecord = Math.min(pageNumber * pageSize, totalCount);

  return (
    <div className="space-y-4">
      <nav className="flex items-center gap-1.5 text-xs text-slate-500">
        <Link to="/receptionist/dashboard" className="text-blue-600 hover:underline no-underline font-medium">
          Dashboard
        </Link>
        <span>›</span>
        <span className="text-slate-700 font-medium">{isAllMode ? 'All Payments' : 'Due Payments'}</span>
      </nav>

      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-lg font-bold text-slate-900 tracking-tight">
            {isAllMode ? 'All Member Invoices & Payments' : 'Pending Payment Links'}
          </h1>
          <p className="text-xs text-slate-500 mt-0.5">
            {isAllMode
              ? 'Track Razorpay payment links, verify captures, and review paid receipts.'
              : 'Send or resend Razorpay payment links and verify pending member payments.'}
          </p>
        </div>

        <div className="flex items-center gap-2 self-start sm:self-auto">
          <button
            type="button"
            onClick={handleOpenCreateModal}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold text-white bg-zinc-900 hover:bg-zinc-800 rounded-lg transition border-none cursor-pointer"
          >
            <span>+ New Payment Link</span>
          </button>
          <Link
            to="/receptionist/customers"
            className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-300 hover:bg-slate-50 rounded-lg transition no-underline"
          >
            <span>View Member Directory</span>
          </Link>
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Total Pending Dues
          </div>
          <div className="mt-1.5 text-xl font-bold text-slate-900 tabular-nums">
            ₹{Number(summary.totalPendingAmount || 0).toLocaleString('en-IN')}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">{summary.pendingCount || 0} open invoices</div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Overdue / Expired Links
          </div>
          <div className="mt-1.5 text-xl font-bold text-red-600 tabular-nums">
            {summary.overdueCount || 0}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">Requires link resend</div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Verified Collections
          </div>
          <div className="mt-1.5 text-xl font-bold text-emerald-700 tabular-nums">
            ₹{Number(summary.totalCollectedAmount || 0).toLocaleString('en-IN')}
          </div>
          <div className="text-[11px] text-slate-500 mt-0.5">{summary.paidCount || 0} paid invoices</div>
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        <div className="p-3.5 border-b border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3 bg-slate-50/50">
          <div className="flex items-center gap-1.5 flex-wrap">
            {tabs.map((tab) => {
              const active = activeTab === tab.id;
              return (
                <button
                  key={tab.id}
                  type="button"
                  onClick={() => {
                    setActiveTab(tab.id);
                    setPageNumber(1);
                  }}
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

          <div className="relative w-full lg:w-72">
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
              placeholder="Search invoice, member, phone..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="w-full pl-8 pr-3 py-1.5 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 placeholder:text-slate-400 focus:outline-none focus:border-zinc-900"
            />
          </div>
        </div>

        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs border-collapse">
            <thead>
              <tr className="border-b border-slate-200 bg-slate-50 text-slate-500 font-semibold uppercase text-[11px] tracking-wider">
                <th className="py-2.5 px-4">Member</th>
                <th className="py-2.5 px-4">Invoice / Plan</th>
                <th className="py-2.5 px-4">Due / Paid Date</th>
                <th className="py-2.5 px-4">Amount</th>
                <th className="py-2.5 px-4">Status</th>
                <th className="py-2.5 px-4 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={6} className="py-10 text-center text-slate-500">
                    Loading invoices...
                  </td>
                </tr>
              ) : invoices.length === 0 ? (
                <tr>
                  <td colSpan={6} className="py-10 text-center text-slate-500">
                    No matching invoice records found.
                  </td>
                </tr>
              ) : (
                invoices.map((invoice) => {
                  const fullName = invoice.memberFullName || 'Member';
                  const initials = getInitials('', '', fullName) || 'M';
                  const isPaid = invoice.status === 2;
                  const isBusy = busyInvoiceId === invoice.id;

                  return (
                    <tr key={invoice.id} className="hover:bg-slate-50/80 transition-colors">
                      <td className="py-3 px-4">
                        <div className="flex items-center gap-3">
                          <div className="w-8 h-8 rounded-md bg-slate-100 border border-slate-200 text-slate-700 font-semibold text-[11px] flex items-center justify-center shrink-0">
                            {initials}
                          </div>
                          <div>
                            <div className="font-semibold text-slate-900 leading-tight">{fullName}</div>
                            <div className="text-[11px] text-slate-500 mt-0.5">
                              <span className="font-mono">{invoice.memberCode}</span>
                              {invoice.memberPhoneNumber ? ` • ${invoice.memberPhoneNumber}` : ''}
                            </div>
                          </div>
                        </div>
                      </td>

                      <td className="py-3 px-4">
                        <div className="font-medium text-slate-900">{invoice.planName}</div>
                        <div className="text-[11px] text-slate-500 font-mono">{invoice.invoiceNumber}</div>
                      </td>

                      <td className="py-3 px-4 text-slate-700 tabular-nums">
                        {isPaid ? formatDate(invoice.paidAtUtc) : formatDate(invoice.dueAtUtc)}
                      </td>

                      <td className="py-3 px-4 font-semibold text-slate-900 tabular-nums">
                        ₹{Number(invoice.totalAmount || 0).toLocaleString('en-IN')}
                      </td>

                      <td className="py-3 px-4">{renderStatusBadge(invoice)}</td>

                      <td className="py-3 px-4 text-right">
                        {isPaid ? (
                          <div className="text-[11px] text-slate-500 font-mono">
                            {invoice.razorpayPaymentId || 'Verified'}
                          </div>
                        ) : (
                          <div className="inline-flex items-center justify-end gap-1.5 flex-wrap">
                            {invoice.paymentLinkUrl && (
                              <button
                                type="button"
                                disabled={isBusy}
                                onClick={() => handleCopyLink(invoice.paymentLinkUrl, invoice.invoiceNumber)}
                                className="px-2 py-1 text-[11px] font-medium text-slate-700 bg-white border border-slate-300 hover:bg-slate-50 rounded-md transition cursor-pointer disabled:opacity-50"
                              >
                                Copy Link
                              </button>
                            )}
                            {invoice.razorpayPaymentLinkId && (
                              <button
                                type="button"
                                disabled={isBusy}
                                onClick={() => handleSyncStatus(invoice)}
                                className="px-2 py-1 text-[11px] font-medium text-blue-700 bg-blue-50 border border-blue-200 hover:bg-blue-100 rounded-md transition cursor-pointer disabled:opacity-50"
                              >
                                {isBusy ? 'Checking...' : 'Verify'}
                              </button>
                            )}
                            <button
                              type="button"
                              disabled={isBusy}
                              onClick={() => handleResendLink(invoice)}
                              className="px-2.5 py-1 text-[11px] font-semibold text-white bg-zinc-900 hover:bg-zinc-800 rounded-md transition border-none cursor-pointer disabled:opacity-50"
                            >
                              {isBusy ? 'Sending...' : invoice.paymentLinkUrl ? 'Resend Link' : 'Send Link'}
                            </button>
                          </div>
                        )}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>

        <div className="px-4 py-3 border-t border-slate-200 bg-slate-50/50 flex items-center justify-between text-xs text-slate-600">
          <div>
            Showing <span className="font-semibold text-slate-900">{startRecord}</span> to{' '}
            <span className="font-semibold text-slate-900">{endRecord}</span> of{' '}
            <span className="font-semibold text-slate-900">{totalCount}</span> invoices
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

      {showCreateModal && (
        <div className="fixed inset-0 z-50 bg-slate-900/40 flex items-center justify-center p-4">
          <div className="bg-white border border-slate-200 rounded-xl shadow-lg w-full max-w-md p-5 space-y-4">
            <div className="flex items-center justify-between">
              <div>
                <h2 className="text-sm font-bold text-slate-900">Create Razorpay Payment Link</h2>
                <p className="text-xs text-slate-500 mt-0.5">
                  Issue a renewal or manual invoice link for an existing member.
                </p>
              </div>
              <button
                type="button"
                onClick={() => setShowCreateModal(false)}
                className="text-slate-400 hover:text-slate-700 bg-transparent border-none text-base cursor-pointer"
              >
                ✕
              </button>
            </div>

            {isLoadingModalData ? (
              <div className="py-8 text-center text-xs text-slate-500">Loading members and active plans...</div>
            ) : (
              <form onSubmit={handleCreatePaymentLink} className="space-y-3.5">
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Member</label>
                  <select
                    value={selectedMemberId}
                    onChange={(e) => setSelectedMemberId(e.target.value)}
                    required
                    className="w-full px-3 py-2 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 focus:outline-none focus:border-zinc-900"
                  >
                    {modalMembers.length === 0 ? (
                      <option value="">No members found</option>
                    ) : (
                      modalMembers.map((m) => {
                        const name = m.fullName || `${m.firstName || ''} ${m.lastName || ''}`.trim() || 'Member';
                        return (
                          <option key={m.id} value={m.id}>
                            {name} ({m.memberCode})
                          </option>
                        );
                      })
                    )}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Membership Plan</label>
                  <select
                    value={selectedPlanId}
                    onChange={(e) => setSelectedPlanId(e.target.value)}
                    required
                    className="w-full px-3 py-2 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 focus:outline-none focus:border-zinc-900"
                  >
                    {modalPlans.length === 0 ? (
                      <option value="">No active plans found</option>
                    ) : (
                      modalPlans.map((p) => (
                        <option key={p.id} value={p.id}>
                          {p.name} — ₹{Number(p.price || 0).toLocaleString('en-IN')} ({p.durationValue} {p.durationUnitName})
                        </option>
                      ))
                    )}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Purpose</label>
                  <select
                    value={selectedPurpose}
                    onChange={(e) => setSelectedPurpose(e.target.value)}
                    className="w-full px-3 py-2 text-xs bg-white border border-slate-300 rounded-lg text-slate-900 focus:outline-none focus:border-zinc-900"
                  >
                    <option value="2">Membership Renewal</option>
                    <option value="3">Manual Plan Charge</option>
                  </select>
                </div>

                <div className="flex items-center justify-end gap-2 pt-2">
                  <button
                    type="button"
                    disabled={isCreatingLink}
                    onClick={() => setShowCreateModal(false)}
                    className="px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-300 rounded-lg hover:bg-slate-50 cursor-pointer"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    disabled={isCreatingLink || !selectedMemberId || !selectedPlanId}
                    className="px-3.5 py-1.5 text-xs font-semibold text-white bg-zinc-900 hover:bg-zinc-800 rounded-lg border-none cursor-pointer disabled:opacity-50"
                  >
                    {isCreatingLink ? 'Creating Link...' : 'Generate & Send Link'}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}
    </div>
  );
};

export default DuePayments;
