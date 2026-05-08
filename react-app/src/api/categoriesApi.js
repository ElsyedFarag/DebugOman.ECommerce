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

export const getCategories = async () => {
  try {
    const response = await api.get("/products/categories");
    if (response.data && Array.isArray(response.data)) {
      if (response.data.length > 0 && response.data[0].name) {
        return response.data.map(cat => cat.name);
      }
      return response.data;
    }
    return ["IoT Devices", "Robotics Kits", "Sensors", "Microcontrollers", "Transistors", "Accessories"];
  } catch (error) {
    console.error("Error loading categories:", error);
    return ["IoT Devices", "Robotics Kits", "Sensors", "Microcontrollers", "Transistors", "Accessories"];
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