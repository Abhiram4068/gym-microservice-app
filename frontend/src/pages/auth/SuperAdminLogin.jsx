import { useState, useEffect } from "react";
import { useNavigate, useLocation } from "react-router-dom";
import { authApi } from "../../api/auth";
import {
  getUserRole,
  isAuthenticated,
  UserRole,
} from "../../utils/tokenStorage";

const SuperAdminLogin = () => {
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState("admin@gymapp.com");
  const [password, setPassword] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState("");
  const [notificationDismissed, setNotificationDismissed] = useState(false);

  const isSessionExpired = new URLSearchParams(location.search).get("expired") === "true";
  const notification = !notificationDismissed && isSessionExpired
    ? "Your session has expired. Please log in again."
    : "";

  // Redirect if already logged in as SuperAdmin
  useEffect(() => {
    if (isAuthenticated()) {
      const role = getUserRole();
      if (role === UserRole.SuperAdmin) {
        navigate("/admin/dashboard", { replace: true });
      }
    }
  }, [navigate]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError("");
    setNotificationDismissed(true);
    setIsLoading(true);

    try {
      const result = await authApi.adminLogin(email.trim(), password);

      if (result.success) {
        const roleNum = getUserRole();

        if (roleNum === UserRole.SuperAdmin) {
          const redirectTo =
            location.state?.from?.pathname || "/admin/dashboard";
          navigate(redirectTo, { replace: true });
        } else {
          setError("User authenticated, but role is not authorized for Super Admin portal.");
        }
      } else {
        setError(result.message);
      }
    } catch (err) {
      setError(
        err.message || "An unexpected error occurred. Please try again.",
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-gray-200 flex justify-center pt-6">
      <form onSubmit={handleSubmit} className="flex flex-col gap-2 text-xs">
        {notification && <p>{notification}</p>}
        {error && <p>{error}</p>}

        <div className="flex items-center gap-2">
          <label htmlFor="email" className="w-16 text-right">
            Email:
          </label>
          <input
            type="email"
            id="email"
            name="email"
            autoComplete="username"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
            disabled={isLoading}
            className="w-48 h-7 bg-white border border-gray-400 rounded px-2 text-xs"
          />
        </div>

        <div className="flex items-center gap-2">
          <label htmlFor="password" className="w-16 text-right">
            Password:
          </label>
          <input
            type="password"
            id="password"
            name="password"
            autoComplete="current-password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            disabled={isLoading}
            className="w-48 h-7 bg-white border border-gray-400 rounded px-2 text-xs"
          />
        </div>

        <div className="flex justify-center pt-1">
          <button
            type="submit"
            disabled={isLoading}
            className="h-7 bg-gray-100 border border-gray-400 rounded px-3 text-xs cursor-pointer"
          >
            {isLoading ? "Signing in..." : "Login"}
          </button>
        </div>
      </form>
    </div>
  );
};

export default SuperAdminLogin;
