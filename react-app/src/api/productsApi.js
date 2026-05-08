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

export const getRelatedProducts = async (productId, categoryId, currentProductId) => {
  try {
    const response = await api.get("/products/filtered", {
      params: {
        category: categoryId,
        page: 1,
        pageSize: 10,
        sortBy: "rating",
      }
    });
    
    let related = response.data.products?.filter(product => product.id !== currentProductId) || [];
    
    if (related.length < 4) {
      const featuredResponse = await api.get("/products/featured");
      const featuredProducts = featuredResponse.data
        .filter(product => product.id !== currentProductId && product.category !== categoryId)
        .slice(0, 8 - related.length);
      related = [...related, ...featuredProducts];
    }
    
    if (related.length < 4) {
      const newArrivalsResponse = await api.get("/products/new");
      const newProducts = newArrivalsResponse.data
        .filter(product => product.id !== currentProductId && !related.some(r => r.id === product.id))
        .slice(0, 8 - related.length);
      related = [...related, ...newProducts];
    }
    
    const uniqueRelated = related.filter(
      (product, index, self) => index === self.findIndex(p => p.id === product.id)
    );
    
    return uniqueRelated.slice(0, 6);
  } catch (error) {
    console.error("Error fetching related products:", error);
    try {
      const fallbackResponse = await api.get("/products/featured");
      return fallbackResponse.data.filter(product => product.id !== currentProductId).slice(0, 6);
    } catch (fallbackError) {
      return [];
    }
  }
};

export const getRandomProducts = async (excludeId = null, limit = 4) => {
  try {
    const response = await api.get("/products/filtered", {
      params: { page: 1, pageSize: 20, sortBy: "newest" }
    });
    
    let products = response.data.products || [];
    if (excludeId) products = products.filter(p => p.id !== excludeId);
    
    const shuffled = [...products];
    for (let i = shuffled.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [shuffled[i], shuffled[j]] = [shuffled[j], shuffled[i]];
    }
    
    return shuffled.slice(0, limit);
  } catch (error) {
    console.error("Error fetching random products:", error);
    return [];
  }
};

export const getProductsByBrand = async (brandId, excludeId = null, limit = 4) => {
  try {
    const response = await api.get("/products/filtered", { params: { page: 1, pageSize: limit + 1 } });
    let products = response.data.products || [];
    products = products.filter(p => p.brandName === brandId || p.brandId === brandId);
    if (excludeId) products = products.filter(p => p.id !== excludeId);
    return products.slice(0, limit);
  } catch (error) {
    console.error("Error fetching products by brand:", error);
    return [];
  }
};