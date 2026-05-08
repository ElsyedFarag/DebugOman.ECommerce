import api from "./axios";

const cartApi = {
  getCart: async () => {
    try {
      const response = await api.get("/cart");
      return response.data;
    } catch (error) {
      console.error("Error fetching cart:", error);
      return { items: [], total: 0 };
    }
  },

  addToCart: async (productId, quantity = 1) => {
    try {
      const response = await api.post("/cart/add", { productId, quantity });
      return response.data;
    } catch (error) {
      console.error("Error adding to cart:", error);
      throw error;
    }
  },

  updateCartItem: async (productId, quantity) => {
    try {
      const response = await api.put("/cart/update", { productId, quantity });
      return response.data;
    } catch (error) {
      console.error("Error updating cart:", error);
      throw error;
    }
  },

  removeFromCart: async (productId) => {
    try {
      const response = await api.delete(`/cart/remove/${productId}`);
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