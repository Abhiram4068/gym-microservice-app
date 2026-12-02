import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getUserData } from '../../utils/tokenStorage';
import { userApi } from '../../api/user';
import { membersApi } from '../../api/members';

const SAMPLE_EXPIRING_MEMBERSHIPS = [
  {
    id: 'MBR-1042',
    name: 'Arjun Menon',
    phone: '+91 98450 11234',
    plan: 'Quarterly Strength',
    expiresLabel: 'Today',
    amount: '₹4,500',
    urgency: 'today'
  },
  {
    id: 'MBR-1019',
    name: 'Sneha Kulkarni',
    phone: '+91 99001 44512',
    plan: 'Annual All-Access',
    expiresLabel: 'In 2 days',
    amount: '₹12,000',
    urgency: 'soon'
  },
  {
    id: 'MBR-1088',
    name: 'Rohan Deshmukh',
    phone: '+91 97654 33109',
    plan: 'Monthly Standard',
    expiresLabel: '2 days overdue',
    amount: '₹1,800',
    urgency: 'overdue'
  },
  {
    id: 'MBR-1064',
    name: 'Kavya Nair',
    phone: '+91 98204 77821',
    plan: 'Quarterly Strength',
    expiresLabel: 'In 5 days',
    amount: '₹4,500',
    urgency: 'upcoming'
  }
];

const SAMPLE_PLAN_REVENUE = [
  { name: 'Annual All-Access', members: 34, revenue: '₹72,000', share: 48, barClass: 'bg-zinc-900' },
  { name: 'Quarterly Strength', members: 26, revenue: '₹46,500', share: 31, barClass: 'bg-zinc-600' },
  { name: 'Monthly Standard', members: 19, revenue: '₹30,000', share: 21, barClass: 'bg-zinc-400' }
];

const MEMBER_STATUS_STYLES = {
  1: { label: 'Pending', classes: 'bg-amber-50 text-amber-800 border-amber-200' },
  2: { label: 'Active', classes: 'bg-emerald-50 text-emerald-700 border-emerald-200' },
  3: { label: 'Inactive', classes: 'bg-zinc-100 text-zinc-600 border-zinc-200' },
  4: { label: 'Suspended', classes: 'bg-red-50 text-red-700 border-red-200' }
};

const RENEWAL_BADGE_STYLES = {
  overdue: 'bg-red-50 text-red-700 border-red-200',
  today: 'bg-amber-50 text-amber-800 border-amber-200',
  soon: 'bg-amber-50/70 text-amber-700 border-amber-200',
  upcoming: 'bg-zinc-100 text-zinc-700 border-zinc-200'
};

const GymOwnerDashboard = () => {
  const user = getUserData();

  const [receptionists, setReceptionists] = useState([]);
  const [recentMembers, setRecentMembers] = useState([]);
  const [totalMembers, setTotalMembers] = useState(0);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let isMounted = true;

    const loadOverview = async () => {
      const [staffRes, membersRes] = await Promise.allSettled([
        userApi.getReceptionists(),
        membersApi.getMembers({
          pageNumber: 1,
          pageSize: 5,
          sortBy: 'CreatedAt',
          sortOrder: 'desc'
        })
      ]);

      if (!isMounted) return;

      if (staffRes.status === 'fulfilled' && staffRes.value?.success) {
        setReceptionists(staffRes.value.data || []);
      }

      if (membersRes.status === 'fulfilled' && membersRes.value?.success && membersRes.value.data) {
        setRecentMembers(membersRes.value.data.items || []);
        setTotalMembers(membersRes.value.data.totalCount ?? 0);
      }

      setIsLoading(false);
    };

    loadOverview();

    return () => {
      isMounted = false;
    };
  }, []);

  const activeStaffCount = receptionists.filter((r) => r.status === 1).length;
  const formattedDate = new Date().toLocaleDateString('en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: 'numeric'
  });

  const formatShortDate = (isoDate) => {
    if (!isoDate) return '—';
    const parsed = new Date(isoDate);
    if (Number.isNaN(parsed.getTime())) return '—';
    return parsed.toLocaleDateString('en-US', { month: 'short', day: 'numeric' });
  };

  return (
    <div className="max-w-6xl mx-auto space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-5 border-b border-zinc-200">
        <div>
          <div className="flex items-center gap-2.5">
            <h1 className="text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900">
              {user?.gymName || 'Facility Overview'}
            </h1>
            <span className="text-xs text-zinc-400 hidden sm:inline">•</span>
            <span className="text-xs font-medium text-zinc-500 hidden sm:inline">
              {formattedDate}
            </span>
          </div>
          <p className="text-xs sm:text-sm text-zinc-500 mt-1">
            Daily revenue, upcoming renewals, member signups, and front-desk coverage.
          </p>
        </div>

        <div className="flex flex-col sm:flex-row items-stretch sm:items-center gap-2.5 shrink-0">
          <Link
            to="/owner/receptionists"
            className="inline-flex items-center justify-center h-10 sm:h-9 px-3.5 rounded-md border border-zinc-300 bg-white hover:bg-stone-50 text-zinc-800 text-xs font-medium transition-colors no-underline"
          >
            Manage Staff
          </Link>
          <Link
            to="/owner/receptionists/add"
            className="inline-flex items-center justify-center gap-1.5 h-10 sm:h-9 px-3.5 rounded-md bg-zinc-900 hover:bg-zinc-800 active:bg-zinc-950 text-white text-xs font-medium transition-colors no-underline"
          >
            <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.2" d="M12 4v16m8-8H4" />
            </svg>
            <span>Add Receptionist</span>
          </Link>
        </div>
      </div>

      {/* Executive KPI Strip */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-3.5 sm:gap-4">
        <div className="bg-white border border-zinc-200 rounded-xl p-4 sm:p-5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-medium text-zinc-500">Revenue (MTD)</span>
            <span className="text-[11px] font-medium text-emerald-700 bg-emerald-50 border border-emerald-200 px-1.5 py-0.5 rounded">
              +12.4%
            </span>
          </div>
          <div className="mt-2.5 text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900 tabular-nums">
            ₹1,48,500
          </div>
          <div className="mt-1 text-[11px] text-zinc-500">
            ₹1,32,000 collected · ₹16,500 pending
          </div>
        </div>

        <div className="bg-white border border-zinc-200 rounded-xl p-4 sm:p-5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-medium text-zinc-500">Registered Members</span>
            <span className="text-[11px] font-medium text-zinc-500">Live</span>
          </div>
          <div className="mt-2.5 text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900 tabular-nums">
            {isLoading ? '—' : totalMembers}
          </div>
          <div className="mt-1 text-[11px] text-zinc-500">
            {isLoading
              ? 'Loading member directory...'
              : `${recentMembers.length} shown in recent activity`}
          </div>
        </div>

        <div className="bg-white border border-zinc-200 rounded-xl p-4 sm:p-5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-medium text-zinc-500">Renewals Due (7d)</span>
            <span className="text-[11px] font-medium text-amber-800 bg-amber-50 border border-amber-200 px-1.5 py-0.5 rounded">
              Action
            </span>
          </div>
          <div className="mt-2.5 text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900 tabular-nums">
            {SAMPLE_EXPIRING_MEMBERSHIPS.length}
          </div>
          <div className="mt-1 text-[11px] text-zinc-500 tabular-nums">
            ₹22,800 potential renewal value
          </div>
        </div>

        <div className="bg-white border border-zinc-200 rounded-xl p-4 sm:p-5">
          <div className="flex items-center justify-between gap-2">
            <span className="text-xs font-medium text-zinc-500">Front-Desk Staff</span>
            <span className="text-[11px] font-medium text-zinc-500">Live</span>
          </div>
          <div className="mt-2.5 text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900 tabular-nums">
            {isLoading ? '—' : receptionists.length}
          </div>
          <div className="mt-1 text-[11px] text-zinc-500">
            {isLoading
              ? 'Checking staff accounts...'
              : `${activeStaffCount} active · ${receptionists.length - activeStaffCount} inactive`}
          </div>
        </div>
      </div>

      {/* Main Operational Grid */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-5 items-start">
        {/* Left 2 Columns: Tables */}
        <div className="lg:col-span-2 space-y-5">
          {/* Expiring Memberships & Due Renewals */}
          <section className="bg-white border border-zinc-200 rounded-xl overflow-hidden">
            <div className="px-5 py-4 border-b border-zinc-200 flex flex-wrap items-center justify-between gap-2">
              <div>
                <h2 className="text-sm font-semibold text-zinc-900">
                  Expiring Memberships &amp; Renewals
                </h2>
                <p className="text-xs text-zinc-500 mt-0.5">
                  Members due for renewal in the next 7 days
                </p>
              </div>
              <span className="text-[11px] font-medium text-zinc-500 bg-stone-100 border border-zinc-200 px-2 py-0.5 rounded">
                Billing preview
              </span>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse">
                <thead>
                  <tr className="border-b border-zinc-200 bg-stone-50/70 text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
                    <th className="py-2.5 px-5">Member</th>
                    <th className="py-2.5 px-4">Plan</th>
                    <th className="py-2.5 px-4">Due</th>
                    <th className="py-2.5 px-4 text-right">Amount</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-zinc-100 text-xs">
                  {SAMPLE_EXPIRING_MEMBERSHIPS.map((item) => (
                    <tr key={item.id} className="hover:bg-stone-50/60 transition-colors">
                      <td className="py-3 px-5">
                        <div className="font-medium text-zinc-900">{item.name}</div>
                        <div className="text-[11px] text-zinc-500 mt-0.5 tabular-nums">
                          {item.id} · {item.phone}
                        </div>
                      </td>
                      <td className="py-3 px-4 text-zinc-600 whitespace-nowrap">
                        {item.plan}
                      </td>
                      <td className="py-3 px-4 whitespace-nowrap">
                        <span
                          className={`inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-medium border ${
                            RENEWAL_BADGE_STYLES[item.urgency]
                          }`}
                        >
                          {item.expiresLabel}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-right font-medium text-zinc-900 tabular-nums whitespace-nowrap">
                        {item.amount}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          {/* Recent Member Registrations (Live from Members API) */}
          <section className="bg-white border border-zinc-200 rounded-xl overflow-hidden">
            <div className="px-5 py-4 border-b border-zinc-200 flex items-center justify-between gap-2">
              <div>
                <h2 className="text-sm font-semibold text-zinc-900">
                  Recent Member Registrations
                </h2>
                <p className="text-xs text-zinc-500 mt-0.5">
                  Latest profiles created by your front desk
                </p>
              </div>
              <span className="text-[11px] font-medium text-zinc-500 tabular-nums">
                {totalMembers} total
              </span>
            </div>

            {isLoading ? (
              <div className="p-5 space-y-3">
                {[1, 2, 3].map((row) => (
                  <div key={row} className="h-10 rounded-md bg-stone-100 animate-pulse" />
                ))}
              </div>
            ) : recentMembers.length === 0 ? (
              <div className="px-5 py-8 text-center">
                <p className="text-xs font-medium text-zinc-700">
                  No members registered yet
                </p>
                <p className="text-xs text-zinc-500 mt-1">
                  Once receptionists register members, recent signups will appear here.
                </p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse">
                  <thead>
                    <tr className="border-b border-zinc-200 bg-stone-50/70 text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
                      <th className="py-2.5 px-5">Member</th>
                      <th className="py-2.5 px-4">Contact</th>
                      <th className="py-2.5 px-4">Joined</th>
                      <th className="py-2.5 px-4 text-right">Status</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-zinc-100 text-xs">
                    {recentMembers.map((member) => {
                      const statusMeta = MEMBER_STATUS_STYLES[member.status] || {
                        label: member.statusName || 'Pending',
                        classes: 'bg-zinc-100 text-zinc-700 border-zinc-200'
                      };

                      return (
                        <tr key={member.id} className="hover:bg-stone-50/60 transition-colors">
                          <td className="py-3 px-5">
                            <div className="font-medium text-zinc-900">
                              {member.fullName || `${member.firstName} ${member.lastName}`}
                            </div>
                            <div className="text-[11px] text-zinc-500 font-mono mt-0.5">
                              {member.memberCode}
                            </div>
                          </td>
                          <td className="py-3 px-4 text-zinc-600">
                            <div className="truncate max-w-[180px]">{member.email}</div>
                            <div className="text-[11px] text-zinc-500 tabular-nums">
                              {member.phoneNumber}
                            </div>
                          </td>
                          <td className="py-3 px-4 text-zinc-600 whitespace-nowrap tabular-nums">
                            {formatShortDate(member.joiningDate || member.createdAt)}
                          </td>
                          <td className="py-3 px-4 text-right whitespace-nowrap">
                            <span
                              className={`inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-medium border ${statusMeta.classes}`}
                            >
                              {statusMeta.label}
                            </span>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </div>

        {/* Right Column: Plan Breakdown + Front-Desk Staff */}
        <div className="space-y-5">
          {/* Revenue by Membership Plan */}
          <section className="bg-white border border-zinc-200 rounded-xl p-5 space-y-4">
            <div className="flex items-center justify-between gap-2">
              <div>
                <h2 className="text-sm font-semibold text-zinc-900">
                  Revenue by Plan
                </h2>
                <p className="text-xs text-zinc-500 mt-0.5">
                  Monthly collection split
                </p>
              </div>
              <span className="text-[11px] font-medium text-zinc-500 bg-stone-100 border border-zinc-200 px-2 py-0.5 rounded">
                Preview
              </span>
            </div>

            <div className="space-y-3.5">
              {SAMPLE_PLAN_REVENUE.map((plan) => (
                <div key={plan.name} className="space-y-1.5">
                  <div className="flex items-center justify-between text-xs">
                    <span className="font-medium text-zinc-800">{plan.name}</span>
                    <span className="font-semibold text-zinc-900 tabular-nums">
                      {plan.revenue}
                    </span>
                  </div>
                  <div className="h-2 w-full rounded-full bg-stone-100 overflow-hidden">
                    <div
                      className={`h-full rounded-full ${plan.barClass}`}
                      style={{ width: `${plan.share}%` }}
                    />
                  </div>
                  <div className="flex items-center justify-between text-[11px] text-zinc-500 tabular-nums">
                    <span>{plan.members} active members</span>
                    <span>{plan.share}%</span>
                  </div>
                </div>
              ))}
            </div>
          </section>

          {/* Front-Desk Team (Live from Identity API) */}
          <section className="bg-white border border-zinc-200 rounded-xl overflow-hidden">
            <div className="px-5 py-4 border-b border-zinc-200 flex items-center justify-between gap-2">
              <div>
                <h2 className="text-sm font-semibold text-zinc-900">
                  Front-Desk Team
                </h2>
                <p className="text-xs text-zinc-500 mt-0.5">
                  Receptionists with portal access
                </p>
              </div>
              <Link
                to="/owner/receptionists"
                className="text-xs font-medium text-zinc-700 hover:text-zinc-900 underline underline-offset-2 no-underline hover:underline"
              >
                View all
              </Link>
            </div>

            {isLoading ? (
              <div className="p-4 space-y-2.5">
                {[1, 2].map((row) => (
                  <div key={row} className="h-10 rounded-md bg-stone-100 animate-pulse" />
                ))}
              </div>
            ) : receptionists.length === 0 ? (
              <div className="p-5 text-center space-y-3">
                <p className="text-xs text-zinc-600">
                  No receptionists added yet.
                </p>
                <Link
                  to="/owner/receptionists/add"
                  className="inline-flex items-center justify-center h-9 px-3.5 rounded-md bg-zinc-900 hover:bg-zinc-800 text-white text-xs font-medium transition-colors no-underline"
                >
                  Add Receptionist
                </Link>
              </div>
            ) : (
              <ul className="divide-y divide-zinc-100">
                {receptionists.slice(0, 5).map((staff) => {
                  const isActive = staff.status === 1;
                  return (
                    <li key={staff.id} className="px-5 py-3 flex items-center justify-between gap-3">
                      <div className="min-w-0">
                        <div className="text-xs font-medium text-zinc-900 truncate">
                          {staff.firstName} {staff.lastName}
                        </div>
                        <div className="text-[11px] text-zinc-500 truncate">
                          {staff.email}
                        </div>
                      </div>
                      <span
                        className={`inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full text-[11px] font-medium border shrink-0 ${
                          isActive
                            ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                            : 'bg-zinc-100 text-zinc-600 border-zinc-200'
                        }`}
                      >
                        <span
                          className={`h-1.5 w-1.5 rounded-full ${
                            isActive ? 'bg-emerald-600' : 'bg-zinc-400'
                          }`}
                          aria-hidden="true"
                        />
                        {isActive ? 'Active' : 'Inactive'}
                      </span>
                    </li>
                  );
                })}
              </ul>
            )}
          </section>
        </div>
      </div>
    </div>
  );
};

export default GymOwnerDashboard;
