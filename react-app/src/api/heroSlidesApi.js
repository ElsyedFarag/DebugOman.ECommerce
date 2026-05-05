import api from "./axios";

const handleError = (error) => {
  console.error("HeroSlides API Error:", error.response?.data || error.message);
  throw error.response?.data || { message: error.message };
};

export const getActiveHeroSlides = async () => {
  try {
    const response = await api.get("/HeroSlides/active");
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getAllHeroSlides = async () => {
  try {
    const response = await api.get("/HeroSlides");
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};

export const getHeroSlideById = async (id) => {
  try {
    const response = await api.get(`/HeroSlides/${id}`);
    return response.data;
  } catch (error) {
    return handleError(error);
  }
};