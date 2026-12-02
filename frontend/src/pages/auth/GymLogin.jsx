import { useState, useEffect } from "react";
import { Link, useNavigate, useLocation } from "react-router-dom";
import gymLoginBg from "../../assets/gym-login-bg.jpg";
import { authApi } from "../../api/auth";
import {
  getUserData,
  getUserRole,
  isAuthenticated,
  UserRole,
} from "../../utils/tokenStorage";

const GymLogin = () => {
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [rememberEmail, setRememberEmail] = useState(true);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState("");
  const [isPendingApproval, setIsPendingApproval] = useState(false);
  const [notificationDismissed, setNotificationDismissed] = useState(false);

  const isSessionExpired =
    new URLSearchParams(location.search).get("expired") === "true";
  const notification =
    !notificationDismissed && isSessionExpired
      ? "Your session timed out. Sign in again to continue."
      : "";

  useEffect(() => {
    const savedEmail = localStorage.getItem("gym_portal_last_email");
    if (savedEmail) {
      setEmail(savedEmail);
    }
  }, []);

  useEffect(() => {
    if (isAuthenticated()) {
      const role = getUserRole();
      if (role === UserRole.GymOwner) {
        navigate("/owner/dashboard", { replace: true });
      } else if (role === UserRole.Receptionist) {
        navigate("/receptionist/dashboard", { replace: true });
      } else if (role === UserRole.Member) {
        const user = getUserData();
        navigate(
          user?.mustChangePassword ? "/member/change-password" : "/member/dashboard",
          { replace: true }
        );
      }
    }
  }, [navigate]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setIsPendingApproval(false);
    setNotificationDismissed(true);
    setIsLoading(true);

    const trimmedEmail = email.trim();

    try {
      const result = await authApi.gymLogin(trimmedEmail, password);

      if (result.success) {
        if (rememberEmail) {
          localStorage.setItem("gym_portal_last_email", trimmedEmail);
        } else {
          localStorage.removeItem("gym_portal_last_email");
        }

        const roleNum = getUserRole();

        if (roleNum === UserRole.GymOwner) {
          const redirectTo =
            location.state?.from?.pathname || "/owner/dashboard";
          navigate(redirectTo, { replace: true });
        } else if (roleNum === UserRole.Receptionist) {
          navigate("/receptionist/dashboard", { replace: true });
        } else if (roleNum === UserRole.Member) {
          const mustChange = result.data?.user?.mustChangePassword;
          navigate(
            mustChange ? "/member/change-password" : "/member/dashboard",
            { replace: true }
          );
        } else {
          navigate("/owner/dashboard", { replace: true });
        }
      } else {
        const errMsg =
          result.message ||
          "Unable to sign in. Check your email and password and try again.";
        setError(errMsg);
        if (errMsg.toLowerCase().includes("pending")) {
          setIsPendingApproval(true);
        }
      }
    } catch (err) {
      setError(
        err.message || "Network or server error. Please try again in a moment."
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-dvh bg-stone-100 text-zinc-900 flex flex-col lg:flex-row">
      {/* Mobile & Tablet Hero Banner (Hidden on desktop where right column is shown) */}
      <div
        className="relative lg:hidden h-64 sm:h-76 w-full bg-black bg-cover bg-top bg-no-repeat text-zinc-100 px-5 py-7 sm:px-8 sm:py-8 flex flex-col justify-end shrink-0"
        style={{ backgroundImage: `url(${gymLoginBg})` }}
      >
        <div
          className="absolute inset-0 bg-gradient-to-t from-black/80 via-black/45 to-black/25"
          aria-hidden="true"
        />
        <div className="relative z-10 max-w-md pb-2 sm:pb-4">
          <h2 className="text-lg sm:text-xl font-medium tracking-tight text-white leading-snug">
            Built by Discipline. Defined by Strength.
          </h2>
          <p className="mt-1 text-xs sm:text-sm text-zinc-300 line-clamp-2">
            Owner management, front desk check-ins, and member access.
          </p>
        </div>
      </div>

      {/* Left Column: Sign-in Form */}
      <div className="relative z-10 flex-1 flex flex-col justify-between -mt-4 sm:-mt-6 lg:mt-0 rounded-t-2xl sm:rounded-xl lg:rounded-none bg-white sm:w-full sm:max-w-[440px] sm:mx-auto sm:mb-10 sm:flex-none lg:flex-1 lg:max-w-none lg:mx-0 lg:mb-0 px-5 pt-6 pb-6 sm:p-8 lg:px-16 lg:py-8 border-t sm:border lg:border-t-0 lg:border-b-0 lg:border-r border-zinc-200 shadow-sm lg:shadow-none">
        <div className="hidden lg:flex items-center justify-between">
          
        </div>

        <div className="w-full max-w-sm mx-auto lg:my-12">
          <div className="mb-6 sm:mb-7">
            <h1 className="text-xl sm:text-2xl font-semibold tracking-tight text-zinc-900">
              Sign in
            </h1>
            <p className="mt-1.5 text-xs sm:text-sm text-zinc-600">
              Use your assigned account for owner management, front desk check-ins,
              or member access.
            </p>
          </div>

          {notification && (
            <div
              role="status"
              className="mb-5 rounded-md border border-amber-300 bg-amber-50 px-3.5 py-2.5 text-xs text-amber-900 flex items-start justify-between gap-2"
            >
              <span>{notification}</span>
              <button
                type="button"
                onClick={() => setNotificationDismissed(true)}
                className="text-amber-700 hover:text-amber-950 font-medium shrink-0 cursor-pointer"
              >
                Dismiss
              </button>
            </div>
          )}

          {isPendingApproval ? (
            <div
              role="alert"
              className="mb-5 rounded-md border border-amber-300 bg-amber-50/90 p-4 text-xs text-amber-950 space-y-1.5"
            >
              <div className="font-semibold uppercase tracking-wide text-[11px] text-amber-800">
                Awaiting SuperAdmin Approval
              </div>
              <p className="leading-relaxed text-xs text-amber-900">
                Your gym registration is in the review queue. Access to the
                dashboard unlocks once an administrator approves your facility.
              </p>
            </div>
          ) : error ? (
            <div
              role="alert"
              className="mb-5 rounded-md border border-red-300 bg-red-50 px-3.5 py-2.5 text-xs text-red-800 leading-relaxed"
            >
              {error}
            </div>
          ) : null}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label
                htmlFor="gym-email"
                className="block text-xs font-medium text-zinc-700 mb-1.5"
              >
                Email:
              </label>
              <input
                id="gym-email"
                name="email"
                type="email"
                autoComplete="username"
                required
                disabled={isLoading}
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="name@gymclub.com"
                className="w-full h-11 sm:h-10 px-3 rounded-md border border-zinc-300 bg-white text-base sm:text-sm text-zinc-900 placeholder:text-zinc-400 scroll-mb-20 focus:outline-none focus:border-zinc-900 focus:ring-1 focus:ring-zinc-900 disabled:bg-zinc-100 disabled:text-zinc-500 transition-colors"
              />
            </div>

            <div>
              <div className="flex items-center justify-between mb-1.5">
                <label
                  htmlFor="gym-password"
                  className="block text-xs font-medium text-zinc-700"
                >
                  Password:
                </label>
                {/* <Link
                  to="/forgot-password"
                  className="text-xs text-zinc-600 hover:text-zinc-900 underline underline-offset-2"
                >
                  Reset password
                </Link> */}
              </div>
              <div className="relative">
                <input
                  id="gym-password"
                  name="password"
                  type={showPassword ? "text" : "password"}
                  autoComplete="current-password"
                  required
                  disabled={isLoading}
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Enter your password"
                  className="w-full h-11 sm:h-10 pl-3 pr-16 rounded-md border border-zinc-300 bg-white text-base sm:text-sm text-zinc-900 placeholder:text-zinc-400 scroll-mb-24 focus:outline-none focus:border-zinc-900 focus:ring-1 focus:ring-zinc-900 disabled:bg-zinc-100 disabled:text-zinc-500 transition-colors"
                />
                <button
                  type="button"
                  onClick={() => setShowPassword((prev) => !prev)}
                  disabled={isLoading}
                  className="absolute right-2 top-1/2 -translate-y-1/2 text-[11px] font-medium text-zinc-500 hover:text-zinc-900 px-2 py-1.5 cursor-pointer"
                >
                  {showPassword ? "Hide" : "Show"}
                </button>
              </div>
            </div>

            {/* <div className="flex items-center justify-between pt-0.5">
              <label className="inline-flex items-center gap-2 text-xs text-zinc-600 select-none cursor-pointer">
                <input
                  type="checkbox"
                  checked={rememberEmail}
                  onChange={(e) => setRememberEmail(e.target.checked)}
                  disabled={isLoading}
                  className="rounded border-zinc-300 text-zinc-900 focus:ring-zinc-900"
                />
                <span>Remember email on this device</span>
              </label>
            </div> */}

            <button
              type="submit"
              disabled={isLoading}
              className="w-full h-11 sm:h-10 mt-1 rounded-md bg-zinc-900 hover:bg-zinc-800 active:bg-zinc-950 text-white text-sm font-medium transition-colors disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center gap-2 cursor-pointer"
            >
              {isLoading ? (
                <>
                  <span className="h-3.5 w-3.5 rounded-full border-2 border-white/30 border-t-white animate-spin" />
                  <span>Verifying credentials...</span>
                </>
              ) : (
                "Sign in"
              )}
            </button>
          </form>

          <div className="mt-6 sm:mt-7 pt-5 border-t border-zinc-200 space-y-2 text-xs text-zinc-600">
            <p className="flex flex-wrap items-center gap-1">
              <span>New facility?</span>
              <Link
                to="/register"
                className="font-medium text-zinc-900 underline underline-offset-2 hover:text-zinc-700"
              >
                Register a gym
              </Link>
            </p>
            
          </div>
        </div>

        <div className="hidden lg:flex text-[11px] text-zinc-400 items-center justify-between">
        </div>
      </div>

      {/* Right Column: Operational Context (Hidden on small screens for fast mobile login) */}
      <div
        className="relative hidden lg:flex lg:w-[44%] xl:w-[46%] flex-col justify-between bg-black bg-cover bg-no-repeat text-zinc-100 p-12 xl:p-16"
        style={{ backgroundImage: `url(${gymLoginBg})`, backgroundPosition: "center 40px" }}
      >
        <div className="absolute inset-0 bg-black/45" aria-hidden="true" />

        <div className="relative z-10 space-y-8 my-auto py-8">
          <div>
            <h2 className="text-2xl font-medium tracking-tight text-white leading-snug">
              Built by Discipline. Defined by Strength.
            </h2>
            <p className="mt-2.5 text-sm text-zinc-300 leading-relaxed max-w-md">
Push your limits, build your physique, and unlock your true potential. Every rep brings you closer to a stronger version of yourself.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
};

export default GymLogin;