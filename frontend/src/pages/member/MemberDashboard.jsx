import { Link } from 'react-router-dom';
import { getUserData } from '../../utils/tokenStorage';

const MemberDashboard = () => {
  const user = getUserData();

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm">
        <h2 className="text-xl font-bold text-slate-900">
          Welcome, {user?.firstName || 'Member'}
        </h2>
        <p className="text-sm text-slate-500 mt-1">
          You are signed in to {user?.gymName || 'your gym'} as a registered member.
        </p>

        <dl className="mt-6 grid grid-cols-1 sm:grid-cols-2 gap-4 text-sm">
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-100">
            <dt className="text-xs font-medium text-slate-500">Email</dt>
            <dd className="mt-1 font-semibold text-slate-900">{user?.email || '—'}</dd>
          </div>
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-100">
            <dt className="text-xs font-medium text-slate-500">Member ID</dt>
            <dd className="mt-1 font-mono text-xs text-slate-800">{user?.memberId || '—'}</dd>
          </div>
        </dl>
      </div>

      <div className="bg-white border border-slate-200 rounded-2xl p-6 shadow-sm flex items-center justify-between">
        <div>
          <h3 className="text-sm font-semibold text-slate-900">Membership & Payments</h3>
          <p className="text-xs text-slate-500 mt-1">
            Plan selection, active membership status, and payment receipts will appear here once Billing is connected.
          </p>
        </div>
        <Link
          to="/member/change-password"
          className="px-4 py-2 text-xs font-semibold text-blue-600 bg-blue-50 hover:bg-blue-100 rounded-lg transition-colors shrink-0"
        >
          Update Password
        </Link>
      </div>
    </div>
  );
};

export default MemberDashboard;
