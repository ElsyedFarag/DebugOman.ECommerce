// src/api/cartApi.js
import api from "./axios";

const cartApi = {
  getCart: async () => {
    try {
      const response = await api.get("/cart");
      return response.data;
    } catch (error) {
      console.error("Error fetching cart:", error);
      if (error.response?.status === 401) {
        return { items: [], total: 0 };
      }
      throw error;
    }
  },

  addToCart: async (productId, variantId = null, quantity = 1) => {
    try {
      const payload = { productId, quantity };
      if (variantId && variantId > 0) {
        payload.variantId = variantId;
      }
      const response = await api.post("/cart/add", payload);
      return response.data;
    } catch (error) {
      console.error("Error adding to cart:", error);
      throw error;
    }
  },

  updateCartItem: async (productId, variantId = null, quantity) => {
    try {
      const payload = { productId, quantity };
      if (variantId && variantId > 0) {
        payload.variantId = variantId;
      }
      const response = await api.put("/cart/update", payload);
      return response.data;
    } catch (error) {
      console.error("Error updating cart:", error);
      throw error;
    }
  },

  removeFromCart: async (productId, variantId = null) => {
    try {
      const params = {};
      if (variantId && variantId > 0) {
        params.variantId = variantId;
      }
      const response = await api.delete(`/cart/remove/${productId}`, { params });
      return response.data;
    } catch (error) {
      console.error("Error removing from cart:", error);
      throw error;
    }
  },

  syncCart: async (cartData) => {
    try {
      const response = await api.post("/cart/sync", cartData);
      return response.data;
    } catch (error) {
      console.error("Error syncing cart:", error);
      throw error;
    }
  },

  clearCart: async () => {
    try {
      const response = await api.delete("/cart/clear");
      return response.data;
    } catch (error) {
      console.error("Error clearing cart:", error);
      throw error;
    }
  }
};

export default cartApi;