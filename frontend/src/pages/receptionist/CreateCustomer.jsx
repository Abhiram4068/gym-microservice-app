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

const CREATE_CUSTOMER_DRAFT_KEY = 'gym_create_customer_draft_v1';

const getInitialFormData = () => ({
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

const loadDraft = () => {
  try {
    const raw = sessionStorage.getItem(CREATE_CUSTOMER_DRAFT_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (!parsed || typeof parsed !== 'object') return null;
    return parsed;
  } catch {
    return null;
  }
};

const CreateCustomer = () => {
  const navigate = useNavigate();
  const { showToast } = useToast();

  const [step, setStep] = useState(() => {
    const draft = loadDraft();
    const savedStep = Number(draft?.step);
    return savedStep >= 1 && savedStep <= 3 ? savedStep : 1;
  });
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [plans, setPlans] = useState([]);
  const [plansLoading, setPlansLoading] = useState(true);
  const [unitFilter, setUnitFilter] = useState('all'); // 'all' | '1' | '2' | '3'

  const [formData, setFormData] = useState(() => {
    const draft = loadDraft();
    return draft?.formData ? { ...getInitialFormData(), ...draft.formData } : getInitialFormData();
  });

  const [errors, setErrors] = useState({});

  useEffect(() => {
    try {
      sessionStorage.setItem(
        CREATE_CUSTOMER_DRAFT_KEY,
        JSON.stringify({ step, formData })
      );
    } catch {
      // Ignore storage quota errors
    }
  }, [step, formData]);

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
      setStep(1);
      showToast('Please complete the required member details before choosing a plan.', 'error');
      return;
    }
    setStep(2);
  };

  const handleGoToStep3 = (e) => {
    if (e) e.preventDefault();
    const step1Errors = validateMemberInfo();
    if (Object.keys(step1Errors).length > 0) {
      setErrors(step1Errors);
      setStep(1);
      showToast('Please complete the required member details first.', 'error');
      return;
    }
    if (!formData.planId) {
      setErrors((prev) => ({ ...prev, planId: 'Please select a membership plan.' }));
      setStep(2);
      showToast('Please select a membership plan to continue.', 'error');
      return;
    }
    setStep(3);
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

      try {
        sessionStorage.removeItem(CREATE_CUSTOMER_DRAFT_KEY);
      } catch {
        // Ignore storage errors
      }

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
    <div className="pb-16">
      {/* Page Header */}
      <div className="mb-6">
        <h1 className="text-2xl sm:text-xl font-extrabold tracking-tight text-[#0f172a]">
          Create a new member
        </h1>
        <p className="text-xs sm:text-xs text-[#64748b] mt-1">
          Complete the member profile, then choose a membership plan configured by your gym owner.
        </p>
      </div>

      {/* 3. Step Tabs */}
      <div className="flex items-center gap-6 border-b border-slate-200">
        <button
          type="button"
          onClick={() => setStep(1)}
          className={`pb-3 text-xs tracking-tight transition cursor-pointer bg-transparent border-x-0 border-t-0 border-b-2 flex items-center gap-2 ${
            step === 1
              ? 'border-zinc-900 text-zinc-900 font-semibold'
              : 'border-transparent text-slate-500 hover:text-slate-800 font-medium'
          }`}
        >
          <span className=" text-[11px] text-slate-400">
            {step > 1 ? '✓' : '01'}
          </span>
          <span>Member Information</span>
        </button>

        <button
          type="button"
          onClick={handleGoToStep2}
          className={`pb-3 text-xs tracking-tight transition cursor-pointer bg-transparent border-x-0 border-t-0 border-b-2 flex items-center gap-2 ${
            step === 2
              ? 'border-zinc-900 text-zinc-900 font-semibold'
              : 'border-transparent text-slate-500 hover:text-slate-800 font-medium'
          }`}
        >
          <span className=" text-[11px] text-slate-400">
            {step > 2 ? '✓' : '02'}
          </span>
          <span>Plan Details</span>
        </button>

        <button
          type="button"
          onClick={handleGoToStep3}
          className={`pb-3 text-xs tracking-tight transition cursor-pointer bg-transparent border-x-0 border-t-0 border-b-2 flex items-center gap-2 ${
            step === 3
              ? 'border-zinc-900 text-zinc-900 font-semibold'
              : 'border-transparent text-slate-500 hover:text-slate-800 font-medium'
          }`}
        >
          <span className=" text-[11px] text-slate-400">03</span>
          <span>Review &amp; Confirm</span>
        </button>
      </div>

      {/* 4. Tab 1: Member Information */}
      {step === 1 && (
        <form onSubmit={handleGoToStep2} className="  p-6 sm:p-8 shadow-2xs space-y-4">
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
              className="px-5 py-2.5 text-sm font-semibold text-[#334155] bg-white border border-[#cbd5e1] rounded-sm hover:bg-slate-50 transition cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              className="px-6 py-2.5 text-sm font-semibold text-white bg-[#2563eb] hover:bg-[#1d4ed8] active:bg-[#1e40af] rounded-sm transition shadow-sm inline-flex items-center justify-center gap-2 cursor-pointer border-none"
            >
              <span>Next: Plan Details</span>
              <span aria-hidden="true">→</span>
            </button>
          </div>
        </form>
      )}

      {/* 5. Tab 2: Plan Details (Pricing Card Comparison Grid) */}
      {step === 2 && (
        <form onSubmit={handleGoToStep3} className="space-y-6 mt-6">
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
                    className={`rounded-lg p-6 flex flex-col bg-white transition cursor-pointer select-none focus:outline-none focus-visible:ring-2 focus-visible:ring-zinc-900 ${
                      isSelected
                        ? 'border-2 border-zinc-900 ring-1 ring-zinc-900/5'
                        : 'border border-slate-200 hover:border-slate-400'
                    }`}
                  >
                    {/* Plan Header */}
                    <div className="flex items-center justify-between gap-3">
                      <h3 className="text-sm font-semibold text-slate-900 tracking-tight">
                        {plan.name}
                      </h3>
                    </div>

                    {/* Price */}
                    <div className="mt-4 flex items-baseline gap-1.5">
                      <span className="text-3xl font-bold tracking-tight text-slate-900 tabular-nums leading-none">
                        ₹{formatInrNumber(plan.price)}
                      </span>
                      <span className="text-xs font-medium text-slate-500">
                        / {durationShort}
                      </span>
                    </div>

                    {/* Tagline */}
                    <p className="mt-2.5 text-xs text-slate-500 leading-relaxed line-clamp-2 min-h-[2.25rem]">
                      {tagline}
                    </p>

                    {/* Primary Card Action Button */}
                    <button
                      type="button"
                      onClick={(e) => {
                        e.stopPropagation();
                        handleSelectPlan(plan.id);
                      }}
                      className={`mt-5 w-full py-2 px-3.5 rounded-md text-xs font-semibold transition cursor-pointer ${
                        isSelected
                          ? 'bg-zinc-900 text-white border border-zinc-900'
                          : 'bg-white text-slate-800 border border-slate-300 hover:bg-slate-50'
                      }`}
                    >
                      {isSelected ? '✓ Plan Selected' : `Select ${plan.name}`}
                    </button>

                    {/* Divider & Metadata */}
                    <div className="mt-5 pt-4 border-t border-slate-200 space-y-2 text-xs">
                      <div className="flex items-center justify-between">
                        <span className="text-slate-500">Plan Validity</span>
                        <span className="font-medium text-slate-900">{durationFull}</span>
                      </div>
                    </div>

                    {/* Included Perks */}
                    <div className="mt-4 pt-4 border-t border-slate-100 flex-1">
                      <div className="text-[11px] font-semibold text-slate-700 mb-2.5">
                        What&apos;s included
                      </div>
                      <ul className="space-y-2 text-xs text-slate-600">
                        {planPerks.map((perk) => (
                          <li key={perk} className="flex items-start gap-2">
                            <svg
                              className="w-3.5 h-3.5 text-emerald-600 shrink-0 mt-0.5"
                              fill="none"
                              stroke="currentColor"
                              viewBox="0 0 24 24"
                              aria-hidden="true"
                            >
                              <path
                                strokeLinecap="round"
                                strokeLinejoin="round"
                                strokeWidth="2.5"
                                d="M5 13l4 4L19 7"
                              />
                            </svg>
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
          <div className="   px-5 py-4 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-3">
            <button
              type="button"
              disabled={isSubmitting}
              onClick={() => setStep(1)}
              className="text-xs font-medium text-[#475467] hover:text-[#101828] hover:underline bg-transparent border-none p-0 transition cursor-pointer disabled:opacity-50"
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
                disabled={plansLoading || plans.length === 0 || !formData.planId}
                className="px-6 py-2.5 text-sm font-semibold text-white bg-[#2563eb] hover:bg-[#1d4ed8] active:bg-[#1e40af] disabled:opacity-50 disabled:cursor-not-allowed rounded-sm transition shadow-sm inline-flex items-center justify-center gap-2 cursor-pointer border-none"
              >
                <span>Review &amp; Confirm</span>
                <span>→</span>
              </button>
            </div>
          </div>
        </form>
      )}

      {/* 6. Tab 3: Review & Confirm Summary */}
      {step === 3 && (
        <form onSubmit={handleSubmit} className="space-y-5 mt-6">
          {/* Member Information Summary */}
          <div className=" p-6">
            <div className="flex items-center justify-between pb-3 mb-4 border-b border-slate-200">
              <div>
                <h2 className="text-sm font-semibold text-slate-900">Member Information</h2>
                <p className="text-xs text-slate-500 mt-0.5">Verify the customer profile and contact details.</p>
              </div>
              <button
                type="button"
                onClick={() => setStep(1)}
                className="text-xs font-medium text-[#2563eb] hover:underline bg-transparent border-none p-0 cursor-pointer"
              >
                Edit
              </button>
            </div>

            <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-x-6 gap-y-4 text-xs">
              <div>
                <dt className="text-slate-500">Full Name</dt>
                <dd className="font-semibold text-slate-900 mt-1">{memberDisplayName || '—'}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Email Address</dt>
                <dd className="font-semibold text-slate-900 mt-1">{formData.email || '—'}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Phone Number</dt>
                <dd className="font-semibold text-slate-900 tabular-nums mt-1">{formData.phoneNumber || '—'}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Date of Birth</dt>
                <dd className="font-semibold text-slate-900 tabular-nums mt-1">{formData.dateOfBirth || '—'}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Gender</dt>
                <dd className="font-semibold text-slate-900 mt-1">
                  {GENDER_OPTIONS.find((g) => g.value === formData.gender)?.label || '—'}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Joining Date</dt>
                <dd className="font-semibold text-slate-900 tabular-nums mt-1">{formData.joiningDate || '—'}</dd>
              </div>
              <div>
                <dt className="text-slate-500">Emergency Contact</dt>
                <dd className="font-semibold text-slate-900 mt-1">
                  {[formData.emergencyContactName, formData.emergencyContactRelation].filter(Boolean).join(' · ') || '—'}
                </dd>
              </div>
              <div>
                <dt className="text-slate-500">Emergency Phone</dt>
                <dd className="font-semibold text-slate-900 tabular-nums mt-1">{formData.emergencyContactPhone || '—'}</dd>
              </div>
              <div className="sm:col-span-2 lg:col-span-3 pt-2 border-t border-slate-100">
                <dt className="text-slate-500">Address</dt>
                <dd className="font-medium text-slate-900 mt-1">{formData.address || '—'}</dd>
              </div>
            </dl>
          </div>

          {/* Selected Plan Summary */}
          <div className=" p-6">
            <div className="flex items-center justify-between pb-3 mb-4 border-b border-slate-200">
              <div>
                <h2 className="text-sm font-semibold text-slate-900">Selected Membership Plan</h2>
                <p className="text-xs text-slate-500 mt-0.5">Membership pricing, validity, and included benefits.</p>
              </div>
              <button
                type="button"
                onClick={() => setStep(2)}
                className="text-xs font-medium text-[#2563eb] hover:underline bg-transparent border-none p-0 cursor-pointer"
              >
                Change Plan
              </button>
            </div>

            {selectedPlan ? (
              <div className="space-y-4 text-xs">
                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                  <div>
                    <div className="text-slate-500">Plan Name</div>
                    <div className="font-semibold text-slate-900 mt-1">{selectedPlan.name}</div>
                  </div>
                  <div>
                    <div className="text-slate-500">Validity</div>
                    <div className="font-semibold text-slate-900 mt-1">
                      {formatDurationFull(selectedPlan.durationValue, selectedPlan.durationUnit)}
                    </div>
                  </div>
                  <div>
                    <div className="text-slate-500">Payment Method</div>
                    <div className="font-semibold text-slate-900 mt-1">Razorpay Link</div>
                  </div>
                  <div>
                    <div className="text-slate-500">Total Amount</div>
                    <div className="text-base font-bold text-slate-900 tabular-nums mt-0.5">
                      {formatInr(selectedPlan.price)}
                    </div>
                  </div>
                </div>

                {selectedPlan.description && (
                  <div className="pt-3 border-t border-slate-100">
                    <div className="text-slate-500">Description</div>
                    <div className="text-slate-700 mt-1">{selectedPlan.description}</div>
                  </div>
                )}

                <div className="pt-3 border-t border-slate-100">
                  <div className="text-slate-500 mb-2">Included Perks</div>
                  <ul className="grid grid-cols-1 sm:grid-cols-2 gap-1.5 text-slate-700">
                    {resolvePlanPerks(
                      selectedPlan,
                      formatDurationFull(selectedPlan.durationValue, selectedPlan.durationUnit)
                    ).map((perk) => (
                      <li key={perk} className="flex items-center gap-2">
                        <span className="text-emerald-600 font-bold">✓</span>
                        <span>{perk}</span>
                      </li>
                    ))}
                  </ul>
                </div>
              </div>
            ) : (
              <p className="text-xs text-amber-700">No plan selected. Click &ldquo;Change Plan&rdquo; to pick one.</p>
            )}
          </div>

          {/* Step 3 Footer */}
          <div className=" px-5 py-4 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-3">
            <button
              type="button"
              disabled={isSubmitting}
              onClick={() => setStep(2)}
              className="text-xs font-medium text-[#475467] hover:text-[#101828] hover:underline p-0 transition cursor-pointer disabled:opacity-50"
            >
              ← Back to Plans
            </button>

            <button
              type="submit"
              disabled={isSubmitting || !selectedPlan}
              className="px-6 py-2.5 text-sm font-semibold text-white bg-[#2563eb] hover:bg-[#1d4ed8] active:bg-[#1e40af] disabled:opacity-50 disabled:cursor-not-allowed rounded-sm transition shadow-sm inline-flex items-center justify-center gap-2 cursor-pointer border-none"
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
                <span>Confirm &amp; Create Member</span>
              )}
            </button>
          </div>
        </form>
      )}
    </div>
  );
};

export default CreateCustomer;
