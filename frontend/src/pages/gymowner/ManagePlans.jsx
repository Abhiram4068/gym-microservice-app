import { useState, useEffect, useCallback } from 'react';
import { billingApi } from '../../api/billing';
import { useToast } from '../../components/common/useToast';

const DURATION_UNITS = [
  { value: 1, label: 'Days', singular: 'Day' },
  { value: 2, label: 'Months', singular: 'Month' },
  { value: 3, label: 'Years', singular: 'Year' }
];

const formatDuration = (value, unit) => {
  const match = DURATION_UNITS.find((u) => u.value === Number(unit));
  const label = match ? (Number(value) === 1 ? match.singular : match.label) : 'Months';
  return `${value} ${label}`;
};

const formatInr = (amount) =>
  new Intl.NumberFormat('en-IN', {
    style: 'currency',
    currency: 'INR',
    maximumFractionDigits: 2
  }).format(Number(amount || 0));

const EMPTY_FORM = {
  name: '',
  description: '',
  perks: [],
  durationValue: '1',
  durationUnit: '2',
  price: '',
  isActive: true
};

const ManagePlans = () => {
  const { showToast } = useToast();

  const [plans, setPlans] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [statusFilter, setStatusFilter] = useState('all'); // 'all' | 'active' | 'inactive'
  const [sortConfig, setSortConfig] = useState('createdAt:desc');
  const [busyPlanId, setBusyPlanId] = useState(null);

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingPlan, setEditingPlan] = useState(null);
  const [formData, setFormData] = useState(EMPTY_FORM);
  const [perkInput, setPerkInput] = useState('');
  const [formErrors, setFormErrors] = useState({});
  const [isSaving, setIsSaving] = useState(false);

  const [deleteTarget, setDeleteTarget] = useState(null);

  const fetchPlans = useCallback(async () => {
    setIsLoading(true);
    try {
      const [sortBy, sortOrder] = sortConfig.split(':');
      const params = {
        pageNumber: 1,
        pageSize: 50,
        sortBy,
        sortOrder
      };
      if (searchTerm.trim()) params.search = searchTerm.trim();
      if (statusFilter === 'active') params.isActive = true;
      if (statusFilter === 'inactive') params.isActive = false;

      const res = await billingApi.getPlans(params);
      if (res.success && res.data) {
        setPlans(res.data.items || []);
        setTotalCount(res.data.totalCount ?? 0);
      } else {
        setPlans([]);
        setTotalCount(0);
        if (res.message) showToast(res.message, 'error');
      }
    } finally {
      setIsLoading(false);
    }
  }, [searchTerm, statusFilter, sortConfig, showToast]);

  useEffect(() => {
    const timer = setTimeout(() => {
      fetchPlans();
    }, 200);
    return () => clearTimeout(timer);
  }, [fetchPlans]);

  const openCreateModal = () => {
    setEditingPlan(null);
    setFormData(EMPTY_FORM);
    setPerkInput('');
    setFormErrors({});
    setIsModalOpen(true);
  };

  const openEditModal = (plan) => {
    setEditingPlan(plan);
    setFormData({
      name: plan.name || '',
      description: plan.description || '',
      perks: Array.isArray(plan.perks) ? [...plan.perks] : [],
      durationValue: String(plan.durationValue || 1),
      durationUnit: String(plan.durationUnit || 2),
      price: String(plan.price ?? ''),
      isActive: Boolean(plan.isActive)
    });
    setPerkInput('');
    setFormErrors({});
    setIsModalOpen(true);
  };

  const closeModal = () => {
    if (isSaving) return;
    setIsModalOpen(false);
    setEditingPlan(null);
    setPerkInput('');
    setFormErrors({});
  };

  const appendPerksFromText = (rawText) => {
    const candidates = rawText
      .split(/\r?\n/)
      .map((line) => line.replace(/^[-•*]\s*/, '').trim())
      .filter(Boolean);

    if (candidates.length === 0) return;

    const existingLower = new Set(formData.perks.map((p) => p.toLowerCase()));
    const nextPerks = [...formData.perks];

    for (const item of candidates) {
      if (nextPerks.length >= 15) {
        setFormErrors((prev) => ({ ...prev, perks: 'A plan can have at most 15 perks.' }));
        break;
      }
      if (item.length > 160) {
        setFormErrors((prev) => ({ ...prev, perks: 'Each perk must be 160 characters or less.' }));
        continue;
      }
      if (!existingLower.has(item.toLowerCase())) {
        existingLower.add(item.toLowerCase());
        nextPerks.push(item);
      }
    }

    setFormData((prev) => ({ ...prev, perks: nextPerks }));
    setPerkInput('');
    setFormErrors((prev) => ({ ...prev, perks: '' }));
  };

  const handleAddPerkClick = () => {
    if (!perkInput.trim()) return;
    appendPerksFromText(perkInput);
  };

  const handlePerkKeyDown = (e) => {
    if (e.key === 'Enter') {
      e.preventDefault();
      handleAddPerkClick();
    }
  };

  const handleRemovePerk = (indexToRemove) => {
    setFormData((prev) => ({
      ...prev,
      perks: prev.perks.filter((_, idx) => idx !== indexToRemove)
    }));
  };

  const validateForm = (resolvedPerks) => {
    const errs = {};
    const name = formData.name.trim();
    if (!name) {
      errs.name = 'Plan name is required.';
    } else if (name.length > 120) {
      errs.name = 'Plan name must not exceed 120 characters.';
    }

    if (formData.description.trim().length > 500) {
      errs.description = 'Tagline must not exceed 500 characters.';
    }

    if (resolvedPerks.length > 15) {
      errs.perks = 'A plan can have at most 15 perks.';
    } else if (resolvedPerks.some((p) => p.length > 160)) {
      errs.perks = 'Each perk must not exceed 160 characters.';
    }

    const duration = Number(formData.durationValue);
    if (!Number.isInteger(duration) || duration <= 0) {
      errs.durationValue = 'Enter a whole number greater than 0.';
    }

    const price = Number(formData.price);
    if (Number.isNaN(price) || price <= 0) {
      errs.price = 'Price must be greater than ₹0.';
    }

    return errs;
  };

  const handleSavePlan = async (e) => {
    e.preventDefault();

    // Auto-include any typed but un-added perk text so user input isn't lost on Save
    const resolvedPerks = [...formData.perks];
    if (perkInput.trim()) {
      const pendingItems = perkInput
        .split(/\r?\n/)
        .map((line) => line.replace(/^[-•*]\s*/, '').trim())
        .filter(Boolean);
      const seen = new Set(resolvedPerks.map((p) => p.toLowerCase()));
      for (const item of pendingItems) {
        if (!seen.has(item.toLowerCase())) {
          seen.add(item.toLowerCase());
          resolvedPerks.push(item);
        }
      }
    }

    const errs = validateForm(resolvedPerks);
    if (Object.keys(errs).length > 0) {
      setFormErrors(errs);
      return;
    }

    setIsSaving(true);
    try {
      const payload = {
        name: formData.name.trim(),
        description: formData.description.trim() || null,
        perks: resolvedPerks,
        durationValue: Number(formData.durationValue),
        durationUnit: Number(formData.durationUnit),
        price: Number(formData.price)
      };

      const res = editingPlan
        ? await billingApi.updatePlan(editingPlan.id, payload)
        : await billingApi.createPlan({ ...payload, isActive: Boolean(formData.isActive) });

      if (res.success) {
        showToast(res.message || (editingPlan ? 'Plan updated.' : 'Plan created.'));
        setIsModalOpen(false);
        setEditingPlan(null);
        setPerkInput('');
        await fetchPlans();
      } else {
        showToast(res.message || 'Unable to save membership plan.', 'error');
      }
    } finally {
      setIsSaving(false);
    }
  };

  const handleToggleStatus = async (plan) => {
    if (busyPlanId) return;
    setBusyPlanId(plan.id);
    try {
      const res = await billingApi.togglePlanStatus(plan.id);
      if (res.success) {
        showToast(res.message || 'Plan status updated.');
        setPlans((prev) => prev.map((p) => (p.id === plan.id ? res.data || { ...p, isActive: !p.isActive } : p)));
      } else {
        showToast(res.message || 'Failed to update plan status.', 'error');
      }
    } finally {
      setBusyPlanId(null);
    }
  };

  const handleDeletePlan = async () => {
    if (!deleteTarget || busyPlanId) return;
    setBusyPlanId(deleteTarget.id);
    try {
      const res = await billingApi.deletePlan(deleteTarget.id);
      if (res.success) {
        showToast(res.message || 'Membership plan deleted.');
        setDeleteTarget(null);
        await fetchPlans();
      } else {
        showToast(res.message || 'Failed to delete plan.', 'error');
      }
    } finally {
      setBusyPlanId(null);
    }
  };

  return (
    <div className="max-w-6xl mx-auto space-y-6">
      {/* Header */}
      <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-5 border-b border-zinc-200">
        <div>
          <h1 className="text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900">
            Membership Plans
          </h1>
          <p className="text-xs sm:text-sm text-zinc-500 mt-1">
            Configure pricing plans and member perks that receptionists assign during registration.
          </p>
        </div>

        <button
          type="button"
          onClick={openCreateModal}
          className="inline-flex items-center justify-center gap-1.5 h-10 sm:h-9 px-4 rounded-md bg-zinc-900 hover:bg-zinc-800 active:bg-zinc-950 text-white text-xs font-medium transition-colors cursor-pointer shrink-0"
        >
          <svg className="w-3.5 h-3.5" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.2" d="M12 4v16m8-8H4" />
          </svg>
          <span>Create Plan</span>
        </button>
      </div>

      {/* Filter & Search Toolbar */}
      <div className="bg-white border border-zinc-200 rounded-xl overflow-hidden">
        <div className="px-5 py-3.5 border-b border-zinc-200 flex flex-col lg:flex-row lg:items-center justify-between gap-3 bg-stone-50/70">
          <div className="flex items-center gap-1 bg-zinc-200/70 p-1 rounded-lg w-fit">
            {[
              { key: 'all', label: 'All Plans' },
              { key: 'active', label: 'Active' },
              { key: 'inactive', label: 'Inactive' }
            ].map((tab) => (
              <button
                key={tab.key}
                type="button"
                onClick={() => setStatusFilter(tab.key)}
                className={`px-3 py-1 rounded-md text-xs font-medium transition cursor-pointer ${
                  statusFilter === tab.key
                    ? 'bg-white text-zinc-900 shadow-2xs'
                    : 'text-zinc-600 hover:text-zinc-900'
                }`}
              >
                {tab.label}
              </button>
            ))}
          </div>

          <div className="flex items-center flex-wrap gap-2">
            <input
              type="text"
              placeholder="Search plan name or tagline..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="w-full sm:w-64 px-3 py-1.5 text-xs bg-white border border-zinc-300 rounded-md text-zinc-900 placeholder:text-zinc-400 focus:outline-none focus:border-zinc-900"
            />

            <select
              value={sortConfig}
              onChange={(e) => setSortConfig(e.target.value)}
              className="text-xs font-medium text-zinc-700 bg-white border border-zinc-300 rounded-md px-2.5 py-1.5 focus:outline-none focus:border-zinc-900 cursor-pointer"
            >
              <option value="createdAt:desc">Newest First</option>
              <option value="price:asc">Price: Low to High</option>
              <option value="price:desc">Price: High to Low</option>
              <option value="name:asc">Name (A-Z)</option>
            </select>
          </div>
        </div>

        {/* Plans Table */}
        <div className="overflow-x-auto">
          <table className="w-full text-left border-collapse">
            <thead>
              <tr className="border-b border-zinc-200 bg-stone-50/70 text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
                <th className="py-2.5 px-5">Plan &amp; Perks</th>
                <th className="py-2.5 px-4">Duration</th>
                <th className="py-2.5 px-4">Price</th>
                <th className="py-2.5 px-4">Status</th>
                <th className="py-2.5 px-5 text-right">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-zinc-100 text-xs">
              {isLoading ? (
                <tr>
                  <td colSpan={5} className="py-10 text-center text-zinc-500">
                    Loading membership plans...
                  </td>
                </tr>
              ) : plans.length === 0 ? (
                <tr>
                  <td colSpan={5} className="py-10 text-center text-zinc-500">
                    No membership plans found. Create your first plan so receptionists can register members.
                  </td>
                </tr>
              ) : (
                plans.map((plan) => {
                  const isBusy = busyPlanId === plan.id;
                  const perks = Array.isArray(plan.perks) ? plan.perks : [];
                  return (
                    <tr key={plan.id} className="hover:bg-stone-50/60 transition-colors">
                      <td className="py-3.5 px-5 max-w-md">
                        <div className="font-semibold text-zinc-900">{plan.name}</div>
                        {plan.description && (
                          <div className="text-[11px] text-zinc-500 mt-0.5 line-clamp-1">
                            {plan.description}
                          </div>
                        )}
                        {perks.length > 0 && (
                          <div className="flex flex-wrap gap-1.5 mt-1.5">
                            {perks.slice(0, 3).map((perk) => (
                              <span
                                key={perk}
                                className="inline-flex items-center gap-1 px-2 py-0.5 rounded bg-stone-100 border border-zinc-200 text-[10.5px] text-zinc-700"
                              >
                                <span className="text-emerald-600 font-bold">✓</span>
                                <span className="truncate max-w-[160px]">{perk}</span>
                              </span>
                            ))}
                            {perks.length > 3 && (
                              <span className="inline-flex items-center px-1.5 py-0.5 text-[10.5px] font-medium text-zinc-500">
                                +{perks.length - 3} more
                              </span>
                            )}
                          </div>
                        )}
                      </td>
                      <td className="py-3.5 px-4 text-zinc-700 whitespace-nowrap align-top">
                        {formatDuration(plan.durationValue, plan.durationUnit)}
                      </td>
                      <td className="py-3.5 px-4 font-semibold text-zinc-900 tabular-nums whitespace-nowrap align-top">
                        {formatInr(plan.price)}
                      </td>
                      <td className="py-3.5 px-4 whitespace-nowrap align-top">
                        <span
                          className={`inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full text-[11px] font-medium border ${
                            plan.isActive
                              ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                              : 'bg-zinc-100 text-zinc-600 border-zinc-200'
                          }`}
                        >
                          <span
                            className={`h-1.5 w-1.5 rounded-full ${
                              plan.isActive ? 'bg-emerald-600' : 'bg-zinc-400'
                            }`}
                          />
                          {plan.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </td>
                      <td className="py-3.5 px-5 text-right whitespace-nowrap align-top">
                        <div className="inline-flex items-center gap-2">
                          <button
                            type="button"
                            disabled={isBusy}
                            onClick={() => openEditModal(plan)}
                            className="px-2.5 py-1 rounded border border-zinc-300 bg-white hover:bg-stone-50 text-zinc-700 font-medium cursor-pointer disabled:opacity-50"
                          >
                            Edit
                          </button>
                          <button
                            type="button"
                            disabled={isBusy}
                            onClick={() => handleToggleStatus(plan)}
                            className="px-2.5 py-1 rounded border border-zinc-300 bg-white hover:bg-stone-50 text-zinc-700 font-medium cursor-pointer disabled:opacity-50"
                          >
                            {plan.isActive ? 'Deactivate' : 'Activate'}
                          </button>
                          <button
                            type="button"
                            disabled={isBusy}
                            onClick={() => setDeleteTarget(plan)}
                            className="px-2.5 py-1 rounded border border-red-200 bg-red-50/60 hover:bg-red-100 text-red-700 font-medium cursor-pointer disabled:opacity-50"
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

        <div className="px-5 py-2.5 border-t border-zinc-200 bg-stone-50/40 text-[11px] text-zinc-500">
          Showing {plans.length} of {totalCount} plan(s)
        </div>
      </div>

      {/* Create / Edit Modal */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/45 p-4 overflow-y-auto">
          <div className="bg-white border border-zinc-200 rounded-xl shadow-lg max-w-lg w-full p-6 space-y-4 my-8">
            <div className="flex items-center justify-between">
              <h2 className="text-base font-semibold text-zinc-900">
                {editingPlan ? 'Edit Membership Plan' : 'Create Membership Plan'}
              </h2>
              <button
                type="button"
                onClick={closeModal}
                className="text-zinc-400 hover:text-zinc-700 text-sm font-medium cursor-pointer"
              >
                ✕
              </button>
            </div>

            <form onSubmit={handleSavePlan} className="space-y-4">
              <div>
                <label className="block text-xs font-medium text-zinc-700 mb-1">
                  Plan Name <span className="text-red-500">*</span>
                </label>
                <input
                  type="text"
                  maxLength={120}
                  value={formData.name}
                  onChange={(e) => setFormData((p) => ({ ...p, name: e.target.value }))}
                  placeholder="e.g. Strength Pro"
                  className="w-full px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900"
                />
                {formErrors.name && <p className="text-[11px] text-red-600 mt-1">{formErrors.name}</p>}
              </div>

              <div>
                <label className="block text-xs font-medium text-zinc-700 mb-1">
                  Short Tagline <span className="text-zinc-400 font-normal">(Optional 1-line summary)</span>
                </label>
                <input
                  type="text"
                  maxLength={500}
                  value={formData.description}
                  onChange={(e) => setFormData((p) => ({ ...p, description: e.target.value }))}
                  placeholder="e.g. Ideal for regular strength and hypertrophy training"
                  className="w-full px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900"
                />
                {formErrors.description && (
                  <p className="text-[11px] text-red-600 mt-1">{formErrors.description}</p>
                )}
              </div>

              {/* Perks / Benefits List Builder */}
              <div className="space-y-2">
                <div className="flex items-center justify-between">
                  <label className="block text-xs font-medium text-zinc-700">
                    Customer Perks &amp; Benefits
                  </label>
                  <span className="text-[11px] text-zinc-400 tabular-nums">
                    {formData.perks.length}/15
                  </span>
                </div>

                <div className="flex items-center gap-2">
                  <input
                    type="text"
                    maxLength={160}
                    value={perkInput}
                    onChange={(e) => setPerkInput(e.target.value)}
                    onKeyDown={handlePerkKeyDown}
                    placeholder="e.g. 2 personal training sessions per month"
                    className="flex-1 px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900"
                  />
                  <button
                    type="button"
                    onClick={handleAddPerkClick}
                    disabled={!perkInput.trim() || formData.perks.length >= 15}
                    className="px-3 py-2 rounded-md border border-zinc-300 bg-stone-50 hover:bg-stone-100 text-xs font-medium text-zinc-800 cursor-pointer disabled:opacity-50 shrink-0"
                  >
                    + Add Perk
                  </button>
                </div>

                {formErrors.perks && (
                  <p className="text-[11px] text-red-600">{formErrors.perks}</p>
                )}

                {formData.perks.length > 0 ? (
                  <ul className="space-y-1.5 max-h-40 overflow-y-auto pt-1">
                    {formData.perks.map((perk, idx) => (
                      <li
                        key={`${perk}-${idx}`}
                        className="flex items-center justify-between gap-2 px-3 py-1.5 rounded-md bg-stone-50 border border-zinc-200 text-xs text-zinc-800"
                      >
                        <div className="flex items-center gap-2 min-w-0">
                          <span className="text-emerald-600 font-bold shrink-0">✓</span>
                          <span className="truncate">{perk}</span>
                        </div>
                        <button
                          type="button"
                          onClick={() => handleRemovePerk(idx)}
                          className="text-zinc-400 hover:text-red-600 text-xs font-semibold cursor-pointer shrink-0"
                          title="Remove perk"
                        >
                          ✕
                        </button>
                      </li>
                    ))}
                  </ul>
                ) : (
                  <p className="text-[11px] text-zinc-400">
                    Press Enter or click “+ Add Perk” to add bullet benefits shown to staff during signup.
                  </p>
                )}
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium text-zinc-700 mb-1">
                    Duration Value <span className="text-red-500">*</span>
                  </label>
                  <input
                    type="number"
                    min={1}
                    value={formData.durationValue}
                    onChange={(e) => setFormData((p) => ({ ...p, durationValue: e.target.value }))}
                    className="w-full px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900"
                  />
                  {formErrors.durationValue && (
                    <p className="text-[11px] text-red-600 mt-1">{formErrors.durationValue}</p>
                  )}
                </div>

                <div>
                  <label className="block text-xs font-medium text-zinc-700 mb-1">
                    Duration Unit <span className="text-red-500">*</span>
                  </label>
                  <select
                    value={formData.durationUnit}
                    onChange={(e) => setFormData((p) => ({ ...p, durationUnit: e.target.value }))}
                    className="w-full px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900 cursor-pointer"
                  >
                    {DURATION_UNITS.map((unit) => (
                      <option key={unit.value} value={unit.value}>
                        {unit.label}
                      </option>
                    ))}
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-medium text-zinc-700 mb-1">
                  Price (INR ₹) <span className="text-red-500">*</span>
                </label>
                <input
                  type="number"
                  min={1}
                  step="0.01"
                  value={formData.price}
                  onChange={(e) => setFormData((p) => ({ ...p, price: e.target.value }))}
                  placeholder="e.g. 3999"
                  className="w-full px-3 py-2 text-xs border border-zinc-300 rounded-md focus:outline-none focus:border-zinc-900"
                />
                {formErrors.price && <p className="text-[11px] text-red-600 mt-1">{formErrors.price}</p>}
              </div>

              {!editingPlan && (
                <label className="flex items-center gap-2 text-xs text-zinc-700 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={formData.isActive}
                    onChange={(e) => setFormData((p) => ({ ...p, isActive: e.target.checked }))}
                  />
                  <span>Active immediately (visible to receptionists)</span>
                </label>
              )}

              <div className="flex items-center justify-end gap-2 pt-2">
                <button
                  type="button"
                  disabled={isSaving}
                  onClick={closeModal}
                  className="px-3.5 py-2 rounded-md border border-zinc-300 text-xs font-medium text-zinc-700 hover:bg-stone-50 cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={isSaving}
                  className="px-4 py-2 rounded-md bg-zinc-900 hover:bg-zinc-800 text-white text-xs font-medium cursor-pointer disabled:opacity-50"
                >
                  {isSaving ? 'Saving...' : editingPlan ? 'Save Changes' : 'Create Plan'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Delete Confirmation Modal */}
      {deleteTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/45 p-4">
          <div className="bg-white border border-zinc-200 rounded-xl shadow-lg max-w-sm w-full p-5 space-y-4">
            <h3 className="text-sm font-semibold text-zinc-900">Delete Membership Plan</h3>
            <p className="text-xs text-zinc-600">
              Delete <strong>{deleteTarget.name}</strong>? Receptionists will no longer be able to select it for new members.
            </p>
            <div className="flex items-center justify-end gap-2">
              <button
                type="button"
                disabled={Boolean(busyPlanId)}
                onClick={() => setDeleteTarget(null)}
                className="px-3 py-1.5 rounded-md border border-zinc-300 text-xs font-medium text-zinc-700 hover:bg-stone-50 cursor-pointer"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={Boolean(busyPlanId)}
                onClick={handleDeletePlan}
                className="px-3 py-1.5 rounded-md bg-red-600 hover:bg-red-700 text-white text-xs font-medium cursor-pointer disabled:opacity-50"
              >
                {busyPlanId ? 'Deleting...' : 'Delete Plan'}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

export default ManagePlans;
