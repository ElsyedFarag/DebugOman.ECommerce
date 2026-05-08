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
  }
};

export default orderApi;