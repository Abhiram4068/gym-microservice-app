import React, { useState, useEffect, useCallback, useMemo } from 'react';
import { Link } from 'react-router-dom';
import { membersApi } from '../../api/members';
import { useToast } from '../../components/common/useToast';
import { getInitials } from '../../utils/initials';

const ALL_PAYMENT_TABS = [
  { id: 'all', label: 'All Payments' },
  { id: 'overdue', label: 'Overdue' },
  { id: 'due_soon', label: 'Due Soon' },
  { id: 'paid', label: 'Paid' }
];

const DUE_PAYMENT_TABS = [
  { id: 'all', label: 'All Dues' },
  { id: 'overdue', label: 'Overdue' },
  { id: 'due_soon', label: 'Due Soon' }
];

const PLAN_OPTIONS = [
  { name: 'Monthly Standard', amount: 1500 },
  { name: 'Quarterly Pro', amount: 4000 },
  { name: 'Annual Membership', amount: 12000 }
];

const deriveDueRecord = (member, index, paidIds) => {
  const plan = PLAN_OPTIONS[index % PLAN_OPTIONS.length];
  const baseDate = member.joiningDate ? new Date(member.joiningDate) : new Date(member.createdAt || Date.now());
  const dueDate = new Date(baseDate);
  dueDate.setDate(dueDate.getDate() + 30);

  const now = new Date();
  const diffDays = Math.ceil((dueDate - now) / (1000 * 60 * 60 * 24));

  let paymentStatus = 'due_soon';
  if (paidIds.has(member.id)) {
    paymentStatus = 'paid';
  } else if (diffDays < 0) {
    paymentStatus = 'overdue';
  }

  return {
    ...member,
    planName: plan.name,
    amountDue: paymentStatus === 'paid' ? 0 : plan.amount,
    dueDateFormatted: Number.isNaN(dueDate.getTime())
      ? '—'
      : dueDate.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' }),
    daysDelta: diffDays,
    paymentStatus
  };
};

const DuePayments = ({ pageMode = 'due' }) => {
  const { showToast } = useToast();
  const isAllMode = pageMode === 'all';
  const tabs = isAllMode ? ALL_PAYMENT_TABS : DUE_PAYMENT_TABS;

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
  const [statusTab, setStatusTab] = useState('all');
  const [paidMemberIds, setPaidMemberIds] = useState(() => new Set());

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
        sortBy: 'CreatedAt',
        sortOrder: 'desc',
        pageNumber,
        pageSize
      };

      if (debouncedSearch) {
        params.search = debouncedSearch;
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
      showToast('Failed to load customer payment records.', 'error');
    } finally {
      setIsLoading(false);
    }
  }, [pageNumber, pageSize, debouncedSearch, showToast]);

  useEffect(() => {
    fetchMembers();
  }, [fetchMembers]);

  const paymentRecords = useMemo(
    () => members.map((m, idx) => deriveDueRecord(m, idx, paidMemberIds)),
    [members, paidMemberIds]
  );

  const filteredRecords = useMemo(() => {
    const baseRecords = isAllMode
      ? paymentRecords
      : paymentRecords.filter((r) => r.paymentStatus !== 'paid');
    if (statusTab === 'all') return baseRecords;
    return baseRecords.filter((r) => r.paymentStatus === statusTab);
  }, [paymentRecords, statusTab, isAllMode]);

  const summary = useMemo(() => {
    const overdueList = paymentRecords.filter((r) => r.paymentStatus === 'overdue');
    const dueSoonList = paymentRecords.filter((r) => r.paymentStatus === 'due_soon');
    const totalPendingAmount = paymentRecords.reduce((sum, r) => sum + r.amountDue, 0);
    return {
      totalPendingAmount,
      overdueCount: overdueList.length,
      dueSoonCount: dueSoonList.length,
      paidCount: paidMemberIds.size
    };
  }, [paymentRecords, paidMemberIds]);

  const handleMarkPaid = (record) => {
    const fullName = record.fullName || `${record.firstName || ''} ${record.lastName || ''}`.trim() || 'Member';
    setPaidMemberIds((prev) => {
      const next = new Set(prev);
      next.add(record.id);
      return next;
    });
    showToast(`Recorded ₹${record.amountDue.toLocaleString('en-IN')} payment for ${fullName}.`);
  };

  const renderPaymentStatus = (record) => {
    if (record.paymentStatus === 'paid') {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-600 text-white">
          <span className="w-1.5 h-1.5 rounded-full bg-white" />
          Paid
        </span>
      );
    }
    if (record.paymentStatus === 'overdue') {
      return (
        <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-red-600 text-white">
          <span className="w-1.5 h-1.5 rounded-full bg-white" />
          Overdue ({Math.abs(record.daysDelta)}d)
        </span>
      );
    }
    return (
      <span className="inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-amber-500 text-white">
        <span className="w-1.5 h-1.5 rounded-full bg-white" />
        Due Soon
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
        <span className="text-slate-700 font-medium">{isAllMode ? 'All Payments' : 'Due Payments'}</span>
      </nav>

      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-lg font-bold text-slate-900 tracking-tight">
            {isAllMode ? 'All Customer Payments' : 'Customer Due Payments'}
          </h1>
          <p className="text-xs text-slate-500 mt-0.5">
            {isAllMode
              ? 'View all customer payment records, pending dues, and completed collections.'
              : 'Track overdue balances, upcoming renewals, and collect front-desk payments.'}
          </p>
        </div>

        <Link
          to="/receptionist/customers"
          className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium text-slate-700 bg-white border border-slate-300 hover:bg-slate-50 rounded-lg transition no-underline self-start sm:self-auto"
        >
          <span>View Member Directory</span>
        </Link>
      </div>

      {/* Summary Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Total Pending Dues (Page)
          </div>
          <div className="mt-1.5 text-xl font-bold text-slate-900 tabular-nums">
            ₹{summary.totalPendingAmount.toLocaleString('en-IN')}
          </div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Overdue Customers
          </div>
          <div className="mt-1.5 text-xl font-bold text-red-600 tabular-nums">
            {summary.overdueCount}
          </div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-4">
          <div className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">
            Due Soon / Collected
          </div>
          <div className="mt-1.5 text-xl font-bold text-slate-900 tabular-nums">
            {summary.dueSoonCount} <span className="text-xs font-medium text-emerald-600">({summary.paidCount} paid)</span>
          </div>
        </div>
      </div>

      {/* Table Card */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        <div className="p-3.5 border-b border-slate-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3 bg-slate-50/50">
          <div className="flex items-center gap-1.5 flex-wrap">
            {tabs.map((tab) => {
              const active = statusTab === tab.id;
              return (
                <button
                  key={tab.id}
                  type="button"
                  onClick={() => setStatusTab(tab.id)}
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
              placeholder="Search customer name, code, phone..."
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
                <th className="py-2.5 px-4">Customer</th>
                <th className="py-2.5 px-4">Contact</th>
                <th className="py-2.5 px-4">Plan</th>
                <th className="py-2.5 px-4">Due Date</th>
                <th className="py-2.5 px-4">Amount Due</th>
                <th className="py-2.5 px-4">Status</th>
                <th className="py-2.5 px-4 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={7} className="py-10 text-center text-slate-500">
                    Loading due payments...
                  </td>
                </tr>
              ) : filteredRecords.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-10 text-center text-slate-500">
                    No matching due payment records found.
                  </td>
                </tr>
              ) : (
                filteredRecords.map((record) => {
                  const fullName =
                    record.fullName || `${record.firstName || ''} ${record.lastName || ''}`.trim() || 'Member';
                  const initials = getInitials(record.firstName, record.lastName, fullName) || 'M';
                  const isPaid = record.paymentStatus === 'paid';

                  return (
                    <tr key={record.id} className="hover:bg-slate-50/80 transition-colors">
                      <td className="py-3 px-4">
                        <div className="flex items-center gap-3">
                          <div className="w-8 h-8 rounded-md bg-slate-100 border border-slate-200 text-slate-700 font-semibold text-[11px] flex items-center justify-center shrink-0">
                            {initials}
                          </div>
                          <div>
                            <div className="font-semibold text-slate-900 leading-tight">{fullName}</div>
                            <div className="text-[11px] text-slate-500 mt-0.5 font-mono">{record.memberCode}</div>
                          </div>
                        </div>
                      </td>

                      <td className="py-3 px-4">
                        <div className="text-slate-800 font-medium tabular-nums">{record.phoneNumber || '—'}</div>
                        <div className="text-[11px] text-slate-500">{record.email || '—'}</div>
                      </td>

                      <td className="py-3 px-4 text-slate-700 font-medium">{record.planName}</td>

                      <td className="py-3 px-4 text-slate-700 tabular-nums">{record.dueDateFormatted}</td>

                      <td className="py-3 px-4 font-semibold text-slate-900 tabular-nums">
                        ₹{record.amountDue.toLocaleString('en-IN')}
                      </td>

                      <td className="py-3 px-4">{renderPaymentStatus(record)}</td>

                      <td className="py-3 px-4 text-right">
                        {isPaid ? (
                          <span className="text-[11px] font-medium text-emerald-600">Collected</span>
                        ) : (
                          <button
                            type="button"
                            onClick={() => handleMarkPaid(record)}
                            className="px-2.5 py-1 text-[11px] font-semibold text-white bg-zinc-900 hover:bg-zinc-800 rounded-md transition border-none cursor-pointer"
                          >
                            Mark Paid
                          </button>
                        )}
                      </td>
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
            <span className="font-semibold text-slate-900">{totalCount}</span> customers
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

export default DuePayments;
