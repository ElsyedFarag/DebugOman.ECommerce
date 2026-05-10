import api from "./axios";

const orderApi = {
  createOrderFromCart: async (orderData) => {
    try {
      console.log("📤 Creating order from cart:", orderData);
      const response = await api.post("/order/create-from-cart", orderData);
      console.log("📥 Order response:", response.data);
      return response.data;
    } catch (error) {
      console.error("❌ Error creating order:", error);
      console.error("Response data:", error.response?.data);
      
      if (error.response?.data?.error) {
        throw new Error(error.response.data.error);
      }
      
      throw new Error(error.message || "Failed to create order");
    }
  },

  // ✅ جلب تفاصيل الطلب بواسطة ID
  getOrderById: async (orderId) => {
    try {
      const response = await api.get(`/order/${orderId}`);
      return response.data;
    } catch (error) {
      console.error("Error fetching order:", error);
      return {
        success: false,
        error: error.response?.data?.error || error.message
      };
    }
  },

  // ✅ جلب حالة الطلب
  getOrderStatus: async (orderId) => {
    try {
      const response = await api.get(`/order/${orderId}/status`);
      return response.data;
    } catch (error) {
      console.error("Error fetching order status:", error);
      return {
        success: false,
        status: "unknown",
        error: error.response?.data?.error || error.message
      };
    }
  },

    getMyOrders: async (page = 1, pageSize = 10) => {
    try {
      const response = await api.get(`/order/my-orders`, {
        params: { page, pageSize }
      });
      return response.data;
    } catch (error) {
      console.error("Error fetching my orders:", error);
      return {
        success: false,
        data: [],
        error: error.response?.data?.error || error.message
      };
    }
  }
};

export default orderApi;