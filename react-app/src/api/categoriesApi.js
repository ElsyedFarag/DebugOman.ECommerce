import api from "./axios";

const handleError = (error) => {
  console.error("Categories API Error:", error.response?.data || error.message);
  throw error.response?.data || { message: error.message };
};

export const getAllCategories = async () => {
  try {
    const response = await api.get("/Categories");
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getCategoryById = async (id) => {
  try {
    const response = await api.get(`/Categories/${id}`);
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getCategoryBySlug = async (slug) => {
  try {
    const response = await api.get(`/Categories/slug/${slug}`);
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};