import axiosClient from './axiosClient';

const extractErrorMessage = (error, fallback) => {
  const respData = error.response?.data;
  return (
    respData?.message ||
    (Array.isArray(respData?.errors) && respData.errors.length > 0 ? respData.errors.join(', ') : null) ||
    error.message ||
    fallback
  );
};

export const billingApi = {
  getPlans: async (params = {}) => {
    try {
      const queryParams = new URLSearchParams();
      if (params.search) queryParams.append('search', params.search.trim());
      if (params.isActive !== undefined && params.isActive !== null && params.isActive !== '') {
        queryParams.append('isActive', String(params.isActive));
      }
      if (params.sortBy) queryParams.append('sortBy', params.sortBy);
      if (params.sortOrder) queryParams.append('sortOrder', params.sortOrder);
      if (params.pageNumber) queryParams.append('pageNumber', String(params.pageNumber));
      if (params.pageSize) queryParams.append('pageSize', String(params.pageSize));

      const qs = queryParams.toString();
      const response = await axiosClient.get(`/billing/plans${qs ? `?${qs}` : ''}`);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message
      };
    } catch (error) {
      return {
        success: false,
        data: null,
        message: extractErrorMessage(error, 'Failed to fetch membership plans.')
      };
    }
  },

  getPlanById: async (id) => {
    try {
      const response = await axiosClient.get(`/billing/plans/${id}`);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message
      };
    } catch (error) {
      return {
        success: false,
        data: null,
        message: extractErrorMessage(error, 'Failed to fetch membership plan.')
      };
    }
  },

  createPlan: async (data) => {
    try {
      const response = await axiosClient.post('/billing/plans', data);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message || 'Membership plan created successfully.'
      };
    } catch (error) {
      return {
        success: false,
        message: extractErrorMessage(error, 'Failed to create membership plan.'),
        errors: error.response?.data?.errors || []
      };
    }
  },

  updatePlan: async (id, data) => {
    try {
      const response = await axiosClient.put(`/billing/plans/${id}`, data);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message || 'Membership plan updated successfully.'
      };
    } catch (error) {
      return {
        success: false,
        message: extractErrorMessage(error, 'Failed to update membership plan.'),
        errors: error.response?.data?.errors || []
      };
    }
  },

  togglePlanStatus: async (id) => {
    try {
      const response = await axiosClient.patch(`/billing/plans/${id}/toggle-status`);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message || 'Plan status updated.'
      };
    } catch (error) {
      return {
        success: false,
        message: extractErrorMessage(error, 'Failed to update plan status.')
      };
    }
  },

  deletePlan: async (id) => {
    try {
      const response = await axiosClient.delete(`/billing/plans/${id}`);
      return {
        success: true,
        data: response.data?.data,
        message: response.data?.message || 'Membership plan deleted.'
      };
    } catch (error) {
      return {
        success: false,
        message: extractErrorMessage(error, 'Failed to delete membership plan.')
      };
    }
  }
};

export default billingApi;
