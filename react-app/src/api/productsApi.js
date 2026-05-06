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


export const getFilteredProducts = async (params = {}) => {
  try {
    const queryParams = new URLSearchParams();
    
    if (params.search) queryParams.append('search', params.search);
    if (params.category && params.category !== 'All') queryParams.append('category', params.category);
    if (params.stockStatus && params.stockStatus !== 'All') queryParams.append('stockStatus', params.stockStatus);
    if (params.page) queryParams.append('page', params.page);
    if (params.pageSize) queryParams.append('pageSize', params.pageSize);
    if (params.sortBy) queryParams.append('sortBy', params.sortBy);
    if (params.minPrice) queryParams.append('minPrice', params.minPrice);
    if (params.maxPrice) queryParams.append('maxPrice', params.maxPrice);
    
    const response = await api.get(`/products/filtered?${queryParams.toString()}`);
    return response.data;
  } catch (error) {
    handleError(error);
    return { products: [], totalCount: 0, totalPages: 0 };
  }
};

// دالة للحصول على الفئات المتاحة
export const getCategories = async () => {
  try {
    const response = await api.get('/products/categories');
    return response.data;
  } catch (error) {
    handleError(error);
    return [];
  }
};