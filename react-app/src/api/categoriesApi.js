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
    // استخدم نفس المسار الموجود في الكود الأصلي
    const response = await api.get("/products/categories");
    
    // تأكد من معالجة البيانات بشكل صحيح
    if (response.data && Array.isArray(response.data)) {
      // إذا كانت البيانات كائنات، استخرج خاصية name
      if (response.data.length > 0 && response.data[0].name) {
        return response.data.map(cat => cat.name);
      }
      // إذا كانت البيانات نصوصاً بالفعل
      return response.data;
    }
    
    // تصنيفات افتراضية في حال فشل الـ API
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