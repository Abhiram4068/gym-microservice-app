import axiosClient from './axiosClient';
import { saveSession, clearSession, getUserData, setUserData } from '../utils/tokenStorage';

export const authApi = {
  adminLogin: async (email, password) => {
    try {
      const response = await axiosClient.post('/auth/admin-login', { email, password });
      const res = response.data;

      // Handle ApiResponse<LoginResponseDto> structure
      const loginData = res?.data;
      if (res && res.success && loginData && loginData.accessToken) {
        saveSession({
          accessToken: loginData.accessToken,
          refreshToken: loginData.refreshToken,
          user: loginData.user
        });

        return {
          success: true,
          data: loginData,
          message: res.message || 'Login successful'
        };
      } else {
        return {
          success: false,
          message: res?.message || 'Invalid response from server.'
        };
      }
    } catch (error) {
      const message =
        error.response?.data?.message ||
        (Array.isArray(error.response?.data?.errors) ? error.response.data.errors.join(', ') : null) ||
        error.message ||
        'Login failed. Please check your credentials and try again.';

      return {
        success: false,
        message
      };
    }
  },

  gymLogin: async (email, password) => {
    try {
      const response = await axiosClient.post('/auth/gym-login', { email, password });
      const res = response.data;

      // Handle ApiResponse<GymLoginResponseDto> structure
      const loginData = res?.data;
      if (res && res.success && loginData && loginData.accessToken) {
        saveSession({
          accessToken: loginData.accessToken,
          refreshToken: loginData.refreshToken,
          user: loginData.user
        });

        return {
          success: true,
          data: loginData,
          message: res.message || 'Login successful'
        };
      } else {
        return {
          success: false,
          message: res?.message || 'Invalid response from server.'
        };
      }
    } catch (error) {
      const message =
        error.response?.data?.message ||
        (Array.isArray(error.response?.data?.errors) ? error.response.data.errors.join(', ') : null) ||
        error.message ||
        'Login failed. Please check your credentials and try again.';

      return {
        success: false,
        message
      };
    }
  },

  // Backward compatibility alias for SuperAdmin login
  login: async (email, password) => {
    return authApi.adminLogin(email, password);
  },

  logout: async () => {
    try {
      // Future hook: await axiosClient.post('/auth/logout');
    } catch {
      // Ignore network errors during logout
    } finally {
      clearSession();
      if (typeof window !== 'undefined') {
        window.location.href = '/login';
      }
    }
  },

  registerGym: async (gymData) => {
    try {
      const response = await axiosClient.post('/user/gym-register', gymData);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message
      };
    } catch (error) {
      const respData = error.response?.data;
      const message = respData?.message || 'Gym registration failed.';
      const errors = respData?.errors || [];
      return {
        success: false,
        message,
        errors
      };
    }
  },

  changePassword: async ({ currentPassword, newPassword, confirmPassword }) => {
    try {
      const response = await axiosClient.post('/auth/change-password', {
        currentPassword,
        newPassword,
        confirmPassword
      });

      const currentUser = getUserData();
      if (currentUser) {
        setUserData({ ...currentUser, mustChangePassword: false });
      }

      return {
        success: true,
        message: response.data?.message || 'Password changed successfully.'
      };
    } catch (error) {
      const respData = error.response?.data;
      const message =
        respData?.message ||
        (Array.isArray(respData?.errors) ? respData.errors.join(', ') : null) ||
        'Failed to change password.';
      return {
        success: false,
        message,
        errors: respData?.errors || []
      };
    }
  }
};

export default authApi;
