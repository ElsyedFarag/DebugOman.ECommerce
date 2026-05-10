import axios from "axios";

const API_BASE_URL = process.env.REACT_APP_API_URL || "https://localhost:7058/api";

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
    Accept: "application/json",
  },
  timeout: 30000,
});

// Request interceptor
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem("token");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    
    // Add timing metadata for performance tracking
    config.metadata = { startTime: new Date() };
    
    return config;
  },
  (error) => {
    console.error("Request Error:", error);
    return Promise.reject(error);
  }
);

// Response interceptor with improved error handling
api.interceptors.response.use(
  (response) => {
    // Log request duration for development
    if (process.env.NODE_ENV === "development" && response.config.metadata) {
      const duration = new Date() - response.config.metadata.startTime;
      console.log(`${response.config.method?.toUpperCase()} ${response.config.url} - ${duration}ms`);
    }
    return response;
  },
  async (error) => {
    const originalRequest = error.config;
    
    // Handle network errors
    if (error.message === "Network Error") {
      console.error("🌐 Network Error - Please check your connection");
      return Promise.reject({ 
        message: "network_error", 
        details: "Cannot connect to server. Please check if the API is running and your internet connection.",
        status: 0
      });
    }
    
    // Handle unauthorized access (401)
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      
      // Check if token exists to avoid clearing on every 401
      const token = localStorage.getItem("token");
      if (token) {
        localStorage.removeItem("token");
        localStorage.removeItem("user");
        // Dispatch custom event instead of direct redirect
        window.dispatchEvent(new CustomEvent("auth:logout"));
      }
      return Promise.reject(error);
    }
    
    // Handle server errors
    if (error.response?.status >= 500) {
      console.error("Server Error:", error.response.status, error.response.data);
    }
    
    return Promise.reject(error);
  }
);

export default api;