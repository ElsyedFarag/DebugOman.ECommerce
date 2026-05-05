import api from "./axios";

const handleError = (error) => {
  console.error("API Error:", error.message);
  throw error.response?.data || { message: error.message };
};

export const getAllProducts = async () => {
  try {
    const response = await api.get("/products");
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};

export const getProductById = async (id) => {
  try {
    const response = await api.get(`/products/${id}`);
    return response.data;
  } catch (error) {
    handleError(error);
    return null;
  }
};

export const getFeaturedProducts = async () => {
  try {
    const response = await api.get("/products/featured");
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};

export const getProductsByCategory = async (category) => {
  try {
    const response = await api.get("/products/by-category", {
      params: { category },
    });
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};

export const getBestSellers = async () => {
  try {
    const response = await api.get("/products/best-sellers");
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};

export const getNewArrivals = async () => {
  try {
    const response = await api.get("/products/new");
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};

export const searchProducts = async (query) => {
  if (!query || query.trim().length < 2) {
    return [];
  }
  try {
    const response = await api.get("/products/search", {
      params: { query: query.trim() },
    });
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};