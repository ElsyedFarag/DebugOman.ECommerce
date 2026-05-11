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
        return { items: [], total: 0, itemCount: 0 };
      }
      return { items: [], total: 0, itemCount: 0 };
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
      if (error.response?.status === 401) {
        throw new Error("Please login to add items to cart");
      }
      // ✅ إعادة رفع الخطأ مع الرسالة من السيرفر
      if (error.response?.data?.error) {
        throw new Error(error.response.data.error);
      }
      throw new Error("Failed to add item to cart");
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
      // ✅ إعادة رفع الخطأ مع الرسالة من السيرفر
      if (error.response?.data?.error) {
        throw new Error(error.response.data.error);
      }
      if (error.response?.data?.availableStock) {
        throw new Error(`Only ${error.response.data.availableStock} items available`);
      }
      throw new Error("Failed to update cart");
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
      if (error.response?.data?.error) {
        throw new Error(error.response.data.error);
      }
      throw new Error("Failed to remove item from cart");
    }
  },

  syncCart: async (cartData) => {
    try {
      const response = await api.post("/cart/sync", cartData);
      return response.data;
    } catch (error) {
      console.error("Error syncing cart:", error);
      return { items: [], total: 0 };
    }
  },

  clearCart: async () => {
    try {
      const response = await api.delete("/cart/clear");
      return response.data;
    } catch (error) {
      console.error("Error clearing cart:", error);
      return { success: false };
    }
  },

  clearCartAfterPayment: async (orderId) => {
    try {
      const response = await api.post("/cart/clear-after-payment", { orderId });
      return response.data;
    } catch (error) {
      console.error("Error clearing cart after payment:", error);
      return { success: false };
    }
  }
};

export default cartApi;