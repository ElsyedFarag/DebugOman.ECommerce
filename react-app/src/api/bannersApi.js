import api from "./axios";

const handleError = (error) => {
  console.error("Banners API Error:", error.response?.data || error.message);
  throw error.response?.data || { message: error.message };
};

export const getActiveBanners = async () => {
  try {
    const response = await api.get("/Banners/active");
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getBannerById = async (id) => {
  try {
    const response = await api.get(`/Banners/${id}`);
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getAllBanners = async () => {
  try {
    const response = await api.get("/Banners");
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};