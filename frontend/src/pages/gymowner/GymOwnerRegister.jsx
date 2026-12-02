import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useToast } from '../../components/common/useToast';
import { authApi } from '../../api/auth';

const inputClassName =
  'w-full h-11 sm:h-10 px-3 rounded-md border border-zinc-300 bg-white text-base sm:text-sm text-zinc-900 placeholder:text-zinc-400 scroll-mb-20 focus:outline-none focus:border-zinc-900 focus:ring-1 focus:ring-zinc-900 disabled:bg-zinc-100 disabled:text-zinc-500 transition-colors';

const labelClassName = 'block text-xs font-medium text-zinc-700 mb-1.5';

const primaryButtonClassName =
  'w-full sm:w-auto h-11 sm:h-10 px-5 rounded-md bg-zinc-900 hover:bg-zinc-800 active:bg-zinc-950 text-white text-sm font-medium transition-colors disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2 cursor-pointer';

const backButtonClassName =
  'w-full sm:w-auto h-10 px-3 sm:px-0 rounded-md border border-zinc-200 sm:border-0 text-xs font-medium text-zinc-600 hover:text-zinc-900 hover:bg-zinc-50 sm:hover:bg-transparent transition-colors cursor-pointer flex items-center justify-center sm:justify-start gap-1.5';

const GymOwnerRegister = () => {
  const { showToast } = useToast();

  const [step, setStep] = useState(1);
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);

  const [formData, setFormData] = useState({
    // Step 1: Gym Verification / Registration Code
    gymRegistrationNumber: '',
    gymName: '',
    gymEmail: '',
    gymPhoneNumber: '',

    // Step 2: Gym Address Details (Single Address as requested)
    registeredAddress: '',
    city: '',
    state: '',
    country: 'India',
    pinCode: '',
    websiteUrl: '',

    // Step 3: Gym Owner Account Credentials
    firstName: '',
    lastName: '',
    ownerEmail: '',
    ownerPhoneNumber: '',
    password: '',
    confirmPassword: '',
    agreeTerms: true
  });

  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [fieldErrors, setFieldErrors] = useState([]);
  const [success, setSuccess] = useState(false);

  const handleChange = (e) => {
    const { name, value, type, checked } = e.target;
    setFormData((prev) => ({
      ...prev,
      [name]: type === 'checkbox' ? checked : value
    }));
  };

  const handleNextFromStep1 = (e) => {
    e.preventDefault();
    if (!formData.gymName.trim()) {
      setError('Please provide your Gym Business Name.');
      return;
    }
    if (!formData.gymEmail.trim()) {
      setError('Please provide your Gym Official Email.');
      return;
    }
    if (!formData.gymPhoneNumber.trim()) {
      setError('Please provide your Gym Phone Number.');
      return;
    }
    setError('');
    setFieldErrors([]);
    setStep(2);
  };

  const handleNextFromStep2 = (e) => {
    e.preventDefault();
    if (!formData.registeredAddress.trim()) {
      setError('Please enter your Gym Registered Address.');
      return;
    }
    if (!formData.pinCode.trim()) {
      setError('Please enter the Pincode / Postal Code.');
      return;
    }
    if (!formData.city.trim()) {
      setError('Please enter the City.');
      return;
    }
    setError('');
    setFieldErrors([]);
    setStep(3);
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setFieldErrors([]);

    if (!formData.firstName.trim() || !formData.lastName.trim()) {
      setError('Please enter Gym Owner first and last name.');
      return;
    }
    if (!formData.ownerEmail.trim()) {
      setError('Please enter Gym Owner login email.');
      return;
    }
    if (!formData.password) {
      setError('Please create a password for your account.');
      return;
    }
    if (formData.password !== formData.confirmPassword) {
      setError('Passwords do not match.');
      return;
    }
    if (formData.password.length < 6) {
      setError('Password must be at least 6 characters.');
      return;
    }
    if (!formData.agreeTerms) {
      setError('Please agree to the platform Terms & Conditions.');
      return;
    }

    setIsSubmitting(true);

    try {
      // Direct request payload for POST /api/user/gym-register
      const payload = {
        gymName: formData.gymName.trim(),
        gymRegistrationNumber: formData.gymRegistrationNumber?.trim() || null,
        gymEmail: formData.gymEmail.trim(),
        gymPhoneNumber: formData.gymPhoneNumber.trim(),
        addressLine1: formData.registeredAddress.trim(),
        addressLine2: null,
        city: formData.city.trim(),
        state: formData.state?.trim() || 'Default State',
        country: formData.country || 'India',
        pinCode: formData.pinCode.trim(),
        websiteUrl: formData.websiteUrl?.trim() || null,
        firstName: formData.firstName.trim(),
        lastName: formData.lastName.trim(),
        ownerEmail: formData.ownerEmail.trim(),
        ownerPhoneNumber: formData.ownerPhoneNumber?.trim() || formData.gymPhoneNumber.trim(),
        password: formData.password,
        confirmPassword: formData.confirmPassword
      };

      const result = await authApi.registerGym(payload);

      if (result.success) {
        setSuccess(true);
        showToast('Gym registration submitted! SuperAdmin approval is pending.');
      } else {
        setError(result.message || 'Failed to submit registration.');
        if (result.errors && result.errors.length > 0) {
          setFieldErrors(result.errors);
        }
      }
    } catch (err) {
      setError(err?.message || 'An unexpected error occurred. Please try again.');
    } finally {
      setIsSubmitting(false);
    }
  };

  const renderShell = (content) => (
    <div className="min-h-dvh bg-white sm:bg-stone-100 text-zinc-900 flex flex-col sm:justify-center sm:px-6 sm:py-10">
      <div className="w-full flex-1 sm:flex-none sm:max-w-xl sm:mx-auto bg-white sm:border sm:border-zinc-200 sm:rounded-xl px-5 py-6 sm:p-8 lg:p-10 sm:shadow-sm flex flex-col justify-between sm:block">
        {content}
      </div>
    </div>
  );

  if (success) {
    return renderShell(
      <div className="space-y-6">
        <div className="space-y-2">
          <div className="w-11 h-11 rounded-full bg-emerald-50 text-emerald-700 border border-emerald-200 flex items-center justify-center text-lg font-semibold">
            ✓
          </div>
          <h1 className="text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900">
            Registration Submitted
          </h1>
          <p className="text-xs sm:text-sm text-zinc-600 leading-relaxed">
            Your gym <strong className="text-zinc-900 font-semibold">{formData.gymName}</strong> and owner profile have been created in{' '}
            <span className="inline-block text-amber-900 bg-amber-50 px-2 py-0.5 rounded font-medium border border-amber-300 text-xs">
              Pending
            </span>{' '}
            status.
          </p>
        </div>

        <div className="bg-stone-50 border border-zinc-200 rounded-md p-4 text-xs space-y-2.5 text-zinc-600">
          <div className="flex flex-col sm:flex-row sm:justify-between gap-0.5 py-1.5 border-b border-zinc-200">
            <span className="font-medium text-zinc-500">Gym Name</span>
            <span className="font-semibold text-zinc-900 break-words">{formData.gymName}</span>
          </div>
          <div className="flex flex-col sm:flex-row sm:justify-between gap-0.5 py-1.5 border-b border-zinc-200">
            <span className="font-medium text-zinc-500">Gym Contact</span>
            <span className="text-zinc-900 break-all sm:text-right">
              {formData.gymEmail} · {formData.gymPhoneNumber}
            </span>
          </div>
          <div className="flex flex-col sm:flex-row sm:justify-between gap-0.5 py-1.5 border-b border-zinc-200">
            <span className="font-medium text-zinc-500">Registered Address</span>
            <span className="text-zinc-900 sm:text-right break-words">
              {formData.registeredAddress}, {formData.city} - {formData.pinCode}
            </span>
          </div>
          <div className="flex flex-col sm:flex-row sm:justify-between gap-0.5 py-1.5 border-b border-zinc-200">
            <span className="font-medium text-zinc-500">Owner Account</span>
            <span className="font-semibold text-zinc-900 sm:text-right break-all">
              {formData.firstName} {formData.lastName} ({formData.ownerEmail})
            </span>
          </div>
          <div className="flex flex-col sm:flex-row sm:justify-between gap-0.5 pt-1">
            <span className="font-medium text-zinc-500">Account Access</span>
            <span className="text-amber-800 font-medium">Inactive (Awaiting SuperAdmin approval)</span>
          </div>
        </div>

        <div className="pt-1">
          <Link
            to="/login"
            className="w-full sm:w-auto inline-flex h-11 sm:h-10 items-center justify-center rounded-md bg-zinc-900 hover:bg-zinc-800 active:bg-zinc-950 text-white text-sm font-medium px-6 transition-colors"
          >
            Back to Sign in
          </Link>
        </div>
      </div>
    );
  }

  return renderShell(
    <div>
      {/* Top Header */}
      <div className="mb-6">
        <h1 className="text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900">
          Register your gym
        </h1>
        <p className="mt-1.5 text-xs sm:text-sm text-zinc-600">
          Already registered?{' '}
          <Link
            to="/login"
            className="font-medium text-zinc-900 underline underline-offset-2 hover:text-zinc-700"
          >
            Sign in to gym portal
          </Link>
        </p>
      </div>

      {/* Interactive Breadcrumb Stepper */}
      <div className="flex items-center gap-2 sm:gap-3 mb-6 text-xs font-medium text-zinc-500 flex-wrap">
        {/* Step 1 Button */}
        <button
          type="button"
          onClick={() => setStep(1)}
          className="flex items-center gap-1.5 bg-transparent border-none cursor-pointer p-0"
        >
          {step > 1 ? (
            <span className="w-5 h-5 rounded-full bg-emerald-600 text-white flex items-center justify-center text-[11px] font-semibold">
              ✓
            </span>
          ) : (
            <span className="w-5 h-5 rounded-full bg-zinc-900 text-white flex items-center justify-center text-[11px] font-semibold">
              1
            </span>
          )}
          <span className={step === 1 ? 'font-semibold text-zinc-900' : step > 1 ? 'text-zinc-900 hover:underline' : ''}>
            Gym Info
          </span>
        </button>

        <div className={`w-5 sm:w-10 h-px transition-colors ${step >= 2 ? 'bg-emerald-600' : 'bg-zinc-300'}`} />

        {/* Step 2 Button */}
        <button
          type="button"
          onClick={() => {
            if (formData.gymName && formData.gymEmail) setStep(2);
          }}
          className="flex items-center gap-1.5 bg-transparent border-none cursor-pointer p-0"
        >
          {step > 2 ? (
            <span className="w-5 h-5 rounded-full bg-emerald-600 text-white flex items-center justify-center text-[11px] font-semibold">
              ✓
            </span>
          ) : step === 2 ? (
            <span className="w-5 h-5 rounded-full bg-zinc-900 text-white flex items-center justify-center text-[11px] font-semibold">
              2
            </span>
          ) : (
            <span className="w-5 h-5 rounded-full bg-zinc-200 text-zinc-600 flex items-center justify-center text-[11px] font-semibold">
              2
            </span>
          )}
          <span className={step === 2 ? 'font-semibold text-zinc-900' : step > 2 ? 'text-zinc-900 hover:underline' : ''}>
            Address
          </span>
        </button>

        <div className={`w-5 sm:w-10 h-px transition-colors ${step >= 3 ? 'bg-emerald-600' : 'bg-zinc-300'}`} />

        {/* Step 3 Button */}
        <button
          type="button"
          onClick={() => {
            if (formData.gymName && formData.gymEmail && formData.registeredAddress) setStep(3);
          }}
          className="flex items-center gap-1.5 bg-transparent border-none cursor-pointer p-0"
        >
          <span
            className={`w-5 h-5 rounded-full flex items-center justify-center text-[11px] font-semibold ${
              step === 3 ? 'bg-zinc-900 text-white' : 'bg-zinc-200 text-zinc-600'
            }`}
          >
            3
          </span>
          <span className={step === 3 ? 'font-semibold text-zinc-900' : ''}>
            Credentials
          </span>
        </button>
      </div>

      {/* Multi-Step Interactive Form */}
      <div className="w-full">
        {error && (
          <div
            role="alert"
            className="mb-5 rounded-md border border-red-300 bg-red-50 px-3.5 py-2.5 text-xs text-red-800 leading-relaxed"
          >
            <div className="font-medium">{error}</div>
            {fieldErrors.length > 0 && (
              <ul className="mt-1.5 list-disc list-inside space-y-0.5">
                {fieldErrors.map((err, i) => (
                  <li key={i}>{err}</li>
                ))}
              </ul>
            )}
          </div>
        )}

        {/* STEP 1: Gym Information */}
        {step === 1 && (
          <form onSubmit={handleNextFromStep1} className="space-y-4">
            <div className="pb-1">
              <h2 className="text-sm font-semibold text-zinc-900">Gym Business Information</h2>
              <p className="text-xs text-zinc-500 mt-0.5">
                Enter your gym facility details to begin onboarding.
              </p>
            </div>

            <div>
              <label htmlFor="gym-name" className={labelClassName}>
                Gym Name *
              </label>
              <input
                id="gym-name"
                type="text"
                name="gymName"
                value={formData.gymName}
                onChange={handleChange}
                placeholder="e.g. Iron Fitness Hub"
                required
                className={inputClassName}
              />
            </div>

            <div>
              <label htmlFor="gym-reg-number" className={labelClassName}>
                Business Registration / License Code
              </label>
              <input
                id="gym-reg-number"
                type="text"
                name="gymRegistrationNumber"
                value={formData.gymRegistrationNumber}
                onChange={handleChange}
                placeholder="e.g. GYM-IND-2024-8891 (optional)"
                className={inputClassName}
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label htmlFor="gym-official-email" className={labelClassName}>
                  Gym Official Email *
                </label>
                <input
                  id="gym-official-email"
                  type="email"
                  name="gymEmail"
                  value={formData.gymEmail}
                  onChange={handleChange}
                  placeholder="contact@ironfitness.com"
                  required
                  className={inputClassName}
                />
              </div>

              <div>
                <label htmlFor="gym-phone" className={labelClassName}>
                  Gym Phone Number *
                </label>
                <input
                  id="gym-phone"
                  type="tel"
                  name="gymPhoneNumber"
                  value={formData.gymPhoneNumber}
                  onChange={handleChange}
                  placeholder="+91 98765 43210"
                  required
                  className={inputClassName}
                />
              </div>
            </div>

            <div>
              <label htmlFor="gym-website" className={labelClassName}>
                Website URL
              </label>
              <input
                id="gym-website"
                type="url"
                name="websiteUrl"
                value={formData.websiteUrl}
                onChange={handleChange}
                placeholder="https://ironfitness.com (optional)"
                className={inputClassName}
              />
            </div>

            <div className="pt-2 flex justify-end">
              <button type="submit" className={primaryButtonClassName}>
                <span>Next: Gym Address</span>
                <span aria-hidden="true">→</span>
              </button>
            </div>
          </form>
        )}

        {/* STEP 2: Gym Address */}
        {step === 2 && (
          <form onSubmit={handleNextFromStep2} className="space-y-4">
            <div className="pb-1">
              <h2 className="text-sm font-semibold text-zinc-900">Gym Address Details</h2>
              <p className="text-xs text-zinc-500 mt-0.5">
                Provide the physical address where your gym facility is located.
              </p>
            </div>

            {/* Verified Gym Info Summary */}
            <div className="bg-stone-50 border border-zinc-200 rounded-md px-3.5 py-2.5 flex flex-wrap items-center justify-between gap-2 text-xs">
              <div className="min-w-0">
                <span className="text-zinc-500">Facility: </span>
                <strong className="text-zinc-900 font-medium">{formData.gymName || 'Gym Name'}</strong>
                {formData.gymRegistrationNumber && (
                  <span className="text-zinc-500 ml-1.5">({formData.gymRegistrationNumber})</span>
                )}
              </div>
            </div>

            <div>
              <label htmlFor="gym-address" className={labelClassName}>
                Registered Address *
              </label>
              <input
                id="gym-address"
                type="text"
                name="registeredAddress"
                value={formData.registeredAddress}
                onChange={handleChange}
                placeholder="Building No., Street, Floor, Landmark"
                required
                className={inputClassName}
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label htmlFor="gym-city" className={labelClassName}>
                  City *
                </label>
                <input
                  id="gym-city"
                  type="text"
                  name="city"
                  value={formData.city}
                  onChange={handleChange}
                  placeholder="e.g. Mumbai"
                  required
                  className={inputClassName}
                />
              </div>

              <div>
                <label htmlFor="gym-state" className={labelClassName}>
                  State
                </label>
                <input
                  id="gym-state"
                  type="text"
                  name="state"
                  value={formData.state}
                  onChange={handleChange}
                  placeholder="e.g. Maharashtra"
                  className={inputClassName}
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label htmlFor="gym-country" className={labelClassName}>
                  Country
                </label>
                <input
                  id="gym-country"
                  type="text"
                  name="country"
                  value={formData.country}
                  onChange={handleChange}
                  placeholder="India"
                  className={inputClassName}
                />
              </div>

              <div>
                <label htmlFor="gym-pincode" className={labelClassName}>
                  Pincode / Postal Code *
                </label>
                <input
                  id="gym-pincode"
                  type="text"
                  name="pinCode"
                  value={formData.pinCode}
                  onChange={handleChange}
                  placeholder="e.g. 400001"
                  required
                  className={inputClassName}
                />
              </div>
            </div>

            <div className="pt-3 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-2.5 border-t border-zinc-200">
              <button
                type="button"
                onClick={() => setStep(1)}
                className={backButtonClassName}
              >
                <span aria-hidden="true">←</span>
                <span>Back to Gym Info</span>
              </button>

              <button type="submit" className={primaryButtonClassName}>
                <span>Next: Owner Credentials</span>
                <span aria-hidden="true">→</span>
              </button>
            </div>
          </form>
        )}

        {/* STEP 3: Gym Owner Account Details */}
        {step === 3 && (
          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="pb-1">
              <h2 className="text-sm font-semibold text-zinc-900">Gym Owner Credentials</h2>
              <p className="text-xs text-zinc-500 mt-0.5">
                Set up the administrator account for your gym workspace.
              </p>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label htmlFor="owner-first-name" className={labelClassName}>
                  Owner First Name *
                </label>
                <input
                  id="owner-first-name"
                  type="text"
                  name="firstName"
                  value={formData.firstName}
                  onChange={handleChange}
                  placeholder="e.g. Rahul"
                  required
                  disabled={isSubmitting}
                  className={inputClassName}
                />
              </div>

              <div>
                <label htmlFor="owner-last-name" className={labelClassName}>
                  Owner Last Name *
                </label>
                <input
                  id="owner-last-name"
                  type="text"
                  name="lastName"
                  value={formData.lastName}
                  onChange={handleChange}
                  placeholder="e.g. Sharma"
                  required
                  disabled={isSubmitting}
                  className={inputClassName}
                />
              </div>
            </div>

            <div>
              <label htmlFor="owner-email" className={labelClassName}>
                Owner Login Email *
              </label>
              <input
                id="owner-email"
                type="email"
                name="ownerEmail"
                autoComplete="username"
                value={formData.ownerEmail}
                onChange={handleChange}
                placeholder="e.g. rahul@ironfitness.com"
                required
                disabled={isSubmitting}
                className={inputClassName}
              />
            </div>

            <div>
              <label htmlFor="owner-phone" className={labelClassName}>
                Owner Phone Number
              </label>
              <input
                id="owner-phone"
                type="tel"
                name="ownerPhoneNumber"
                value={formData.ownerPhoneNumber}
                onChange={handleChange}
                placeholder="+91 98765 43210 (or same as gym phone)"
                disabled={isSubmitting}
                className={inputClassName}
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label htmlFor="owner-password" className={labelClassName}>
                  Password *
                </label>
                <div className="relative">
                  <input
                    id="owner-password"
                    type={showPassword ? 'text' : 'password'}
                    name="password"
                    autoComplete="new-password"
                    value={formData.password}
                    onChange={handleChange}
                    placeholder="Min. 6 characters"
                    required
                    disabled={isSubmitting}
                    className={`${inputClassName} pr-16 scroll-mb-24`}
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    disabled={isSubmitting}
                    className="absolute right-2 top-1/2 -translate-y-1/2 text-[11px] font-medium text-zinc-500 hover:text-zinc-900 px-2 py-1.5 cursor-pointer"
                  >
                    {showPassword ? 'Hide' : 'Show'}
                  </button>
                </div>
              </div>

              <div>
                <label htmlFor="owner-confirm-password" className={labelClassName}>
                  Confirm Password *
                </label>
                <div className="relative">
                  <input
                    id="owner-confirm-password"
                    type={showConfirmPassword ? 'text' : 'password'}
                    name="confirmPassword"
                    autoComplete="new-password"
                    value={formData.confirmPassword}
                    onChange={handleChange}
                    placeholder="Re-enter password"
                    required
                    disabled={isSubmitting}
                    className={`${inputClassName} pr-16 scroll-mb-24`}
                  />
                  <button
                    type="button"
                    onClick={() => setShowConfirmPassword((prev) => !prev)}
                    disabled={isSubmitting}
                    className="absolute right-2 top-1/2 -translate-y-1/2 text-[11px] font-medium text-zinc-500 hover:text-zinc-900 px-2 py-1.5 cursor-pointer"
                  >
                    {showConfirmPassword ? 'Hide' : 'Show'}
                  </button>
                </div>
              </div>
            </div>

            <div className="pt-1">
              <label className="flex items-start gap-2.5 text-xs text-zinc-600 cursor-pointer select-none">
                <input
                  type="checkbox"
                  name="agreeTerms"
                  checked={formData.agreeTerms}
                  onChange={handleChange}
                  disabled={isSubmitting}
                  className="mt-0.5 w-4 h-4 rounded border-zinc-300 accent-zinc-900 cursor-pointer shrink-0"
                />
                <span className="leading-relaxed">
                  I agree to the Gym Platform Terms &amp; Conditions and Privacy Policy.
                </span>
              </label>
            </div>

            <div className="pt-3 flex flex-col-reverse sm:flex-row sm:items-center sm:justify-between gap-2.5 border-t border-zinc-200">
              <button
                type="button"
                onClick={() => setStep(2)}
                disabled={isSubmitting}
                className={backButtonClassName}
              >
                <span aria-hidden="true">←</span>
                <span>Back to Address</span>
              </button>

              <button
                type="submit"
                disabled={isSubmitting}
                className={primaryButtonClassName}
              >
                {isSubmitting ? (
                  <>
                    <span className="h-3.5 w-3.5 rounded-full border-2 border-white/30 border-t-white animate-spin" />
                    <span>Registering Gym...</span>
                  </>
                ) : (
                  'Complete Registration'
                )}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
};

export default GymOwnerRegister;
