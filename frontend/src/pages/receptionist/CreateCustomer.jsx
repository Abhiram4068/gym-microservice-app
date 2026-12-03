import { useState, useEffect, useMemo } from 'react';
import { useNavigate, Link } from 'react-router-dom';
import { useToast } from '../../components/common/useToast';
import { membersApi } from '../../api/members';
import { billingApi } from '../../api/billing';

const DURATION_UNITS = {
  1: { singular: 'day', plural: 'days' },
  2: { singular: 'month', plural: 'months' },
  3: { singular: 'year', plural: 'years' }
};

const GENDER_OPTIONS = [
  { label: 'Select Gender (Optional)', value: '' },
  { label: 'Male', value: '1' },
  { label: 'Female', value: '2' },
  { label: 'Other', value: '3' },
  { label: 'Prefer not to say', value: '4' }
];

const PHONE_REGEX = /^[0-9+() -]{7,20}$/;

const formatInr = (amount) =>
  new Intl.NumberFormat('en-IN', {
    style: 'currency',
    currency: 'INR',
    maximumFractionDigits: 0
  }).format(Number(amount || 0));

const formatInrNumber = (amount) =>
  new Intl.NumberFormat('en-IN', {
    maximumFractionDigits: 2
  }).format(Number(amount || 0));

const formatDurationUnit = (value, unit) => {
  const meta = DURATION_UNITS[Number(unit)] || DURATION_UNITS[2];
  return Number(value) === 1 ? meta.singular : `${value} ${meta.plural}`;
};

const formatDurationFull = (value, unit) => {
  const meta = DURATION_UNITS[Number(unit)] || DURATION_UNITS[2];
  return `${value} ${Number(value) === 1 ? meta.singular : meta.plural}`;
};

const resolvePlanPerks = (plan, durationFull) => {
  if (Array.isArray(plan.perks) && plan.perks.length > 0) {
    return plan.perks;
  }
  if (plan.description) {
    const split = plan.description
      .split(/\r?\n|\.\s+/)
      .map((item) => item.replace(/\.$/, '').trim())
      .filter(Boolean);
    if (split.length > 0) return split;
  }
  return [`${durationFull} gym membership access`];
};

const getInputClasses = (hasError) =>
  `w-full px-3.5 py-2.5 text-sm font-medium text-[#0f172a] bg-white border rounded-lg outline-none transition ${
    hasError
      ? 'border-red-400 bg-red-50/20 focus:border-red-500 focus:ring-1 focus:ring-red-500'
      : 'border-[#cbd5e1] focus:border-[#2563eb] focus:ring-1 focus:ring-[#2563eb]'
  }`;

const FormField = ({ label, required, error, children }) => (
  <div>
    <label className="block text-[11px] font-bold tracking-wider text-[#475569] uppercase mb-1.5">
      {label} {required && <span className="text-red-500">*</span>}
    </label>
    {children}
    {error && <p className="text-xs text-red-500 mt-1.5">{error}</p>}
  </div>
);

const CreateCustomer = () => {
  const navigate = useNavigate();
  const { showToast } = useToast();

  const [step, setStep] = useState(1);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [plans, setPlans] = useState([]);
  const [plansLoading, setPlansLoading] = useState(true);
  const [unitFilter, setUnitFilter] = useState('all'); // 'all' | '1' | '2' | '3'

  const [formData, setFormData] = useState({
    firstName: '',
    lastName: '',
    email: '',
    phoneNumber: '',
    dateOfBirth: '',
    gender: '',
    joiningDate: new Date().toISOString().split('T')[0],
    planId: '',
    address: '',
    emergencyContactName: '',
    emergencyContactPhone: '',
    emergencyContactRelation: ''
  });

  const [errors, setErrors] = useState({});

  useEffect(() => {
    let active = true;
    const loadPlans = async () => {
      setPlansLoading(true);
      const res = await billingApi.getPlans({
        isActive: true,
        pageNumber: 1,
        pageSize: 100,
        sortBy: 'price',
        sortOrder: 'asc'
      });
      if (!active) return;
      if (res.success && res.data) {
        setPlans(res.data.items || []);
      } else {
        showToast(res.message || 'Failed to load membership plans.', 'error');
      }
      setPlansLoading(false);
    };
    loadPlans();
    return () => {
      active = false;
    };
  }, [showToast]);

  const handleChange = (e) => {
    const { name, value } = e.target;
    setFormData((prev) => ({ ...prev, [name]: value }));
    if (errors[name]) {
      setErrors((prev) => ({ ...prev, [name]: '' }));
    }
  };

  const validateMemberInfo = () => {
    const errs = {};

    const firstName = formData.firstName.trim();
    if (!firstName) {
      errs.firstName = 'First name is required.';
    } else if (firstName.length > 100) {
      errs.firstName = 'First name must not exceed 100 characters.';
    }

    const lastName = formData.lastName.trim();
    if (!lastName) {
      errs.lastName = 'Last name is required.';
    } else if (lastName.length > 100) {
      errs.lastName = 'Last name must not exceed 100 characters.';
    }

    const email = formData.email.trim();
    if (!email) {
      errs.email = 'Email address is required.';
    } else if (email.length > 256) {
      errs.email = 'Email must not exceed 256 characters.';
    } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      errs.email = 'Please enter a valid email address.';
    }

    const phone = formData.phoneNumber.trim();
    if (!phone) {
      errs.phoneNumber = 'Phone number is required.';
    } else if (phone.length > 20) {
      errs.phoneNumber = 'Phone number must not exceed 20 characters.';
    } else if (!PHONE_REGEX.test(phone)) {
      errs.phoneNumber = 'Please enter a valid phone number.';
    }

    if (formData.address.trim().length > 500) {
      errs.address = 'Address must not exceed 500 characters.';
    }

    if (formData.emergencyContactName.trim().length > 100) {
      errs.emergencyContactName = 'Emergency contact name must not exceed 100 characters.';
    }

    const emergencyPhone = formData.emergencyContactPhone.trim();
    if (emergencyPhone) {
      if (emergencyPhone.length > 20) {
        errs.emergencyContactPhone = 'Emergency contact phone must not exceed 20 characters.';
      } else if (!PHONE_REGEX.test(emergencyPhone)) {
        errs.emergencyContactPhone = 'Please enter a valid emergency contact phone number.';
      }
    }

    if (formData.emergencyContactRelation.trim().length > 50) {
      errs.emergencyContactRelation = 'Relation must not exceed 50 characters.';
    }

    return errs;
  };

  const handleGoToStep2 = (e) => {
    if (e) e.preventDefault();
    const step1Errors = validateMemberInfo();
    if (Object.keys(step1Errors).length > 0) {
      setErrors(step1Errors);
      showToast('Please complete the required member details before choosing a plan.', 'error');
      return;
    }
    setStep(2);
  };

  const handleSelectPlan = (planId) => {
    setFormData((prev) => ({ ...prev, planId }));
    if (errors.planId) {
      setErrors((prev) => ({ ...prev, planId: '' }));
    }
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    const step1Errors = validateMemberInfo();
    if (Object.keys(step1Errors).length > 0) {
      setErrors(step1Errors);
      setStep(1);
      showToast('Please correct the highlighted member fields.', 'error');
      return;
    }

    if (!formData.planId) {
      setErrors((prev) => ({ ...prev, planId: 'Please select a membership plan.' }));
      showToast('Please select a membership plan to continue.', 'error');
      return;
    }

    setIsSubmitting(true);

    try {
      const payload = {
        firstName: formData.firstName.trim(),
        lastName: formData.lastName.trim(),
        email: formData.email.trim(),
        phoneNumber: formData.phoneNumber.trim(),
        dateOfBirth: formData.dateOfBirth || null,
        gender: formData.gender ? Number(formData.gender) : null,
        joiningDate: formData.joiningDate || null,
        planId: formData.planId,
        address: formData.address.trim() || null,
        emergencyContactName: formData.emergencyContactName.trim() || null,
        emergencyContactPhone: formData.emergencyContactPhone.trim() || null,
        emergencyContactRelation: formData.emergencyContactRelation.trim() || null
      };

      const res = await membersApi.createMember(payload);
      if (!res.success) {
        setIsSubmitting(false);
        const errMsg =
          res.errors && res.errors.length > 0
            ? res.errors.join(' ')
            : res.message || 'Failed to create member.';
        showToast(errMsg, 'error');
        return;
      }

      const createdMember = res.data;
      const fullName = createdMember?.fullName || `${payload.firstName} ${payload.lastName}`.trim();
      const assignedCode = createdMember?.memberCode || '';

      showToast(
        assignedCode
          ? `Member ${fullName} registered successfully! (Code: ${assignedCode})`
          : `Member ${fullName} registered successfully!`
      );

      setTimeout(() => {
        navigate('/receptionist/dashboard');
      }, 600);
    } catch (err) {
      showToast(err?.message || 'Failed to create customer.', 'error');
      setIsSubmitting(false);
    }
  };

  const availableUnitTabs = useMemo(() => {
    const present = new Set(plans.map((p) => String(p.durationUnit)));
    const tabs = [{ key: 'all', label: 'All Plans' }];
    if (present.has('1')) tabs.push({ key: '1', label: 'Daily' });
    if (present.has('2')) tabs.push({ key: '2', label: 'Monthly' });
    if (present.has('3')) tabs.push({ key: '3', label: 'Yearly' });
    return tabs;
  }, [plans]);

  const visiblePlans = useMemo(() => {
    if (unitFilter === 'all') return plans;
    return plans.filter((p) => String(p.durationUnit) === unitFilter);
  }, [plans, unitFilter]);

  const selectedPlan = useMemo(
    () => plans.find((p) => p.id === formData.planId) || null,
    [plans, formData.planId]
  );

  const memberDisplayName = `${formData.firstName} ${formData.lastName}`.trim();

  return (
    <div className="max-w-[1200px] mx-auto pb-16">
      {/* 1. Breadcrumbs */}
      <nav className="flex items-center gap-1.5 text-xs text-[#2563eb] font-medium mb-3">
        <Link to="/receptionist/dashboard" className="hover:underline text-[#2563eb] no-underline">
          Dashboard
        </Link>
        <span className="text-[#94a3b8]">›</span>
        <Link to="/receptionist/customers" className="hover:underline text-[#2563eb] no-underline">
          Members
        </Link>
        <span className="text-[#94a3b8]">›</span>
        <span className="text-[#64748b] font-normal">New registration</span>
      </nav>

      {/* 2. Page Header */}
      <div className="mb-6">
        <h1 className="text-2xl sm:text-3xl font-extrabold tracking-tight text-[#0f172a]">
          Create a new member
        </h1>
        <p className="text-xs sm:text-sm text-[#64748b] mt-1">
          Complete the member profile, then choose a membership plan configured by your gym owner.
        </p>
      </div>

      {/* 3. Interactive 2-Tab Stepper (matching GymOwnerRegister stepper UX) */}
      <div className="flex items-center gap-3 sm:gap-4 mb-6 pb-4 border-b border-slate-200 flex-wrap">
        {/* Tab 1: Member Information */}
        <button
          type="button"
          onClick={() => setStep(1)}
          className={`flex items-center gap-2.5 px-3.5 py-2 rounded-lg text-xs font-semibold transition cursor-pointer border ${
            step === 1
              ? 'bg-[#eff6ff] border-[#bfdbfe] text-[#1d4ed8]'
              : 'bg-white border-slate-200 text-slate-700 hover:bg-slate-50'
          }`}
        >
          {step > 1 ? (
            <span className="w-5 h-5 rounded-full bg-emerald-600 text-white flex items-center justify-center text-[11px] font-bold">
              ✓
            </span>
          ) : (
            <span className="w-5 h-5 rounded-full bg-[#2563eb] text-white flex items-center justify-center text-[11px] font-bold">
              1
            </span>
          )}
          <span>Member Information</span>
        </button>

        <div className={`w-6 sm:w-12 h-px transition-colors ${step === 2 ? 'bg-emerald-600' : 'bg-slate-300'}`} />

        {/* Tab 2: Plan Details */}
        <button
          type="button"
          onClick={handleGoToStep2}
          className={`flex items-center gap-2.5 px-3.5 py-2 rounded-lg text-xs font-semibold transition cursor-pointer border ${
            step === 2
              ? 'bg-[#eff6ff] border-[#bfdbfe] text-[#1d4ed8]'
              : 'bg-white border-slate-200 text-slate-500 hover:text-slate-800 hover:bg-slate-50'
          }`}
        >
          <span
            className={`w-5 h-5 rounded-full flex items-center justify-center text-[11px] font-bold ${
              step === 2 ? 'bg-[#2563eb] text-white' : 'bg-slate-200 text-slate-600'
            }`}
          >
            2
          </span>
          <span>Plan Details</span>
        </button>
      </div>

      {/* 4. Tab 1: Member Information */}
      {step === 1 && (
        <form onSubmit={handleGoToStep2} className="bg-white border border-slate-200 rounded-2xl p-6 sm:p-8 shadow-2xs space-y-6">
          <div>
            <h2 className="text-base font-bold text-[#0f172a] tracking-tight">
              Member Information
            </h2>
            <p className="text-xs text-[#64748b] mt-0.5">
              Personal, contact, and emergency details for the member record.
            </p>
          </div>

          {/* Row 1: First Name, Last Name, Email, Phone Number */}
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
            <FormField label="First Name" required error={errors.firstName}>
              <input
                type="text"
                name="firstName"
                maxLength={100}
                value={formData.firstName}
                onChange={handleChange}
                placeholder="e.g. Rahul"
                className={getInputClasses(!!errors.firstName)}
              />
            </FormField>

            <FormField label="Last Name" required error={errors.lastName}>
              <input
                type="text"
                name="lastName"
                maxLength={100}
                value={formData.lastName}
                onChange={handleChange}
                placeholder="e.g. Sharma"
                className={getInputClasses(!!errors.lastName)}
              />
            </FormField>

            <FormField label="Email" required error={errors.email}>
              <input
                type="email"
                name="email"
                maxLength={256}
                value={formData.email}
                onChange={handleChange}
                placeholder="rahul@example.com"
                className={getInputClasses(!!errors.email)}
              />
            </FormField>

            <FormField label="Phone Number" required error={errors.phoneNumber}>
              <input
                type="tel"
                name="phoneNumber"
                maxLength={20}
                value={formData.phoneNumber}
                onChange={handleChange}
                placeholder="+91 98765 43210"
                className={getInputClasses(!!errors.phoneNumber)}
              />
            </FormField>
          </div>

          {/* Row 2: Date of Birth, Gender, Joining Date */}
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            <FormField label="Date of Birth" error={errors.dateOfBirth}>
              <input
                type="date"
                name="dateOfBirth"
                value={formData.dateOfBirth}
                onChange={handleChange}
                className={getInputClasses(!!errors.dateOfBirth)}
              />
            </FormField>

            <FormField label="Gender" error={errors.gender}>
              <select
                name="gender"
                value={formData.gender}
                onChange={handleChange}
                className={`${getInputClasses(!!errors.gender)} cursor-pointer`}
              >
                {GENDER_OPTIONS.map((opt) => (
                  <option key={opt.value} value={opt.value}>
                    {opt.label}
                  </option>
                ))}
              </select>
            </FormField>

            <FormField label="Joining Date" required error={errors.joiningDate}>
              <input
                type="date"
                name="joiningDate"
                value={formData.joiningDate}
                onChange={handleChange}
                className={getInputClasses(!!errors.joiningDate)}
              />
            </FormField>
          </div>

          {/* Row 3: Emergency Contact Name, Emergency Contact Phone, Relation */}
          <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
            <FormField label="Emergency Contact Name" error={errors.emergencyContactName}>
              <input
                type="text"
                name="emergencyContactName"
                maxLength={100}
                value={formData.emergencyContactName}
                onChange={handleChange}
                placeholder="e.g. Priya Sharma"
                className={getInputClasses(!!errors.emergencyContactName)}
              />
            </FormField>

            <FormField label="Emergency Contact Phone" error={errors.emergencyContactPhone}>
              <input
                type="tel"
                name="emergencyContactPhone"
                maxLength={20}
                value={formData.emergencyContactPhone}
                onChange={handleChange}
                placeholder="+91 98765 00000"
                className={getInputClasses(!!errors.emergencyContactPhone)}
              />
            </FormField>

            <FormField label="Emergency Contact Relation" error={errors.emergencyContactRelation}>
              <input
                type="text"
                name="emergencyContactRelation"
                maxLength={50}
                value={formData.emergencyContactRelation}
                onChange={handleChange}
                placeholder="e.g. Spouse, Parent"
                className={getInputClasses(!!errors.emergencyContactRelation)}
              />
            </FormField>
          </div>

          {/* Row 4: Address */}
          <FormField label="Address" error={errors.address}>
            <textarea
              name="address"
              rows={2}
              maxLength={500}
              value={formData.address}
              onChange={handleChange}
              placeholder="Apartment, street, city, postal code..."
              className={`${getInputClasses(!!errors.address)} resize-none`}
            />
          </FormField>

          {/* Step 1 Footer */}
          <div className="pt-4 border-t border-slate-100 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-3">
            <button
              type="button"
              onClick={() => navigate('/receptionist/dashboard')}
              className="px-5 py-2.5 text-sm font-semibold text-[#334155] bg-white border border-[#cbd5e1] rounded-lg hover:bg-slate-50 transition cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              className="px-6 py-2.5 text-sm font-semibold text-white bg-[#2563eb] hover:bg-[#1d4ed8] active:bg-[#1e40af] rounded-lg transition shadow-sm inline-flex items-center justify-center gap-2 cursor-pointer border-none"
            >
              <span>Next: Plan Details</span>
              <span aria-hidden="true">→</span>
            </button>
          </div>
        </form>
      )}

      {/* 5. Tab 2: Plan Details (Pricing Card Comparison Grid) */}
      {step === 2 && (
        <form onSubmit={handleSubmit} className="space-y-6">
          {/* Member Summary Banner + Duration Filter */}
          <div className="bg-white border border-slate-200 rounded-xl px-5 py-4 flex flex-col md:flex-row md:items-center justify-between gap-4">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-600">
              <span className="inline-flex items-center gap-1.5 font-semibold text-[#0f172a]">
                <span className="w-2 h-2 rounded-full bg-emerald-500" />
                {memberDisplayName || 'New Member'}
              </span>
              <span className="text-slate-300">|</span>
              <span>{formData.email}</span>
              <span className="text-slate-300">|</span>
              <span>Joining {formData.joiningDate}</span>
              <button
                type="button"
                onClick={() => setStep(1)}
                className="text-[#2563eb] hover:underline font-semibold ml-1 bg-transparent border-none p-0 cursor-pointer"
              >
                Edit info
              </button>
            </div>

            {availableUnitTabs.length > 2 && (
              <div className="flex items-center gap-1 bg-slate-100 p-1 rounded-lg w-fit">
                {availableUnitTabs.map((tab) => (
                  <button
                    key={tab.key}
                    type="button"
                    onClick={() => setUnitFilter(tab.key)}
                    className={`px-3 py-1 rounded-md text-xs font-semibold transition cursor-pointer border-none ${
                      unitFilter === tab.key
                        ? 'bg-white text-[#0f172a] shadow-2xs'
                        : 'bg-transparent text-slate-600 hover:text-slate-900'
                    }`}
                  >
                    {tab.label}
                  </button>
                ))}
              </div>
            )}
          </div>

          {/* Pricing Cards Grid */}
          {plansLoading ? (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
              {[1, 2, 3].map((item) => (
                <div
                  key={item}
                  className="h-96 rounded-2xl bg-white border border-slate-200 animate-pulse p-6"
                />
              ))}
            </div>
          ) : plans.length === 0 ? (
            <div className="bg-white border border-amber-200 rounded-2xl p-8 text-center space-y-3">
              <div className="w-11 h-11 mx-auto rounded-full bg-amber-50 border border-amber-200 text-amber-700 flex items-center justify-center text-lg font-bold">
                !
              </div>
              <h3 className="text-base font-bold text-[#0f172a]">
                No active membership plans available
              </h3>
              <p className="text-xs sm:text-sm text-slate-600 max-w-md mx-auto">
                Your Gym Owner has not configured any active plans yet. Ask the owner to create and activate at least one plan before completing registration.
              </p>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 items-stretch">
              {visiblePlans.map((plan) => {
                const isSelected = formData.planId === plan.id;
                const durationShort = formatDurationUnit(plan.durationValue, plan.durationUnit);
                const durationFull = formatDurationFull(plan.durationValue, plan.durationUnit);
                const planPerks = resolvePlanPerks(plan, durationFull);
                const hasCustomPerks = Array.isArray(plan.perks) && plan.perks.length > 0;
                const tagline = hasCustomPerks
                  ? (plan.description || 'Full gym floor & facility access')
                  : 'Full gym floor & facility access';

                return (
                  <div
                    key={plan.id}
                    role="button"
                    tabIndex={0}
                    onClick={() => handleSelectPlan(plan.id)}
                    onKeyDown={(e) => {
                      if (e.key === 'Enter' || e.key === ' ') {
                        e.preventDefault();
                        handleSelectPlan(plan.id);
                      }
                    }}
                    className={`group relative rounded-2xl p-6 sm:p-7 flex flex-col transition-all duration-200 cursor-pointer border select-none focus:outline-none focus-visible:ring-2 focus-visible:ring-[#2563eb] ${
                      isSelected
                        ? 'bg-gradient-to-br from-[#1d4ed8] via-[#2563eb] to-[#1e40af] border-[#1d4ed8] text-white shadow-[0_20px_40px_-14px_rgba(37,99,235,0.45)] ring-4 ring-blue-500/15 -translate-y-1'
                        : 'bg-white border-slate-200/90 text-[#0f172a] shadow-[0_1px_3px_rgba(15,23,42,0.04)] hover:border-blue-300 hover:shadow-[0_14px_30px_-10px_rgba(37,99,235,0.14)] hover:-translate-y-0.5'
                    }`}
                  >
                    {/* Plan Header & Selection Indicator */}
                    <div className="flex items-center justify-between gap-3">
                      <h3
                        className={`text-base font-bold tracking-tight ${
                          isSelected ? 'text-white' : 'text-[#0f172a]'
                        }`}
                      >
                        {plan.name}
                      </h3>

                      {isSelected ? (
                        <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full bg-white/15 border border-white/25 text-[11px] font-semibold text-white shrink-0">
                          <svg className="w-3 h-3" fill="none" stroke="currentColor" viewBox="0 0 24 24" aria-hidden="true">
                            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth="2.5" d="M5 13l4 4L19 7" />
                          </svg>
                          Selected
                        </span>
                      ) : (
                        <span
                          className="w-5 h-5 rounded-full border-2 border-slate-200 group-hover:border-blue-400 transition-colors shrink-0"
                          aria-hidden="true"
                        />
                      )}
                    </div>

                    {/* Hero Price */}
                    <div className="mt-5 flex items-baseline gap-1.5">
                      <div className="flex items-start">
                        <span
                          className={`text-lg font-bold mt-1 mr-0.5 ${
                            isSelected ? 'text-blue-100' : 'text-slate-500'
                          }`}
                        >
                          ₹
                        </span>
                        <span className="text-4xl font-extrabold tracking-tight tabular-nums leading-none">
                          {formatInrNumber(plan.price)}
                        </span>
                      </div>
                      <span
                        className={`text-xs font-medium ${
                          isSelected ? 'text-blue-100/90' : 'text-slate-500'
                        }`}
                      >
                        / {durationShort}
                      </span>
                    </div>

                    {/* Short Tagline (consistent height so Select buttons align) */}
                    <p
                      className={`mt-2.5 text-[13px] leading-relaxed line-clamp-2 min-h-[2.5rem] ${
                        isSelected ? 'text-blue-100/95' : 'text-slate-500'
                      }`}
                    >
                      {tagline}
                    </p>

                    {/* Primary Card Action Button */}
                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        handleSelectPlan(plan.id);
                      }}
                      className={`mt-5 w-full py-2.5 px-4 rounded-xl text-xs font-bold tracking-wide transition-all cursor-pointer ${
                        isSelected
                          ? 'bg-white text-[#1d4ed8] border border-white shadow-sm'
                          : 'bg-slate-50 text-[#1d4ed8] border border-slate-200 group-hover:bg-[#eff6ff] group-hover:border-blue-200'
                      }`}
                    >
                      {isSelected ? '✓ Plan Selected' : `Choose ${plan.name}`}
                    </button>

                    {/* Structured Specs Pill Surface */}
                    <div
                      className={`mt-5 rounded-xl px-3.5 py-2.5 border space-y-2 text-xs ${
                        isSelected
                          ? 'bg-white/10 border-white/15'
                          : 'bg-slate-50/80 border-slate-100'
                      }`}
                    >
                      <div className="flex items-center justify-between">
                        <span className={isSelected ? 'text-blue-100' : 'text-slate-500'}>
                          Validity
                        </span>
                        <span className="font-semibold">{durationFull}</span>
                      </div>
                      <div className="flex items-center justify-between">
                        <span className={isSelected ? 'text-blue-100' : 'text-slate-500'}>
                          Payment Method
                        </span>
                        <span className="font-semibold">Razorpay Link</span>
                      </div>
                    </div>

                    {/* Plan Perks & Customer Benefits */}
                    <div className="mt-5 flex-1">
                      <div
                        className={`text-[10.5px] font-bold uppercase tracking-wider mb-3 ${
                          isSelected ? 'text-blue-100/90' : 'text-slate-400'
                        }`}
                      >
                        Included Perks
                      </div>
                      <ul
                        className={`space-y-2.5 text-[13px] leading-snug ${
                          isSelected ? 'text-blue-50' : 'text-slate-600'
                        }`}
                      >
                        {planPerks.map((perk) => (
                          <li key={perk} className="flex items-start gap-2.5">
                            <span
                              className={`w-4 h-4 rounded-full flex items-center justify-center shrink-0 mt-0.5 ${
                                isSelected
                                  ? 'bg-white/20 text-white'
                                  : 'bg-blue-50 text-[#2563eb]'
                              }`}
                            >
                              <svg
                                className="w-2.5 h-2.5"
                                fill="none"
                                stroke="currentColor"
                                viewBox="0 0 24 24"
                                aria-hidden="true"
                              >
                                <path
                                  strokeLinecap="round"
                                  strokeLinejoin="round"
                                  strokeWidth="3"
                                  d="M5 13l4 4L19 7"
                                />
                              </svg>
                            </span>
                            <span>{perk}</span>
                          </li>
                        ))}
                      </ul>
                    </div>
                  </div>
                );
              })}
            </div>
          )}

          {errors.planId && (
            <p className="text-xs font-medium text-red-600">{errors.planId}</p>
          )}

          {/* Step 2 Footer */}
          <div className="bg-white border border-slate-200 rounded-xl px-5 py-4 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-3">
            <button
              type="button"
              disabled={isSubmitting}
              onClick={() => setStep(1)}
              className="px-5 py-2.5 text-sm font-semibold text-[#334155] bg-white border border-[#cbd5e1] rounded-lg hover:bg-slate-50 transition cursor-pointer disabled:opacity-50"
            >
              ← Back to Member Info
            </button>

            <div className="flex flex-col sm:flex-row sm:items-center gap-3">
              {selectedPlan && (
                <div className="text-xs text-slate-600 text-right">
                  Selected:{' '}
                  <strong className="text-[#0f172a]">{selectedPlan.name}</strong>{' '}
                  <span className="font-semibold text-[#2563eb] tabular-nums">
                    ({formatInr(selectedPlan.price)})
                  </span>
                </div>
              )}
              <button
                type="submit"
                disabled={isSubmitting || plansLoading || plans.length === 0 || !formData.planId}
                className="px-6 py-2.5 text-sm font-semibold text-white bg-[#2563eb] hover:bg-[#1d4ed8] active:bg-[#1e40af] disabled:opacity-50 disabled:cursor-not-allowed rounded-lg transition shadow-sm inline-flex items-center justify-center gap-2 cursor-pointer border-none"
              >
                {isSubmitting ? (
                  <>
                    <svg className="w-4 h-4 animate-spin text-white" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5">
                      <circle cx="12" cy="12" r="10" strokeOpacity="0.25" stroke="currentColor" />
                      <path d="M12 2a10 10 0 0 1 10 10" />
                    </svg>
                    <span>Creating member...</span>
                  </>
                ) : (
                  <span>Create Member</span>
                )}
              </button>
            </div>
          </div>
        </form>
      )}
    </div>
  );
};

export default CreateCustomer;
