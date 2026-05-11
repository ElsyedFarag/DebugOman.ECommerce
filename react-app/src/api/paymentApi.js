import api from "./axios";

const paymentApi = {
  createCheckoutSession: async (paymentData) => {
    try {
      if (!paymentData.orderId || isNaN(paymentData.orderId)) {
        throw new Error("Invalid order ID. Please refresh the page and try again.");
      }
      
      console.log("📤 Sending payment request:", JSON.stringify(paymentData, null, 2));
      const response = await api.post("/payment/create", paymentData);
      console.log("📥 Payment response:", response.data);
      return response.data;
    } catch (error) {
      console.error("❌ Error creating checkout session:", error);
      if (error.response?.data?.error) throw new Error(error.response.data.error);
      if (error.message === "Network Error") throw new Error("Cannot connect to server. Please check if the API is running.");
      throw new Error(error.message || "Failed to create payment session");
    }
  },

  verifyPayment: async (transactionId) => {
    try {
      const response = await api.get(`/payment/verify/${transactionId}`);
      return response.data;
    } catch (error) {
      console.error("Error verifying payment:", error);
      if (error.response?.status === 404) {
        return { success: false, status: "not_found", message: "Payment session not found" };
      }
      throw error;
    }
  },

  getPaymentStatus: async (transactionId) => {
    try {
      const response = await api.get(`/payment/status/${transactionId}`);
      return response.data;
    } catch (error) {
      console.error("Error getting payment status:", error);
      throw error;
    }
  },

  clearCartAfterPayment: async (orderId) => {
    try {
      const response = await api.post("/cart/clear-after-payment", { orderId });
      return response.data;
    } catch (error) {
      console.error("Error clearing cart after payment:", error);
      return { success: false, error: error.response?.data?.error || error.message };
    }
  }
};

export default paymentApi;